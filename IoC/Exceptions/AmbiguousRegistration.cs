// SPDX-License-Identifier: Apache-2.0
// © 2026 Depra <n.melnikov@depra.org>

using System;

namespace Depra.IoC.Exceptions
{
	internal sealed class AmbiguousRegistration : DependencyResolutionException
	{
		private readonly Type _service;

		public AmbiguousRegistration(Type service) => _service = service;

		protected override string Reason =>
			$"Multiple registrations for '{_service.ToReadableName()}'. Resolve 'IEnumerable<{_service.ToReadableName()}>' to get all of them";
	}
}
