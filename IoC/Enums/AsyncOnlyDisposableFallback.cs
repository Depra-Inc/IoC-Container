// SPDX-License-Identifier: Apache-2.0
// © 2026 Depra <n.melnikov@depra.org>

namespace Depra.IoC.Enums
{
	public enum AsyncOnlyDisposableFallback
	{
		BLOCK_ON_THREAD_POOL,
		BLOCK_ON_CALLING_THREAD,
		THROW
	}
}
