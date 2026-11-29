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
