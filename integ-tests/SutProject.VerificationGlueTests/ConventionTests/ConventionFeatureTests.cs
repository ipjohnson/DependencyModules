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

        Verify(provider.GetService<SelfShaped>() is not null);
        Verify(provider.GetService<IShapeService>() is null);
    }

    [VerifyTest]
    public void AsSelfWithInterfacesSharesOneInstanceAndSkipsSystemInterfaces()
    {
        var provider = Provider(new ConventionCrossWireModule());

        var asConcrete = provider.GetRequiredService<CrossWiredShape>();

        Verify(ReferenceEquals(asConcrete, provider.GetRequiredService<IAlsoShaped>()));
        Verify(ReferenceEquals(asConcrete, provider.GetRequiredService<IShapeService>()));

        // Reachable, but cross-wiring a BCL interface is never what "as its interfaces" means.
        Verify(provider.GetService<IDisposable>() is null);
    }

    [VerifyTest]
    public void AlsoAsSelfRegistersBothAndSharesOneInstance()
    {
        var provider = Provider(new ConventionAlsoAsSelfModule());

        var asInterface = provider.GetRequiredService<IAlsoSelfService>();
        var asConcrete = provider.GetRequiredService<AlsoSelfShape>();

        Verify(ReferenceEquals(asInterface, asConcrete));

        // Only the interfaces the convention matched, not everything the type reaches.
        Verify(provider.GetService<IShapeService>() is null);
    }

    [VerifyTest]
    public void WithAttributeSelectsOnlyMarkedTypes()
    {
        var services = Provider(new ConventionAttributeFilterModule())
            .GetServices<IFiltered>()
            .Select(service => service.Name)
            .ToArray();

        Verify(services.SequenceEqual(["marked"]));
    }

    [VerifyTest]
    public void WithNameSelectsOnTheGlob()
    {
        var services = Provider(new ConventionNameFilterModule())
            .GetServices<IFiltered>()
            .Select(service => service.Name)
            .OrderBy(name => name)
            .ToArray();

        Verify(services.SequenceEqual(["marked", "unmarked"]));
    }

    /// <summary>
    /// A concrete type with no interface, selected by namespace and name alone.
    /// </summary>
    [VerifyTest]
    public void RegisterAllWithFiltersRegistersTypesThatImplementNothing()
    {
        var provider = Provider(new ConventionNamespaceModule());

        Verify(provider.GetService<NamespaceOnlyCalculator>() is not null);
        Verify(provider.GetService<NamespaceOnlyMarker>() is not null);
    }

    [VerifyTest]
    public void AsMatchingInterfaceRegistersRenamerAsIRenamer()
    {
        var provider = Provider(new ConventionMatchingInterfaceModule());

        Verify(provider.GetRequiredService<IRenamer>().GetType() == typeof(Renamer));
        Verify(provider.GetService<INamedRoot>() is null);
    }

    [VerifyTest]
    public void AsRegistersUnderTheNamedServiceType()
    {
        var provider = Provider(new ConventionAsModule());

        Verify(
            provider.GetRequiredService<IExplicitTarget>().GetType() == typeof(ExplicitlyRegistered)
        );
        Verify(provider.GetService<IExplicitSource>() is null);
    }

    [VerifyTest]
    public void WithKeyRegistersUnderAServiceKey()
    {
        var provider = Provider(new ConventionKeyModule());

        Verify(
            provider.GetRequiredKeyedService<IKeyedService>("primary").GetType() == typeof(KeyedOne)
        );
        Verify(provider.GetService<IKeyedService>() is null);
    }

    [VerifyTest]
    public void UsingTryRegistersTheServiceTypeOnce()
    {
        Verify(
            Collection(new ConventionUsingModule())
                .Count(descriptor => descriptor.ServiceType == typeof(ITriedService)) == 1
        );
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

        Verify(firstRole.Length == 1);
        Verify(firstRole[0].Lifetime == ServiceLifetime.Singleton);

        Verify(secondRole.Length == 1);
        Verify(secondRole[0].Lifetime == ServiceLifetime.Scoped);
    }

    /// <summary>
    /// One convention registers every closing a candidate implements. Registering only the first
    /// left the second silently unregistered.
    /// </summary>
    [VerifyTest]
    public void OneConventionRegistersEveryClosing()
    {
        var provider = Provider(new ConventionClosingsModule());

        Verify(
            provider.GetRequiredService<INotification<OrderPlaced>>().GetType()
                == typeof(OrderEvents)
        );
        Verify(
            provider.GetRequiredService<INotification<OrderShipped>>().GetType()
                == typeof(OrderEvents)
        );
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

        Verify(create.GetType() == typeof(LoggingRequestHandler<CreateThing, ThingResult>));
        Verify(rename.GetType() == typeof(LoggingRequestHandler<RenameThing, ThingResult>));

        Verify(create.Handle(new CreateThing()).Value == "created");
        Verify(rename.Handle(new RenameThing()).Value == "renamed");

        Verify(log.Lines.SequenceEqual(["handling CreateThing", "handling RenameThing"]));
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

        Verify(!collection.Any(descriptor => descriptor.ServiceType.IsGenericTypeDefinition));

        Verify(
            collection.Count(descriptor =>
                descriptor.ServiceType.IsGenericType
                && descriptor.ServiceType.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
            ) == 2
        );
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
        Verify(policies.SequenceEqual(["first", "second"]));
    }
}
