using DependencyModules.Runtime;
using Microsoft.Extensions.DependencyInjection;
using SecondarySutProject;

namespace SutProject.VerificationGlueTests.ConventionTests;

/// <summary>
/// The selection, shape and decoration features, compiled by the real analyzer through MSBuild.
/// </summary>
/// <remarks>
/// The generator unit tests drive Roslyn in memory. They cannot show that the analyzer loads from an
/// ordinary ProjectReference, that both analyzer packages contribute to one partial module without
/// colliding, or — for <c>InAssemblyOf</c> — that a genuine compile-time assembly reference is what
/// gets scanned. That is what this file is for.
/// </remarks>
public partial class ConventionFeatureTests
{
    private static ServiceProvider Provider(
        params DependencyModules.Runtime.Interfaces.IDependencyModule[] modules
    )
    {
        var collection = new ServiceCollection();

        collection.AddModules(modules);

        return collection.BuildServiceProvider();
    }

    private static IServiceCollection Collection(
        params DependencyModules.Runtime.Interfaces.IDependencyModule[] modules
    )
    {
        var collection = new ServiceCollection();

        collection.AddModules(modules);

        return collection;
    }

    [VerifyTest]
    public void AsSelfRegistersTheConcreteType()
    {
        var provider = Provider(new ConventionAsSelfModule());

        provider.GetService<SelfShaped>().Should().NotBeNull();
        provider.GetService<IShapeService>().Should().BeNull();
    }

    [VerifyTest]
    public void AsSelfWithInterfacesSharesOneInstanceAndSkipsSystemInterfaces()
    {
        var provider = Provider(new ConventionCrossWireModule());

        var asConcrete = provider.GetRequiredService<CrossWiredShape>();

        provider.GetRequiredService<IAlsoShaped>().Should().BeSameAs(asConcrete);
        provider.GetRequiredService<IShapeService>().Should().BeSameAs(asConcrete);

        // Reachable, but cross-wiring a BCL interface is never what "as its interfaces" means.
        provider.GetService<IDisposable>().Should().BeNull();
    }

    [VerifyTest]
    public void AlsoAsSelfRegistersBothAndSharesOneInstance()
    {
        var provider = Provider(new ConventionAlsoAsSelfModule());

        var asInterface = provider.GetRequiredService<IAlsoSelfService>();
        var asConcrete = provider.GetRequiredService<AlsoSelfShape>();

        asInterface.Should().BeSameAs(asConcrete);

        // Only the interfaces the convention matched, not everything the type reaches.
        provider.GetService<IShapeService>().Should().BeNull();
    }

    [VerifyTest]
    public void WithAttributeSelectsOnlyMarkedTypes()
    {
        var services = Provider(new ConventionAttributeFilterModule())
            .GetServices<IFiltered>()
            .Select(service => service.Name)
            .ToArray();

        services.Should().Equal(["marked"]);
    }

    [VerifyTest]
    public void WithNameSelectsOnTheGlob()
    {
        var services = Provider(new ConventionNameFilterModule())
            .GetServices<IFiltered>()
            .Select(service => service.Name)
            .OrderBy(name => name)
            .ToArray();

        services.Should().Equal(["marked", "unmarked"]);
    }

    /// <summary>
    /// A concrete type with no interface, selected by namespace and name alone.
    /// </summary>
    [VerifyTest]
    public void RegisterAllWithFiltersRegistersTypesThatImplementNothing()
    {
        var provider = Provider(new ConventionNamespaceModule());

        provider.GetService<NamespaceOnlyCalculator>().Should().NotBeNull();
        provider.GetService<NamespaceOnlyMarker>().Should().NotBeNull();
    }

    [VerifyTest]
    public void AsMatchingInterfaceRegistersRenamerAsIRenamer()
    {
        var provider = Provider(new ConventionMatchingInterfaceModule());

        provider.GetRequiredService<IRenamer>().Should().BeOfType<Renamer>();
        provider.GetService<INamedRoot>().Should().BeNull();
    }

    [VerifyTest]
    public void AsRegistersUnderTheNamedServiceType()
    {
        var provider = Provider(new ConventionAsModule());

        provider.GetRequiredService<IExplicitTarget>().Should().BeOfType<ExplicitlyRegistered>();
        provider.GetService<IExplicitSource>().Should().BeNull();
    }

    [VerifyTest]
    public void WithKeyRegistersUnderAServiceKey()
    {
        var provider = Provider(new ConventionKeyModule());

        provider.GetRequiredKeyedService<IKeyedService>("primary").Should().BeOfType<KeyedOne>();
        provider.GetService<IKeyedService>().Should().BeNull();
    }

    [VerifyTest]
    public void UsingTryRegistersTheServiceTypeOnce()
    {
        Collection(new ConventionUsingModule())
            .Where(descriptor => descriptor.ServiceType == typeof(ITriedService))
            .Should()
            .HaveCount(1);
    }

    /// <summary>
    /// A type filling two roles registers as both, each with its own lifetime.
    /// </summary>
    [VerifyTest]
    public void ATypeMatchedThroughTwoInterfacesRegistersAsBoth()
    {
        var collection = Collection(new ConventionTwoRolesModule());

        var firstRole = collection.Where(d => d.ServiceType == typeof(IFirstRole)).ToArray();
        var secondRole = collection.Where(d => d.ServiceType == typeof(ISecondRole)).ToArray();

        firstRole.Should().HaveCount(1);
        firstRole[0].Lifetime.Should().Be(ServiceLifetime.Singleton);

        secondRole.Should().HaveCount(1);
        secondRole[0].Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    /// <summary>
    /// One convention registers every closing a candidate implements. Registering only the first
    /// left the second silently unregistered.
    /// </summary>
    [VerifyTest]
    public void OneConventionRegistersEveryClosing()
    {
        var provider = Provider(new ConventionClosingsModule());

        provider.GetRequiredService<INotification<OrderPlaced>>().Should().BeOfType<OrderEvents>();
        provider.GetRequiredService<INotification<OrderShipped>>().Should().BeOfType<OrderEvents>();
    }

    /// <summary>
    /// One open generic decorator over every handler a convention registered — the MediatR shape.
    /// </summary>
    [VerifyTest]
    public void ADecoratorWrapsEveryConventionRegisteredHandler()
    {
        var provider = Provider(new ConventionDecoratedHandlerModule());
        var log = provider.GetRequiredService<HandlerLog>();

        var create = provider.GetRequiredService<IRequestHandler<CreateThing, ThingResult>>();
        var rename = provider.GetRequiredService<IRequestHandler<RenameThing, ThingResult>>();

        create.Should().BeOfType<LoggingRequestHandler<CreateThing, ThingResult>>();
        rename.Should().BeOfType<LoggingRequestHandler<RenameThing, ThingResult>>();

        create.Handle(new CreateThing()).Value.Should().Be("created");
        rename.Handle(new RenameThing()).Value.Should().Be("renamed");

        log.Lines.Should().Equal(["handling CreateThing", "handling RenameThing"]);
    }

    /// <summary>
    /// The decorator is not itself registered. It implements the interface it decorates, so a
    /// convention scanning that interface would otherwise match it — and being generic and closing
    /// nothing, it would register as the open generic and make the whole module undecoratable.
    /// </summary>
    [VerifyTest]
    public void ADecoratorIsNotRegisteredAsAService()
    {
        var collection = Collection(new ConventionDecoratedHandlerModule());

        collection
            .Where(descriptor => descriptor.ServiceType.IsGenericTypeDefinition)
            .Should()
            .BeEmpty();

        collection
            .Where(descriptor =>
                descriptor.ServiceType.IsGenericType
                && descriptor.ServiceType.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
            )
            .Should()
            .HaveCount(2);
    }

    /// <summary>
    /// Scanning a genuinely referenced assembly, where there is no syntax to read.
    /// </summary>
    [VerifyTest]
    public void InAssemblyOfRegistersPublicTypesFromTheReferencedAssembly()
    {
        var policies = Provider(new ConventionAssemblyScanModule())
            .GetServices<IPackagePolicy>()
            .Select(policy => policy.Name)
            .OrderBy(name => name)
            .ToArray();

        // The internal policy in that assembly is invisible across the boundary.
        policies.Should().Equal(["first", "second"]);
    }
}
