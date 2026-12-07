using DependencyModules.Runtime.Attributes;
using SecondarySutProject;

namespace SutProject.VerificationGlueTests.RealmTests;

[DependencyModule(OnlyRealm = true)]
public partial class FirstRealmModule;

[TransientService(
    As = typeof(IDependencyOne),
    Realm = typeof(FirstRealmModule),
    Using = RegistrationType.Add
)]
public class RealmDependencyOne(ISingletonService singletonService, IScopedService scopedService)
    : IDependencyOne
{
    public ISingletonService SingletonService { get; } = singletonService;

    public IScopedService ScopedService { get; } = scopedService;
}

public partial class RealmIsolationTests
{
    // SutProject.Tests writes these in the other order. DependencyModules.xUnit moves the
    // attributes declared in the test assembly after the others on one target, and VerificationGlue
    // keeps the source order, so only this order loads FirstRealmModule last under both.
    [VerifyTest]
    [SecondarySutModule]
    [FirstRealmModule]
    public void OverrideDependencyWithRealm(IDependencyOne dependencyOne)
    {
        dependencyOne.Should().BeAssignableTo<RealmDependencyOne>();
    }

    [VerifyTest]
    [TestRealmModule]
    public void AnOnlyRealmModuleRegistersItsRealmOnly(
        ITestRealmService realmService,
        IServiceProvider serviceProvider
    )
    {
        realmService.Should().BeAssignableTo<TestRealmService>();
        serviceProvider.GetService(typeof(IDependencyOne)).Should().BeNull();
    }
}
