using System.Reflection;
using DependencyModules.Runtime;
using DependencyModules.Runtime.Attributes;
using DependencyModules.Runtime.Interfaces;

namespace SutProject.VerificationGlueTests.EnvironmentTests;

[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
public class SeededEnvironmentAttribute(string name) : Attribute, IModuleEnvironmentProvider
{
    public IModuleEnvironment? ProvideEnvironment(MethodInfo testMethod) =>
        new ModuleEnvironment(false, name);
}

public interface IGatedByEnvironment;

[SingletonService(Realm = typeof(SeededEnvironmentModule))]
[IfEnvironment("seeded-environment")]
public class GatedByEnvironment : IGatedByEnvironment;

[DependencyModule(OnlyRealm = true)]
public partial class SeededEnvironmentModule;

[SeededEnvironmentModule]
public partial class EnvironmentSeedingTests
{
    [VerifyTest]
    [SeededEnvironment("seeded-environment")]
    public void AGatedRegistrationAppliesUnderTheSeededEnvironment(
        IServiceProvider provider,
        IModuleEnvironment environment
    )
    {
        provider
            .GetService(typeof(IGatedByEnvironment))
            .Should()
            .BeAssignableTo<GatedByEnvironment>();
        environment.EnvironmentName.Should().Be("seeded-environment");
    }

    [VerifyTest]
    [SeededEnvironment("other-environment")]
    public void TheSameRegistrationIsAbsentUnderAnotherEnvironment(IServiceProvider provider)
    {
        provider.GetService(typeof(IGatedByEnvironment)).Should().BeNull();
    }

    /// <summary>
    /// The gate has to hold in the other direction, or the test above passes because the
    /// condition was never compiled in.
    /// </summary>
    [VerifyTest]
    public void TheSameRegistrationIsAbsentWithoutASeed(IServiceProvider provider)
    {
        provider.GetService(typeof(IGatedByEnvironment)).Should().BeNull();
    }
}

[SeededEnvironmentModule]
[SeededEnvironment("seeded-environment")]
public partial class EnvironmentSeedingPrecedenceTests
{
    [VerifyTest]
    public void AClassLevelSeedApplies(IServiceProvider provider)
    {
        provider
            .GetService(typeof(IGatedByEnvironment))
            .Should()
            .BeAssignableTo<GatedByEnvironment>();
    }

    [VerifyTest]
    [SeededEnvironment("inner-environment")]
    public void TheMethodsSeedBeatsTheClasses(
        IServiceProvider provider,
        IModuleEnvironment environment
    )
    {
        provider.GetService(typeof(IGatedByEnvironment)).Should().BeNull();
        environment.EnvironmentName.Should().Be("inner-environment");
    }
}

/// <summary>
/// A module that implements <see cref="IEnvironmentServiceCollectionConfiguration"/> gets the
/// seeded environment, not a parallel default.
/// </summary>
[EnvironmentAwareModule]
public partial class ModuleEnvironmentSeedingTests
{
    [VerifyTest]
    [SeededEnvironment("seeded-environment")]
    public void AModuleReadingTheEnvironmentSeesTheSeededOne(IEnvironmentDependency dependency)
    {
        dependency.EnvironmentName.Should().Be("seeded-environment");
    }

    [VerifyTest]
    public void WithoutASeedTheProcessDefaultApplies(IEnvironmentDependency dependency)
    {
        dependency.EnvironmentName.Should().Be(ModuleEnvironment.CreateDefault().EnvironmentName);
    }
}

[EnvironmentAwareModule]
[SeededEnvironment("outer-environment")]
public partial class ModuleEnvironmentSeedingPrecedenceTests
{
    [VerifyTest]
    public void AClassLevelSeedApplies(IEnvironmentDependency dependency)
    {
        dependency.EnvironmentName.Should().Be("outer-environment");
    }

    [VerifyTest]
    [SeededEnvironment("inner-environment")]
    public void TheMethodsSeedBeatsTheClasses(IEnvironmentDependency dependency)
    {
        dependency.EnvironmentName.Should().Be("inner-environment");
    }
}
