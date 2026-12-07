using DependencyModules.Runtime.Attributes;

namespace SutProject.VerificationGlueTests.RegistrationTypeTests;

[DependencyModule(OnlyRealm = true)]
[SutModule]
public partial class TryWithSutModule;

[DependencyModule(OnlyRealm = true)]
public partial class TryWithoutSutModule;

[DependencyModule(Using = RegistrationType.Try, OnlyRealm = true)]
[SutModule]
public partial class TryAtModuleLevelWithSutModule;

[SingletonService(Using = RegistrationType.Try, Realm = typeof(TryWithSutModule))]
[SingletonService(Using = RegistrationType.Try, Realm = typeof(TryWithoutSutModule))]
#pragma warning disable CS8618
public class TryDependency : IDependencyOne
{
    public ISingletonService SingletonService { get; }

    public IScopedService ScopedService { get; }
}

#pragma warning restore CS8618

public partial class TryRegistrationTests
{
    [VerifyTest]
    [TryWithSutModule]
    public void TryWithSut(IDependencyOne service)
    {
        service.GetType().Should().Be(typeof(DependencyOne));
    }

    [VerifyTest]
    [TryWithoutSutModule]
    public void TryWithoutSut(IDependencyOne service)
    {
        service.GetType().Should().Be(typeof(TryDependency));
    }

    [VerifyTest]
    [TryAtModuleLevelWithSutModule]
    public void TryModuleLevelSut(IDependencyOne service)
    {
        service.GetType().Should().Be(typeof(DependencyOne));
    }
}
