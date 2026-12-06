// SPDX-License-Identifier: Apache-2.0
// © 2022-2024 Nikolay Melnikov <n.melnikov@depra.org>

using Depra.IoC.Activation;
using Depra.IoC.Enums;
using Depra.IoC.Exceptions;
using Depra.IoC.QoL.Builder;
using Depra.IoC.Scope;

namespace Depra.IoC.QoL.UnitTests;

internal sealed class ContainerBuilderTests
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
	public void ResolveByImplType_WhenRegisterByImplType_ThenResolvedTypeEqualsToRegisteredType(
		[ValueSource(nameof(GetLifetime))] LifetimeType lifetime,
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var implementationType = typeof(Mocks.TestService);
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterType(implementationType, implementationType, lifetime)
			.Build();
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
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterType(interfaceType, implementationType, lifetime)
			.Build();
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.ITestService>();

		// Assert:
		service.Should().BeOfType(implementationType);
	}
	[Test]
	public void ResolveByType_WhenTypeNotRegisteredInContainer_ThrowsInvalidOperationException(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new ContainerBuilder(activationBuilder).Build();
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
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterTransient<Mocks.ITestService, Mocks.TestServiceWithEmptyConstructor>()
			.Build();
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
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.TestServiceWithConstructor.Token>()
			.RegisterTransient<Mocks.ITestService, Mocks.TestServiceWithConstructor>()
			.Build();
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
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterTransient<Mocks.EmptyGeneric>()
			.RegisterTransient<Mocks.GenericTestService<Mocks.EmptyGeneric>>()
			.Build();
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
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterTransient<Mocks.EmptyGeneric>()
			.RegisterTransient<Mocks.EnumerableTestService>()
			.Build();
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.EnumerableTestService>();

		// Assert:
		service.Should().BeOfType<Mocks.EnumerableTestService>();
	}
	[Test]
	public void ResolveAlias_WhenRegisteredWithAs_ThenSameInstanceIsResolvedByBothTypes(
		[Values(LifetimeType.SCOPED, LifetimeType.SINGLETON)] LifetimeType lifetime,
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterType(typeof(Mocks.TestService), typeof(Mocks.TestService), lifetime)
			.As<Mocks.ITestService>()
			.Build();
		var scope = container.CreateScope();

		// Act:
		var byImplementation = scope.Resolve<Mocks.TestService>();
		var byAlias = scope.Resolve<Mocks.ITestService>();

		// Assert:
		byAlias.Should().BeSameAs(byImplementation);
	}

	[Test]
	public void ResolveAlias_WhenInstanceRegisteredWithAs_ThenInstanceIsResolvedByAlias(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var instance = new Mocks.TestService();
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.ITestService>(instance)
			.As<Mocks.TestService>()
			.Build();
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.TestService>();

		// Assert:
		service.Should().BeSameAs(instance);
	}

	[Test]
	public void ResolveEnumerableOfAlias_WhenRegisteredWithAs_ThenItemsHaveAliasType(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.ITestService, Mocks.TestService>()
			.As<Mocks.TestService>()
			.Build();
		var scope = container.CreateScope();

		// Act:
		var services = scope.Resolve<IEnumerable<Mocks.TestService>>();

		// Assert:
		services.Should().ContainSingle().Which.Should().BeSameAs(scope.Resolve<Mocks.ITestService>());
	}

	[Test]
	public void DisposeContainer_WhenSingletonRegisteredWithAs_ThenItIsDisposedOnce(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton(_ => new Mocks.TestDisposableService())
			.As<Mocks.ITestService>()
			.Build();
		var scope = container.CreateScope();
		var service = scope.Resolve<Mocks.TestDisposableService>();
		scope.Resolve<Mocks.ITestService>();

		// Act:
		container.Dispose();

		// Assert:
		service.DisposeCount.Should().Be(1);
	}

	[Test]
	public void As_WhenTypeIsNotCompatible_ThenArgumentExceptionIsThrown(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var builder = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.TestService>();

		// Act:
		var act = () => builder.As<Mocks.EnumerableTestService>();

		// Assert:
		act.Should().Throw<InvalidOperationException>();
	}
	[Test]
	public void DisposeContainer_WhenInstanceRegisteredWithAs_ThenItIsDisposedOnce(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var instance = new Mocks.TestDisposableService();
		var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton(instance)
			.As<Mocks.ITestService>()
			.Build();
		var scope = container.CreateScope();
		scope.Resolve<Mocks.TestDisposableService>();
		scope.Resolve<Mocks.ITestService>();

		// Act:
		container.Dispose();

		// Assert:
		instance.DisposeCount.Should().Be(1);
	}

	[Test]
	public void DisposeContainer_WhenRegisteredAsExternallyOwned_ThenInstanceIsNotDisposed(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var instance = new Mocks.TestDisposableService();
		var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton(instance)
			.ExternallyOwned()
			.Build();
		container.CreateScope().Resolve<Mocks.TestDisposableService>();

		// Act:
		container.Dispose();

		// Assert:
		instance.DisposeCount.Should().Be(0);
	}

	[Test]
	public void ResolveSelf_WhenInterfaceRegisteredWithAsSelf_ThenSameInstanceIsResolvedByBothTypes(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var instance = new Mocks.TestService();
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.ITestService>(instance)
			.AsSelf()
			.Build();
		var scope = container.CreateScope();

		// Act:
		var byImplementation = scope.Resolve<Mocks.TestService>();
		var byInterface = scope.Resolve<Mocks.ITestService>();

		// Assert:
		byImplementation.Should().BeSameAs(instance);
		byInterface.Should().BeSameAs(instance);
	}

	[Test]
	public void ResolveSelf_WhenTypeRegisteredWithAsSelf_ThenImplementationTypeIsResolvable(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var container = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.ITestService, Mocks.TestService>()
			.AsSelf()
			.Build();
		var scope = container.CreateScope();

		// Act:
		var service = scope.Resolve<Mocks.TestService>();

		// Assert:
		service.Should().BeSameAs(scope.Resolve<Mocks.ITestService>());
	}

	[Test]
	public void AsSelf_WhenRegistrationIsFactory_ThenInvalidOperationExceptionIsThrown(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		var builder = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.ITestService>(_ => new Mocks.TestService());

		// Act:
		var act = () => builder.AsSelf();

		// Assert:
		act.Should().Throw<InvalidOperationException>();
	}

	[Test]
	public void Build_WhenParentIsGiven_ThenParentServicesAreResolvable(
		[ValueSource(nameof(GetActivationBuilders))]
		IActivationBuilder activationBuilder)
	{
		// Arrange:
		using var parent = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.TestServiceWithConstructor.Token>()
			.Build();
		var parentScope = parent.CreateScope();
		using var child = new ContainerBuilder(activationBuilder)
			.RegisterSingleton<Mocks.ITestService, Mocks.TestServiceWithConstructor>()
			.Build(parentScope);

		// Act:
		var service = child.CreateScope().Resolve<Mocks.ITestService>();

		// Assert:
		service.Should().BeOfType<Mocks.TestServiceWithConstructor>();
	}
}
