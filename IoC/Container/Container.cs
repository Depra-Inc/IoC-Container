// SPDX-License-Identifier: Apache-2.0
// © 2022-2026 Depra <n.melnikov@depra.org>

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Depra.IoC.Activation;
using Depra.IoC.Description;
using Depra.IoC.Enums;
using Depra.IoC.Exceptions;
using Depra.IoC.Scope;

namespace Depra.IoC
{
	public sealed class Container : IContainer
	{
		private const LifetimeType MULTIPLE = (LifetimeType) int.MaxValue;

		private readonly IScope _parent;
		private readonly Scope _rootScope;
		private readonly IActivationBuilder _activationBuilder;
		private readonly AsyncOnlyDisposableFallback _asyncOnlyDisposableFallback;
		private readonly ConcurrentDictionary<Type, ServiceDescription> _descriptors;
		private readonly ConcurrentDictionary<ServiceDescription, Func<IScope, object>> _buildActivators;

		public Container(IActivationBuilder activationBuilder, IEnumerable<ServiceDescription> descriptors,
			IScope parent = null,
			AsyncOnlyDisposableFallback asyncOnlyDisposableFallback = AsyncOnlyDisposableFallback.BLOCK_ON_THREAD_POOL)
		{
			Guard.AgainstNull(descriptors, nameof(descriptors));
			Guard.AgainstNull(activationBuilder, nameof(activationBuilder));

			_parent = parent;
			_activationBuilder = activationBuilder;
			_asyncOnlyDisposableFallback = asyncOnlyDisposableFallback;
			_descriptors = new ConcurrentDictionary<Type, ServiceDescription>();
			_buildActivators = new ConcurrentDictionary<ServiceDescription, Func<IScope, object>>();
			_rootScope = new Scope(this, parent);

			var descriptions = descriptors.ToArray();
			FillDescriptors(descriptions);
			CaptureRegisteredInstances(descriptions);
		}

		public void Dispose() => _rootScope.Dispose();

		public ValueTask DisposeAsync() => _rootScope.DisposeAsync();

		public IScope CreateScope()
		{
			_rootScope.ThrowIfDisposed();
			var scope = new Scope(this, _rootScope);
			ResolveNonLazy(scope);

			return scope;
		}

		private ServiceDescription FindDescriptor(Type service)
		{
			if (_descriptors.TryGetValue(service, out var descriptor))
			{
				return descriptor;
			}

			if (service.IsGenericType && service.GetGenericTypeDefinition() == typeof(IEnumerable<>))
			{
				var itemType = service.GetGenericArguments()[0];
				var items = FindDescriptor(itemType);
				return items != null
					? _descriptors.GetOrAdd(service, BuildUsingMultipleDescriptor(service, itemType, items))
					: null;
			}

			if (!service.IsConstructedGenericType)
			{
				return null;
			}

			var genericTypeDefinition = service.GetGenericTypeDefinition();
			var genericDescriptor = FindDescriptor(genericTypeDefinition);
			if (genericDescriptor is not TypeBasedServiceDescription typeBased)
			{
				return null;
			}

			Type genericType;
			try
			{
				genericType = typeBased.ImplementationType.MakeGenericType(service.GetGenericArguments());
			}
			catch (ArgumentException exception)
			{
				throw new GenericArgumentsMismatch(service, typeBased.ImplementationType, exception);
			}

			var closedDescriptor = new TypeBasedServiceDescription(genericType, service, typeBased.Lifetime)
			{
				ExternallyOwned = typeBased.ExternallyOwned
			};

			return _descriptors.GetOrAdd(service, closedDescriptor);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private object CreateInstance(IScope activationScope, ServiceDescription description) =>
			_buildActivators.GetOrAdd(description, _ => BuildActivation(description, _activationBuilder))(activationScope);

		private object ResolveSingleton(ServiceDescription description)
		{
			_rootScope.ThrowIfDisposed();
			return _rootScope.GetOrCreate(description, true);
		}

		private static Func<IScope, object> BuildActivation(ServiceDescription serviceDescription,
			IActivationBuilder activationBuilder) => serviceDescription switch
		{
			InstanceBasedServiceDescription instanceBased => _ => instanceBased.Instance,
			FactoryBasedServiceDescription factoryBased => factoryBased.Func,
			_ => activationBuilder.BuildActivation(serviceDescription)
		};

		private void FillDescriptors(IEnumerable<ServiceDescription> descriptors)
		{
			IDictionary<Type, ServiceDescription> descriptorsAsDictionary = _descriptors;
			var descriptorGroups = descriptors
				.SelectMany(x => x.ServiceTypes, (description, type) => (description, type))
				.GroupBy(x => x.type, x => x.description);
			foreach (var descriptorsGroup in descriptorGroups)
			{
				var items = descriptorsGroup.ToArray();
				if (items.Length == 1)
				{
					descriptorsAsDictionary.Add(descriptorsGroup.Key, items[0]);
				}
				else
				{
					var multiple = new MultipleServicesDescription(descriptorsGroup.Key, MULTIPLE, items);
					descriptorsAsDictionary.Add(descriptorsGroup.Key, multiple);
					var serviceType = typeof(IEnumerable<>).MakeGenericType(descriptorsGroup.Key);
					descriptorsAsDictionary.Add(serviceType,
						BuildUsingMultipleDescriptor(serviceType, descriptorsGroup.Key, multiple));
				}
			}
		}

		private void CaptureRegisteredInstances(IEnumerable<ServiceDescription> descriptions)
		{
			foreach (var description in descriptions.OfType<InstanceBasedServiceDescription>().Distinct())
			{
				if (!description.ExternallyOwned)
				{
					_rootScope.CaptureDisposable(description.Instance);
				}
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static FactoryBasedServiceDescription BuildUsingMultipleDescriptor(Type serviceType, Type itemType,
			ServiceDescription description) =>
			new(serviceType, LifetimeType.TRANSIENT, scope =>
			{
				var items = (description as MultipleServicesDescription)?.Descriptors ?? new[] { description };
				var resolutionScope = (ResolutionScope) scope;
				var array = Array.CreateInstance(itemType, items.Length);
				for (var index = 0; index < array.Length; index++)
				{
					array.SetValue(resolutionScope.ResolveInternal(items[index]), index);
				}

				return array;
			});

		private void ResolveNonLazy(Scope scope)
		{
			var resolved = new HashSet<ServiceDescription>();
			foreach (var description in _descriptors.Values)
			{
				if (description.NonLazy && resolved.Add(description))
				{
					try
					{
						scope.ResolveInternal(description);
					}
					catch (DependencyResolutionException exception)
					{
						exception.PushConsumer(description);
						throw;
					}
				}
			}
		}

		private abstract class ResolutionScope : IScope
		{
			private readonly IScope _fallback;

			protected ResolutionScope(Container container, IScope fallback)
			{
				Container = container;
				_fallback = fallback;
			}

			protected Container Container { get; }

			public abstract void Dispose();

			public abstract ValueTask DisposeAsync();

			public bool CanResolve(Type service)
			{
				ThrowIfDisposed();
				try
				{
					return Container.FindDescriptor(service) != null ||
					       (_fallback != null && _fallback.CanResolve(service));
				}
				catch (GenericArgumentsMismatch)
				{
					return false;
				}
			}

			public object Resolve(Type service)
			{
				ThrowIfDisposed();
				var descriptor = Container.FindDescriptor(service);
				if (descriptor == null)
				{
					return _fallback != null
						? _fallback.Resolve(service)
						: throw new UnableFindRegistration(service);
				}

				try
				{
					return ResolveInternal(descriptor);
				}
				catch (DependencyResolutionException exception)
				{
					exception.PushConsumer(descriptor);
					throw;
				}
			}

			internal abstract object ResolveInternal(ServiceDescription description);

			internal abstract void ThrowIfDisposed();
		}

		private sealed class Scope : ResolutionScope
		{
			private readonly ConcurrentStack<object> _disposables = new();
			private readonly ConcurrentDictionary<ServiceDescription, Lazy<object>> _instances = new();
			private int _disposed;

			public Scope(Container container, IScope fallback) : base(container, fallback) { }

			public override void Dispose()
			{
				if (Interlocked.Exchange(ref _disposed, 1) != 0)
				{
					return;
				}

				Type asyncOnlyType = null;
				while (_disposables.TryPop(out var disposable))
				{
					if (disposable is IDisposable syncDisposable)
					{
						syncDisposable.Dispose();
						continue;
					}

					var asyncDisposable = (IAsyncDisposable) disposable;
					switch (Container._asyncOnlyDisposableFallback)
					{
						case AsyncOnlyDisposableFallback.THROW:
							asyncOnlyType ??= disposable.GetType();
							break;
						case AsyncOnlyDisposableFallback.BLOCK_ON_CALLING_THREAD:
							asyncDisposable.DisposeAsync().AsTask().GetAwaiter().GetResult();
							break;
						default:
							Task.Run(() => asyncDisposable.DisposeAsync().AsTask()).GetAwaiter().GetResult();
							break;
					}
				}

				if (asyncOnlyType != null)
				{
					throw new InvalidOperationException(
						$"'{asyncOnlyType.ToReadableName()}' only implements IAsyncDisposable. Use DisposeAsync to dispose the scope.");
				}
			}

			public override async ValueTask DisposeAsync()
			{
				if (Interlocked.Exchange(ref _disposed, 1) != 0)
				{
					return;
				}

				while (_disposables.TryPop(out var disposable))
				{
					if (disposable is IAsyncDisposable asyncDisposable)
					{
						await asyncDisposable.DisposeAsync();
					}
					else
					{
						((IDisposable) disposable).Dispose();
					}
				}
			}

			internal override object ResolveInternal(ServiceDescription description) => description.Lifetime switch
			{
				LifetimeType.TRANSIENT => CreateInstance(description, this),
				LifetimeType.SCOPED => GetOrCreate(description, false),
				LifetimeType.SINGLETON => Container.ResolveSingleton(description),
				_ => throw new AmbiguousRegistration(description.Type)
			};

			internal override void ThrowIfDisposed()
			{
				if (Volatile.Read(ref _disposed) != 0)
				{
					throw new ObjectDisposedException(GetType().Name);
				}
			}

			internal object GetOrCreate(ServiceDescription description, bool asSingleton)
			{
				var instance = _instances.GetOrAdd(description, key => new Lazy<object>(() =>
					CreateInstance(key, asSingleton ? new SingletonActivationScope(Container, key) : this)));
				try
				{
					return instance.Value;
				}
				catch
				{
					((ICollection<KeyValuePair<ServiceDescription, Lazy<object>>>) _instances)
						.Remove(new KeyValuePair<ServiceDescription, Lazy<object>>(description, instance));
					throw;
				}
			}

			internal object CreateInstance(ServiceDescription description, IScope activationScope)
			{
				var instance = Container.CreateInstance(activationScope, description);
				if (description is not InstanceBasedServiceDescription && !description.ExternallyOwned)
				{
					CaptureDisposable(instance);
				}

				return instance;
			}

			internal void CaptureDisposable(object instance)
			{
				if (instance is IDisposable or IAsyncDisposable)
				{
					_disposables.Push(instance);
				}
			}
		}

		private sealed class SingletonActivationScope : ResolutionScope
		{
			private readonly ServiceDescription _singleton;

			public SingletonActivationScope(Container container, ServiceDescription singleton) :
				base(container, container._parent) => _singleton = singleton;

			public override void Dispose() { }

			public override ValueTask DisposeAsync() => default;

			internal override object ResolveInternal(ServiceDescription description) => description.Lifetime switch
			{
				LifetimeType.TRANSIENT => Container._rootScope.CreateInstance(description, this),
				LifetimeType.SCOPED => throw new CaptiveDependency(_singleton.LimitType, description.Type),
				LifetimeType.SINGLETON => Container.ResolveSingleton(description),
				_ => throw new AmbiguousRegistration(description.Type)
			};

			internal override void ThrowIfDisposed() => Container._rootScope.ThrowIfDisposed();
		}
	}
}
