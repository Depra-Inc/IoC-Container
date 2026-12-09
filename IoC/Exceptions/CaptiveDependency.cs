// SPDX-License-Identifier: Apache-2.0
// © 2026 Depra <n.melnikov@depra.org>

using System;

namespace Depra.IoC.Exceptions
{
	internal sealed class CaptiveDependency : DependencyResolutionException
	{
		private readonly Type _singleton;
		private readonly Type _scoped;

		public CaptiveDependency(Type singleton, Type scoped)
		{
			_singleton = singleton;
			_scoped = scoped;
		}

		protected override string Reason =>
			$"Cannot consume scoped service '{_scoped.ToReadableName()}' from singleton '{_singleton.ToReadableName()}'";
	}
}
