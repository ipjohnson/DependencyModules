using DependencyModules.Testing.Attributes;
using DependencyModules.Testing.Attributes.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace DependencyModules.Specs.TestingTests;

/// <summary>
/// [TestExport] lets a test override a registration for the duration of that test, so the lifetime
/// and implementation it produces have to match what was asked for.
/// </summary>
public partial class TestExportAttributeTests
{
    private interface IThing;

    private class Thing : IThing;

    private class OtherThing : IThing;

    [VerifyTest]
    public void DefaultsToTransient()
    {
        new TestExportAttribute(typeof(IThing)).Lifetime.Should().Be(ServiceLifetime.Transient);
    }

    [VerifyTest]
    public void DefaultsToNoSeparateImplementation()
    {
        new TestExportAttribute(typeof(IThing)).Implementation.Should().BeNull();
    }

    [VerifyTest]
    public void ExposesTheServiceItWasGiven()
    {
        new TestExportAttribute(typeof(IThing)).Service.Should().Be(typeof(IThing));
    }

    [VerifyTest]
    [Row(ServiceLifetime.Singleton)]
    [Row(ServiceLifetime.Scoped)]
    [Row(ServiceLifetime.Transient)]
    public void RegistersWithTheRequestedLifetime(ServiceLifetime lifetime)
    {
        var attribute = new TestExportAttribute(typeof(IThing))
        {
            Implementation = typeof(Thing),
            Lifetime = lifetime,
        };

        var collection = Setup(attribute);

        var descriptor = Single(collection);
        descriptor.Lifetime.Should().Be(lifetime);
        descriptor.ServiceType.Should().Be(typeof(IThing));
        descriptor.ImplementationType.Should().Be(typeof(Thing));
    }

    [VerifyTest]
    public void WithoutAnImplementation_RegistersTheServiceAsItsOwnImplementation()
    {
        var collection = Setup(new TestExportAttribute(typeof(Thing)));

        var descriptor = Single(collection);
        descriptor.ServiceType.Should().Be(typeof(Thing));
        descriptor.ImplementationType.Should().Be(typeof(Thing));
    }

    [VerifyTest]
    public void RegisteredServiceResolvesFromTheProvider()
    {
        var collection = Setup(
            new TestExportAttribute(typeof(IThing))
            {
                Implementation = typeof(OtherThing),
                Lifetime = ServiceLifetime.Singleton,
            }
        );

        var provider = collection.BuildServiceProvider();

        (provider.GetService<IThing>()?.GetType()).Should().Be(typeof(OtherThing));
    }

    /// <summary>
    /// [TestExport] only ever registers, so it implements the setup hook and not the lifecycle one.
    /// It used to carry a no-op StartupAsync purely because the two lived on one interface; pinning
    /// the split here means re-adding a lifecycle hook has to be a decision rather than an accident.
    /// </summary>
    [VerifyTest]
    public void RegistersServicesWithoutTakingPartInTestStartup()
    {
        object attribute = new TestExportAttribute(typeof(IThing));

        attribute.Should().BeAssignableTo<ITestServiceSetupAttribute>();
        (attribute is not ITestStartupAttribute).Should().BeTrue();
    }

    [VerifyTest]
    public void AppliesToAssembliesClassesAndMethods()
    {
        var usage = typeof(TestExportAttribute)
            .GetCustomAttributes(typeof(AttributeUsageAttribute), false)
            .Cast<AttributeUsageAttribute>()
            .Single();

        usage.ValidOn.HasFlag(AttributeTargets.Assembly).Should().BeTrue();
        usage.ValidOn.HasFlag(AttributeTargets.Class).Should().BeTrue();
        usage.ValidOn.HasFlag(AttributeTargets.Method).Should().BeTrue();
        usage.AllowMultiple.Should().BeTrue();
    }

    /// <summary>
    /// SetupServiceCollection does not read the test method, so tests supply none.
    /// </summary>
    private static IServiceCollection Setup(TestExportAttribute attribute)
    {
        var collection = new ServiceCollection();
        attribute.SetupServiceCollection(null!, collection);
        return collection;
    }
}
