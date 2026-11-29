using DependencyModules.Runtime.Attributes;

namespace SutProject.VerificationGlueTests.StandardTests;

[DependencyModule(OnlyRealm = true)]
[SutModule]
public partial class AutoRegisterModule { }

[SingletonService(Realm = typeof(AutoRegisterModule))]
public class InheritDependencyOne(ISingletonService singletonService, IScopedService scopedService)
    : DependencyOne(singletonService, scopedService),
        IDependencyOne { }

public partial class AutoRegistrationTest
{
    [VerifyTest]
    [AutoRegisterModule]
    public void AutoRegisterClassWithInheritance(IDependencyOne dependencyOne)
    {
        Verify(dependencyOne.GetType() == typeof(InheritDependencyOne));
    }
}
