// SPDX-License-Identifier: Apache-2.0
// © 2022-2026 Depra <n.melnikov@depra.org>

using System.Collections.Generic;
using Depra.IoC.Activation;
using Depra.IoC.Description;
using Depra.IoC.Enums;
using Depra.IoC.Exceptions;
using Depra.IoC.Scope;

namespace Depra.IoC.QoL.Builder
{
	public sealed class ContainerBuilder : IContainerBuilder
	{
		private readonly IActivationBuilder _activationBuilder;
		private readonly AsyncOnlyDisposableFallback _asyncOnlyDisposableFallback;
		private readonly List<ServiceDescription> _descriptions;
		private ServiceDescription _lastRegistration;

		public ContainerBuilder(IActivationBuilder activationBuilder,
			AsyncOnlyDisposableFallback asyncOnlyDisposableFallback = AsyncOnlyDisposableFallback.BLOCK_ON_THREAD_POOL)
		{
			Guard.AgainstNull(activationBuilder, nameof(activationBuilder));

			_activationBuilder = activationBuilder;
			_asyncOnlyDisposableFallback = asyncOnlyDisposableFallback;
			_descriptions = new List<ServiceDescription>();
		}

		ServiceDescription IContainerBuilder.LastRegistration => _lastRegistration;

		public IContainer Build() => Build(null);

		public IContainer Build(IScope parent) =>
			new Container(_activationBuilder, _descriptions, parent, _asyncOnlyDisposableFallback);

		void IContainerBuilder.Register(ServiceDescription description)
		{
			_lastRegistration = description;
			_descriptions.Add(description);
		}
	}
}