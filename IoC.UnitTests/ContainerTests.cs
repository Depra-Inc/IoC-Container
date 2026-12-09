// SPDX-License-Identifier: Apache-2.0
// © 2022-2025 Depra <n.melnikov@depra.org>

using System.Linq;
using Depra.IoC.Activation;
using Depra.IoC.Description;
using Depra.IoC.Enums;
using Depra.IoC.Exceptions;
using Depra.IoC.Scope;

namespace Depra.IoC.UnitTests;

internal sealed class ContainerTests
{
	private static IEnumerable<LifetimeType> GetLifetime()
	{
		yield return LifetimeType.SCOPED;
		yield return LifetimeType.TRANSIENT;
		yield return LifetimeType.SINGLETON;
	}

	private static IEnumerable<IActivationBuilder> GetActivationBuilders()
	{
		yield return new LambdaBasedActivationBuilder();
		yield return new ReflectionBasedActivationBuilder();
	}

	[Test]
	public void ResolveByImplType_WhenRegisteredByImplType_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetLifetime))] LifetimeType lifetime,
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var implementationType = typeof(Mocks.TestService);
		var descriptors = new ServiceDescription[]
			{ new TypeBasedServiceDescription(implementationType, implementationType, lifetime) };
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.TestService>();

		// Assert:
		service.Should().BeOfType(implementationType);
	}

	[Test]
	public void ResolveByInterface_WhenRegisteredByInterface_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetLifetime))] LifetimeType lifetime,
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var interfaceType = typeof(Mocks.ITestService);
		var implementationType = typeof(Mocks.TestService);
		var descriptors = new ServiceDescription[]
			{ new TypeBasedServiceDescription(implementationType, interfaceType, lifetime) };
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.ITestService>();

		// Assert:
		service.Should().BeOfType(implementationType);
	}
	[Test]
	public void ResolveByType_WhenTypeNotRegisteredInContainer_ThenInvalidOperationExceptionIsThrown(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var descriptions = Array.Empty<ServiceDescription>();
		using var container = new Container(activationBuilder, descriptions);
		var scope = container.CreateScope();

		// Act:
		var act = () => scope.Resolve<Mocks.TestService>();

		// Assert:
		act.Should().Throw<UnableFindRegistration>();
	}
	[Test]
	public void ResolveType_WhenTypeConstructorIsEmpty_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		const LifetimeType LIFETIME = LifetimeType.TRANSIENT;
		var interfaceType = typeof(Mocks.ITestService);
		var implementationType = typeof(Mocks.TestServiceWithEmptyConstructor);
		var descriptors = new ServiceDescription[]
			{ new TypeBasedServiceDescription(implementationType, interfaceType, LIFETIME) };
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.ITestService>();

		// Assert:
		service.Should().BeOfType<Mocks.TestServiceWithEmptyConstructor>();
	}

	[Test]
	public void ResolveType_WhenTypeConstructorIsNotEmpty_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var descriptors = new ServiceDescription[]
		{
			new TypeBasedServiceDescription(lifetime: LifetimeType.SINGLETON,
				type: typeof(Mocks.TestServiceWithConstructor.Token),
				implementationType: typeof(Mocks.TestServiceWithConstructor.Token)),
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.ITestService),
				implementationType: typeof(Mocks.TestServiceWithConstructor))
		};
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.ITestService>();

		// Assert:
		service.Should().BeOfType<Mocks.TestServiceWithConstructor>();
	}

	[Test]
	public void ResolveType_WhenTypeIsGeneric_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var descriptors = new ServiceDescription[]
		{
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.EmptyGeneric), implementationType: typeof(Mocks.EmptyGeneric)),
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.GenericTestService<Mocks.EmptyGeneric>),
				implementationType: typeof(Mocks.GenericTestService<Mocks.EmptyGeneric>))
		};
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.GenericTestService<Mocks.EmptyGeneric>>();

		// Assert:
		service.Should().BeOfType<Mocks.GenericTestService<Mocks.EmptyGeneric>>();
	}

	[Test]
	public void ResolveType_WhenTypeIsEnumerable_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var descriptors = new ServiceDescription[]
		{
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.EmptyGeneric), implementationType: typeof(Mocks.EmptyGeneric)),
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.EnumerableTestService), implementationType: typeof(Mocks.EnumerableTestService))
		};
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.EnumerableTestService>();

		// Assert:
		service.Should().BeOfType<Mocks.EnumerableTestService>();
	}

	[Test]
	public void ResolveType_WhenTypeConstructorHasEnumerableParameter_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var descriptors = new ServiceDescription[]
		{
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(IEnumerable<Mocks.EmptyGeneric>), implementationType: typeof(Mocks.EnumerableTestService)),
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.TestServiceWithEnumerableConstructor),
				implementationType: typeof(Mocks.TestServiceWithEnumerableConstructor))
		};
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.TestServiceWithEnumerableConstructor>();

		// Assert:
		service.Should().BeOfType<Mocks.TestServiceWithEnumerableConstructor>();
	}

	[Test]
	public void ResolveMultiple_WhenTypeIsEnumerable_ThenResolvedTypesEqualsToRegisteredTypes(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var descriptors = new ServiceDescription[]
		{
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.ITestService), implementationType: typeof(Mocks.TestService)),
			new TypeBasedServiceDescription(lifetime: LifetimeType.TRANSIENT,
				type: typeof(Mocks.ITestService), implementationType: typeof(Mocks.TestServiceWithEmptyConstructor))
		};

		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var services = scope.Resolve<IEnumerable<Mocks.ITestService>>().ToArray();

		// Assert:
		services.Length.Should().Be(2);
		services[0].Should().BeOfType<Mocks.TestService>();
		services[1].Should().BeOfType<Mocks.TestServiceWithEmptyConstructor>();
	}

	[Test]
	public void ResolveNonLazy_WhenNonLazyTypeHasDependencyInParentScope_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var parentContainer = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithConstructor.Token),
				typeof(Mocks.TestServiceWithConstructor.Token), LifetimeType.SINGLETON)
		]);
		var parentScope = parentContainer.CreateScope();
		var childServiceDescription = new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithConstructor),
			typeof(Mocks.ITestService), LifetimeType.SINGLETON)
		{
			NonLazy = true
		};
		var childContainer = new Container(activationBuilder, [childServiceDescription], parentScope);

		// Act:
		var childScope = childContainer.CreateScope();
		var resolvedService = childScope.Resolve<Mocks.ITestService>();

		// Assert:
		resolvedService.Should().BeOfType<Mocks.TestServiceWithConstructor>();
	}

	[Test]
	public void DisposeScope_WhenScopeIsNotDisposed_ThenDisposeIsCalledOnDisposableServices(
		[Values(LifetimeType.SCOPED, LifetimeType.TRANSIENT)] LifetimeType lifetime,
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var descriptors = new ServiceDescription[]
		{
			new TypeBasedServiceDescription(lifetime: lifetime,
				type: typeof(Mocks.TestDisposableService), implementationType: typeof(Mocks.TestDisposableService))
		};
		using var container = new Container(activationBuilder, descriptors);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.TestDisposableService>();
		scope.Dispose();

		// Assert:
		service.IsDisposed.Should().BeTrue();
	}

	[Test]
	public void DisposeScope_WhenSingletonWasFirstResolvedInIt_ThenSingletonIsDisposedOnlyWithContainer(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestDisposableService),
				typeof(Mocks.TestDisposableService), LifetimeType.SINGLETON)
		]);
		var longLivedScope = container.CreateScope();
		var shortLivedScope = container.CreateScope();

		// Act:
		var service = shortLivedScope.Resolve<Mocks.TestDisposableService>();
		shortLivedScope.Dispose();
		var disposedWithScope = service.IsDisposed;
		var resolvedAgain = longLivedScope.Resolve<Mocks.TestDisposableService>();
		container.Dispose();

		// Assert:
		disposedWithScope.Should().BeFalse();
		resolvedAgain.Should().BeSameAs(service);
		service.IsDisposed.Should().BeTrue();
	}

	[Test]
	public void DisposeScope_WhenSingletonHasTransientDependency_ThenDependencyIsDisposedOnlyWithContainer(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestDisposableService),
				typeof(Mocks.TestDisposableService), LifetimeType.TRANSIENT),
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithDisposableDependency),
				typeof(Mocks.TestServiceWithDisposableDependency), LifetimeType.SINGLETON)
		]);
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.TestServiceWithDisposableDependency>();
		scope.Dispose();
		var disposedWithScope = service.Dependency.IsDisposed;
		container.Dispose();

		// Assert:
		disposedWithScope.Should().BeFalse();
		service.Dependency.IsDisposed.Should().BeTrue();
	}

	[Test]
	public void ResolveSingleton_WhenItDependsOnScopedService_ThenCaptiveDependencyIsThrown(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithConstructor.Token),
				typeof(Mocks.TestServiceWithConstructor.Token), LifetimeType.SCOPED),
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithConstructor),
				typeof(Mocks.ITestService), LifetimeType.SINGLETON)
		]);
		var scope = container.CreateScope();

		// Act:
		var act = () => scope.Resolve<Mocks.ITestService>();

		// Assert:
		act.Should().Throw<CaptiveDependency>()
			.WithMessage("Cannot consume scoped service '*Token' from singleton '*TestServiceWithConstructor'*");
	}

	[Test]
	public void ResolveSingleton_WhenDependencyIsInParentContainer_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var parentContainer = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithConstructor.Token),
				typeof(Mocks.TestServiceWithConstructor.Token), LifetimeType.SINGLETON)
		]);
		var parentScope = parentContainer.CreateScope();
		using var childContainer = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithConstructor),
				typeof(Mocks.ITestService), LifetimeType.SINGLETON)
		], parentScope);
		var childScope = childContainer.CreateScope();

		// Act:
		var service = childScope.Resolve<Mocks.ITestService>();

		// Assert:
		service.Should().BeOfType<Mocks.TestServiceWithConstructor>();
	}

	[Test]
	public async Task DisposeScope_WhenServiceIsSyncAndAsyncDisposable_ThenItIsDisposedOnce(
		[Values(LifetimeType.SCOPED, LifetimeType.TRANSIENT)] LifetimeType lifetime,
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder,
		[Values] bool disposeAsync)
	{
		// Arrange:
		using var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestSyncAndAsyncDisposableService),
				typeof(Mocks.TestSyncAndAsyncDisposableService), lifetime)
		]);
		var scope = container.CreateScope();
		var service = scope.Resolve<Mocks.TestSyncAndAsyncDisposableService>();

		// Act:
		if (disposeAsync)
		{
			await scope.DisposeAsync();
		}
		else
		{
			scope.Dispose();
		}

		// Assert:
		service.DisposeCount.Should().Be(1);
	}

	[Test]
	public void DisposeContainer_WhenServiceIsRegisteredAsInstance_ThenInstanceIsDisposedOnlyWithContainer(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder,
		[Values] bool resolved)
	{
		// Arrange:
		var instance = new Mocks.TestDisposableService();
		var container = new Container(activationBuilder, [
			new InstanceBasedServiceDescription(typeof(Mocks.TestDisposableService), instance)
		]);
		var scope = container.CreateScope();
		if (resolved)
		{
			scope.Resolve<Mocks.TestDisposableService>();
		}

		// Act:
		scope.Dispose();
		var disposedWithScope = instance.IsDisposed;
		container.Dispose();

		// Assert:
		disposedWithScope.Should().BeFalse();
		instance.IsDisposed.Should().BeTrue();
	}

	[Test]
	public void DisposeContainer_WhenInstanceIsExternallyOwned_ThenInstanceIsNotDisposed(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var instance = new Mocks.TestDisposableService();
		var container = new Container(activationBuilder, [
			new InstanceBasedServiceDescription(typeof(Mocks.TestDisposableService), instance)
			{
				ExternallyOwned = true
			}
		]);
		var scope = container.CreateScope();
		scope.Resolve<Mocks.TestDisposableService>();

		// Act:
		container.Dispose();

		// Assert:
		instance.IsDisposed.Should().BeFalse();
	}

	[Test]
	public void Resolve_WhenScopeIsDisposed_ThenObjectDisposedExceptionIsThrown(
		[ValueSource(nameof(GetLifetime))] LifetimeType lifetime,
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestService), typeof(Mocks.TestService), lifetime)
		]);
		var scope = container.CreateScope();
		scope.Dispose();

		// Act:
		var resolve = () => scope.Resolve<Mocks.TestService>();
		var canResolve = () => scope.CanResolve(typeof(Mocks.TestService));

		// Assert:
		resolve.Should().Throw<ObjectDisposedException>();
		canResolve.Should().Throw<ObjectDisposedException>();
	}

	[Test]
	public void Resolve_WhenContainerIsDisposed_ThenSingletonIsNotResolved(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestService), typeof(Mocks.TestService),
				LifetimeType.SINGLETON)
		]);
		var scope = container.CreateScope();
		container.Dispose();

		// Act:
		var act = () => scope.Resolve<Mocks.TestService>();

		// Assert:
		act.Should().Throw<ObjectDisposedException>();
	}

	[Test]
	public void ResolveSingleton_WhenScopesAreCreatedRepeatedly_ThenDependencyComesFromContainerParent(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var parentContainer = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithConstructor.Token),
				typeof(Mocks.TestServiceWithConstructor.Token), LifetimeType.SCOPED)
		]);
		var parentScope = parentContainer.CreateScope();
		using var childContainer = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithTokenDependency),
				typeof(Mocks.TestServiceWithTokenDependency), LifetimeType.SINGLETON)
		], parentScope);

		// Act:
		var first = childContainer.CreateScope().Resolve<Mocks.TestServiceWithTokenDependency>();
		var second = childContainer.CreateScope().Resolve<Mocks.TestServiceWithTokenDependency>();

		// Assert:
		second.Should().BeSameAs(first);
		first.Token.Should().BeSameAs(parentScope.Resolve<Mocks.TestServiceWithConstructor.Token>());
	}

	[Test]
	public void Resolve_WhenServiceHasMultipleRegistrations_ThenAmbiguousRegistrationIsThrown(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestService), typeof(Mocks.ITestService),
				LifetimeType.SINGLETON),
			new TypeBasedServiceDescription(typeof(Mocks.TestServiceWithEmptyConstructor), typeof(Mocks.ITestService),
				LifetimeType.SINGLETON)
		]);
		var scope = container.CreateScope();

		// Act:
		var single = () => scope.Resolve<Mocks.ITestService>();
		var all = scope.Resolve<IEnumerable<Mocks.ITestService>>();

		// Assert:
		single.Should().Throw<AmbiguousRegistration>();
		all.Should().HaveCount(2);
	}

	[Test]
	public void ResolveEnumerable_WhenServiceHasSingleRegistration_ThenItemIsResolved(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestService), typeof(Mocks.ITestService),
				LifetimeType.SINGLETON)
		]);
		var scope = container.CreateScope();

		// Act:
		var all = scope.Resolve<IEnumerable<Mocks.ITestService>>();

		// Assert:
		all.Should().ContainSingle().Which.Should().BeSameAs(scope.Resolve<Mocks.ITestService>());
	}

	[Test]
	public void Resolve_WhenSingletonConstructionFailed_ThenNextResolveRetries(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var attempts = 0;
		using var container = new Container(activationBuilder, [
			new FactoryBasedServiceDescription(typeof(Mocks.TestService), LifetimeType.SINGLETON,
				_ => ++attempts == 1 ? throw new InvalidOperationException() : new Mocks.TestService())
		]);
		var scope = container.CreateScope();

		// Act:
		var first = () => scope.Resolve<Mocks.TestService>();
		first.Should().Throw<InvalidOperationException>();
		var second = scope.Resolve<Mocks.TestService>();

		// Assert:
		second.Should().NotBeNull();
		attempts.Should().Be(2);
	}

	[Test]
	public void ResolveClosedGeneric_WhenOpenRegistrationIsExternallyOwned_ThenInstanceIsNotDisposed(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.GenericDisposableService<>),
				typeof(Mocks.GenericDisposableService<>), LifetimeType.SINGLETON)
			{
				ExternallyOwned = true
			}
		]);
		var service = container.CreateScope().Resolve<Mocks.GenericDisposableService<Mocks.EmptyGeneric>>();

		// Act:
		container.Dispose();

		// Assert:
		service.IsDisposed.Should().BeFalse();
	}

	[Test]
	public void DisposeScope_WhenServiceIsSyncAndAsyncDisposable_ThenSyncDisposeIsUsed(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestSyncAndAsyncDisposableService),
				typeof(Mocks.TestSyncAndAsyncDisposableService), LifetimeType.SCOPED)
		]);
		var scope = container.CreateScope();
		var service = scope.Resolve<Mocks.TestSyncAndAsyncDisposableService>();

		// Act:
		scope.Dispose();

		// Assert:
		service.DisposedAsynchronously.Should().BeFalse();
	}

	[Test]
	public void DisposeScope_WhenServiceIsAsyncOnlyDisposable_ThenFallbackIsApplied(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder,
		[Values(AsyncOnlyDisposableFallback.BLOCK_ON_THREAD_POOL, AsyncOnlyDisposableFallback.BLOCK_ON_CALLING_THREAD)]
		AsyncOnlyDisposableFallback fallback)
	{
		// Arrange:
		using var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestAsyncOnlyDisposableService),
				typeof(Mocks.TestAsyncOnlyDisposableService), LifetimeType.SCOPED)
		], asyncOnlyDisposableFallback: fallback);
		var scope = container.CreateScope();
		var service = scope.Resolve<Mocks.TestAsyncOnlyDisposableService>();

		// Act:
		scope.Dispose();

		// Assert:
		service.IsDisposed.Should().BeTrue();
	}

	[Test]
	public void DisposeScope_WhenServiceIsAsyncOnlyDisposableAndFallbackIsThrow_ThenInvalidOperationIsThrown(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var container = new Container(activationBuilder, [
			new TypeBasedServiceDescription(typeof(Mocks.TestAsyncOnlyDisposableService),
				typeof(Mocks.TestAsyncOnlyDisposableService), LifetimeType.SCOPED)
		], asyncOnlyDisposableFallback: AsyncOnlyDisposableFallback.THROW);
		var scope = container.CreateScope();
		var service = scope.Resolve<Mocks.TestAsyncOnlyDisposableService>();

		// Act:
		var act = () => scope.Dispose();

		// Assert:
		act.Should().Throw<InvalidOperationException>().WithMessage("*TestAsyncOnlyDisposableService*DisposeAsync*");
		service.IsDisposed.Should().BeFalse();
	}

	[Test]
	public void CreateScope_WhenContainerIsDisposed_ThenObjectDisposedExceptionIsThrown(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var container = new Container(activationBuilder, Array.Empty<ServiceDescription>());
		container.Dispose();

		// Act:
		var act = () => container.CreateScope();

		// Assert:
		act.Should().Throw<ObjectDisposedException>();
	}
}
