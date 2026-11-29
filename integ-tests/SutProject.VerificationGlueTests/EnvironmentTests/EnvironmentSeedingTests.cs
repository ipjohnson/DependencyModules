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
        Verify(provider.GetService(typeof(IGatedByEnvironment)) is GatedByEnvironment);
        Verify(environment.EnvironmentName == "seeded-environment");
    }

    [VerifyTest]
    [SeededEnvironment("other-environment")]
    public void TheSameRegistrationIsAbsentUnderAnotherEnvironment(IServiceProvider provider)
    {
        Verify(provider.GetService(typeof(IGatedByEnvironment)) is null);
    }

    /// <summary>
    /// The gate has to hold in the other direction, or the test above passes because the
    /// condition was never compiled in.
    /// </summary>
    [VerifyTest]
    public void TheSameRegistrationIsAbsentWithoutASeed(IServiceProvider provider)
    {
        Verify(provider.GetService(typeof(IGatedByEnvironment)) is null);
    }
}

[SeededEnvironmentModule]
[SeededEnvironment("seeded-environment")]
public partial class EnvironmentSeedingPrecedenceTests
{
    [VerifyTest]
    public void AClassLevelSeedApplies(IServiceProvider provider)
    {
        Verify(provider.GetService(typeof(IGatedByEnvironment)) is GatedByEnvironment);
    }

    [VerifyTest]
    [SeededEnvironment("inner-environment")]
    public void TheMethodsSeedBeatsTheClasses(
        IServiceProvider provider,
        IModuleEnvironment environment
    )
    {
        Verify(provider.GetService(typeof(IGatedByEnvironment)) is null);
        Verify(environment.EnvironmentName == "inner-environment");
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
        Verify(dependency.EnvironmentName == "seeded-environment");
    }

    [VerifyTest]
    public void WithoutASeedTheProcessDefaultApplies(IEnvironmentDependency dependency)
    {
        Verify(dependency.EnvironmentName == ModuleEnvironment.CreateDefault().EnvironmentName);
    }
}

[EnvironmentAwareModule]
[SeededEnvironment("outer-environment")]
public partial class ModuleEnvironmentSeedingPrecedenceTests
{
    [VerifyTest]
    public void AClassLevelSeedApplies(IEnvironmentDependency dependency)
    {
        Verify(dependency.EnvironmentName == "outer-environment");
    }

    [VerifyTest]
    [SeededEnvironment("inner-environment")]
    public void TheMethodsSeedBeatsTheClasses(IEnvironmentDependency dependency)
    {
        Verify(dependency.EnvironmentName == "inner-environment");
    }
}
