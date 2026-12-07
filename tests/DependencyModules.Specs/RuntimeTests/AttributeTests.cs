using DependencyModules.Runtime.Attributes;
using DependencyModules.Runtime.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace DependencyModules.Specs.RuntimeTests;

/// <summary>
/// The service attributes are read by the generator at compile time, but they are also public API:
/// their property surface and attribute targets are part of the 1.0 contract.
/// </summary>
public partial class AttributeTests
{
    private interface IThing;

    [VerifyTest]
    public void SingletonService_ReportsSingletonLifetime()
    {
        LifetimeOf(new SingletonServiceAttribute()).Should().Be(ServiceLifetime.Singleton);
    }

    [VerifyTest]
    public void ScopedService_ReportsScopedLifetime()
    {
        LifetimeOf(new ScopedServiceAttribute()).Should().Be(ServiceLifetime.Scoped);
    }

    [VerifyTest]
    public void TransientService_ReportsTransientLifetime()
    {
        LifetimeOf(new TransientServiceAttribute()).Should().Be(ServiceLifetime.Transient);
    }

    [VerifyTest]
    public void SettingLifetimeThroughTheInterface_IsRejected()
    {
        IServiceRegistrationAttribute attribute = new SingletonServiceAttribute();

        var exception = ThrowsExactly<Exception>(() => attribute.Lifetime = ServiceLifetime.Scoped);

        exception.Message.Should().Contain("not supported");
    }

    [VerifyTest]
    public void ServiceAttribute_DefaultsToAddRegistration()
    {
        new SingletonServiceAttribute().Using.Should().Be(RegistrationType.Add);
    }

    [VerifyTest]
    public void ServiceAttribute_RoundTripsItsProperties()
    {
        var attribute = new SingletonServiceAttribute
        {
            Key = "the-key",
            As = typeof(IThing),
            Using = RegistrationType.Try,
            Realm = typeof(AttributeTests),
        };

        Equals(attribute.Key, "the-key").Should().BeTrue();
        attribute.As.Should().Be(typeof(IThing));
        attribute.Using.Should().Be(RegistrationType.Try);
        attribute.Realm.Should().Be(typeof(AttributeTests));
    }

    [VerifyTest]
    public void ServiceAttribute_DefaultsItsOptionalPropertiesToNull()
    {
        var attribute = new TransientServiceAttribute();

        attribute.Key.Should().BeNull();
        attribute.As.Should().BeNull();
        attribute.Realm.Should().BeNull();
    }

    [VerifyTest]
    public void DependencyModuleAttribute_HasTheDocumentedDefaults()
    {
        var attribute = new DependencyModuleAttribute();

        attribute.OnlyRealm.Should().BeFalse();
        attribute.Using.Should().Be(RegistrationType.Add);
        attribute.GenerateAttribute.Should().BeTrue();
        attribute.RegisterJsonSerializers.Should().BeFalse();
        attribute.GenerateFactories.Should().BeFalse();
        attribute.GenerateUseMethod.Should().BeNull();
    }

    [VerifyTest]
    public void DependencyModuleAttribute_RoundTripsItsProperties()
    {
        var attribute = new DependencyModuleAttribute
        {
            OnlyRealm = true,
            Using = RegistrationType.Replace,
            GenerateAttribute = false,
            RegisterJsonSerializers = true,
            GenerateFactories = true,
            GenerateUseMethod = "UseThing",
        };

        attribute.OnlyRealm.Should().BeTrue();
        attribute.Using.Should().Be(RegistrationType.Replace);
        attribute.GenerateAttribute.Should().BeFalse();
        attribute.RegisterJsonSerializers.Should().BeTrue();
        attribute.GenerateFactories.Should().BeTrue();
        attribute.GenerateUseMethod.Should().Be("UseThing");
    }

    [VerifyTest]
    [Row(typeof(SingletonServiceAttribute))]
    [Row(typeof(ScopedServiceAttribute))]
    [Row(typeof(TransientServiceAttribute))]
    [Row(typeof(CrossWireServiceAttribute))]
    public void ServiceAttributes_TargetClassesAndMethods(Type attributeType)
    {
        var usage = attributeType
            .GetCustomAttributes(typeof(AttributeUsageAttribute), false)
            .Cast<AttributeUsageAttribute>()
            .Single();

        usage.ValidOn.HasFlag(AttributeTargets.Class).Should().BeTrue();
        usage.ValidOn.HasFlag(AttributeTargets.Method).Should().BeTrue();
        usage.AllowMultiple.Should().BeTrue();
        usage.Inherited.Should().BeFalse();
    }

    [VerifyTest]
    public void DependencyModuleAttribute_TargetsClassesAndAssemblies()
    {
        var usage = typeof(DependencyModuleAttribute)
            .GetCustomAttributes(typeof(AttributeUsageAttribute), false)
            .Cast<AttributeUsageAttribute>()
            .Single();

        usage.ValidOn.HasFlag(AttributeTargets.Class).Should().BeTrue();
        usage.ValidOn.HasFlag(AttributeTargets.Assembly).Should().BeTrue();
        usage.Inherited.Should().BeFalse();
    }

    private static ServiceLifetime LifetimeOf(IServiceRegistrationAttribute attribute) =>
        attribute.Lifetime;
}
