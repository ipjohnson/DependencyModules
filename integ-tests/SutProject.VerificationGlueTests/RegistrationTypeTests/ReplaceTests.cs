using DependencyModules.Runtime.Attributes;

namespace SutProject.VerificationGlueTests.RegistrationTypeTests;

[DependencyModule(OnlyRealm = true)]
[SutModule]
public partial class ReplaceModule { }

[SingletonService(Using = RegistrationType.Replace, Realm = typeof(ReplaceModule))]
public class ReplaceDependency : IDependencyOne
{
    public ReplaceDependency(ISingletonService singletonService, IScopedService scopedService)
    {
        SingletonService = singletonService;
        ScopedService = scopedService;
    }

    public ISingletonService SingletonService { get; }

    public IScopedService ScopedService { get; }
}

public partial class ReplaceTests
{
    [VerifyTest]
    [ReplaceModule]
    public void ReplaceTest(IEnumerable<IDependencyOne> dependencies)
    {
        var dependenciesList = dependencies.ToList();
        dependenciesList.Count.Should().Be(1);
        dependenciesList[0].GetType().Should().Be(typeof(ReplaceDependency));
    }
}
