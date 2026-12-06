// SPDX-License-Identifier: Apache-2.0
// © 2022-2026 Depra <n.melnikov@depra.org>

using System;
using System.Collections.Generic;
using Depra.IoC.Enums;
using Depra.IoC.Exceptions;

namespace Depra.IoC.Description
{
	public abstract class ServiceDescription
	{
		private readonly List<Type> _serviceTypes;

		protected ServiceDescription(Type type, LifetimeType lifetime)
		{
			Type = type;
			Lifetime = lifetime;
			_serviceTypes = new List<Type> { type };
		}

		public Type Type { get; }
		public LifetimeType Lifetime { get; }
		public bool NonLazy { get; internal set; }
		public bool ExternallyOwned { get; internal set; }
		public IReadOnlyList<Type> ServiceTypes => _serviceTypes;

		internal virtual Type LimitType => Type;

		internal void AddServiceType(Type serviceType)
		{
			Guard.AgainstNull(serviceType, nameof(serviceType));
			if (_serviceTypes.Contains(serviceType))
			{
				return;
			}

			if (!serviceType.IsAssignableFrom(LimitType))
			{
				throw new InvalidOperationException(
					$"The type '{LimitType.ToReadableName()}' is not assignable to service '{serviceType.ToReadableName()}'.");
			}

			_serviceTypes.Add(serviceType);
		}
	}
}
