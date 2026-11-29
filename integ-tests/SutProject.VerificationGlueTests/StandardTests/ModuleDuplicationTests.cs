using DependencyModules.Runtime.Attributes;
using SecondarySutProject;

namespace SutProject.VerificationGlueTests.StandardTests;

[DependencyModule]
[SutModule]
public partial class TestModule;

[DependencyModule]
[SutModule]
public partial class TestModule2;

[DependencyModule]
[TestModule]
[TestModule2]
public partial class CombinedModule;

[SutModule]
public partial class ModuleDuplicationTests
{
    [VerifyTest]
    [SutModule]
    public void AModuleOnTheClassAndTheMethodRegistersOnce(IEnumerable<IDependencyOne> dependencies)
    {
        Verify(dependencies.Count() == 1);
    }

    [VerifyTest]
    [CombinedModule]
    public void TwoModulesThatComposeOneModuleRegisterItOnce(
        IEnumerable<IDependencyOne> dependencies
    )
    {
        Verify(dependencies.Count() == 1);
    }

    [VerifyTest]
    [SecondarySutModule]
    public void AModuleNamedDirectlyAndThroughAnotherRegistersOnce(
        IEnumerable<ISingletonService> singletons
    )
    {
        Verify(singletons.Count() == 1);
    }
}
