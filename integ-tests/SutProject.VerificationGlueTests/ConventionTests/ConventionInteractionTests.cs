using DependencyModules.Runtime;
using DependencyModules.Runtime.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.ConventionTests;

/// <summary>
/// Conventions crossed with the rest of the library.
/// </summary>
/// <remarks>
/// Each feature works on its own; what nobody had run is the combinations. Interception and
/// decoration do not know a service was registered by convention, conventions do not know a
/// candidate is intercepted, and the type shapes people write are not all plain classes.
/// </remarks>
public partial class ConventionInteractionTests
{
    private static ServiceProvider Provider(
        IModuleEnvironment? environment,
        params IDependencyModule[] modules
    )
    {
        var collection = new ServiceCollection();

        collection.AddModules(environment, modules);

        return collection.BuildServiceProvider();
    }

    private static ServiceProvider Provider(params IDependencyModule[] modules) =>
        Provider(null, modules);

    /// <summary>
    /// A convention-registered service is still intercepted. [Intercept] is not a service
    /// attribute, so the class stays a candidate, and the two generators have to agree about what
    /// ends up registered.
    /// </summary>
    [VerifyTest]
    public void AConventionRegisteredServiceIsIntercepted()
    {
        var provider = Provider(new ConventionInterceptModule());

        var service = provider.GetRequiredService<IInterceptedByConvention>();
        var log = provider.GetRequiredService<InterceptLog>();

        service.Work().Should().Be("worked");
        log.Lines.Should().Equal(["intercepted Work"]);
    }

    /// <summary>
    /// Two decorators nest by declared order, lower closest to the implementation.
    /// </summary>
    [VerifyTest]
    public void DecoratorsNestByOrderOverAConventionRegistration()
    {
        var provider = Provider(new ConventionOrderedDecoratorModule());

        provider.GetRequiredService<IOrdered>().Describe().Should().Be("outer(inner(core))");
    }

    /// <summary>
    /// Decoration rewrites a keyed registration in place, keeping the key.
    /// </summary>
    [VerifyTest]
    public void AKeyedConventionRegistrationIsDecorated()
    {
        var provider = Provider(new ConventionKeyedDecoratedModule());

        provider
            .GetRequiredKeyedService<IKeyedAndDecorated>("main")
            .Describe()
            .Should()
            .Be("wrapped(core)");
    }

    /// <summary>
    /// Records, nested types and primary constructors are all ordinary candidates, and one
    /// convention registration can be injected into another.
    /// </summary>
    [VerifyTest]
    public void RecordsNestedTypesAndPrimaryConstructorsAreCandidates()
    {
        var names = Provider(new ConventionShapesModule())
            .GetServices<IShaped>()
            .Select(shaped => shaped.Name)
            .OrderBy(name => name)
            .ToArray();

        names.Should().Equal(["nested", "primary-dep", "record"]);
    }

    /// <summary>
    /// An OnlyRealm module takes its own convention registrations, which name it as their realm.
    /// </summary>
    [VerifyTest]
    public void ARealmModuleTakesItsOwnConventionRegistrations()
    {
        var provider = Provider(new ConventionRealmModule());

        provider.GetRequiredService<IRealmScoped>().Name.Should().Be("realm");
    }

    /// <summary>
    /// Composing a module brings its conventions with it, the same as its attribute registrations.
    /// </summary>
    [VerifyTest]
    public void ComposingAModuleBringsItsConventions()
    {
        var provider = Provider(new ConventionCompositionModule());

        provider.GetRequiredService<IComposedService>().Name.Should().Be("composed");
    }

    /// <summary>
    /// A condition on a convention candidate is honoured. The class carries no service attribute,
    /// so the convention is its only route into the container — dropping the condition would put a
    /// development-only service into production.
    /// </summary>
    [VerifyTest]
    [Row("Development", new[] { "always", "development" })]
    [Row("Production", new[] { "always" })]
    public void EnvironmentConditionsApplyToConventionCandidates(
        string environmentName,
        string[] expected
    )
    {
        var names = Provider(
                new ModuleEnvironment(environmentName),
                new ConventionConditionalModule()
            )
            .GetServices<IConditionalByConvention>()
            .Select(service => service.Name)
            .OrderBy(name => name)
            .ToArray();

        names.Should().Equal(expected);
    }

    /// <summary>
    /// Nothing here registers into another module's realm. Convention registrations name their
    /// declaring module, so two modules scanning the same interface do not leak into each other.
    /// </summary>
    [VerifyTest]
    public void ConventionRegistrationsDoNotLeakBetweenModules()
    {
        var onlyShapes = Provider(new ConventionShapesModule());

        onlyShapes.GetServices<IOrdered>().Should().BeEmpty();
        onlyShapes.GetServices<IComposedService>().Should().BeEmpty();
    }
}
