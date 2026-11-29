using SecondarySutProject.ParameterizedModules;

namespace SutProject.VerificationGlueTests.ParameterizedModuleTests;

public partial class LocalParameterizedModuleTests
{
    [VerifyTest]
    [LocalParameterizedModule]
    public void ParameterTest(SomeRuntimeDependency someRuntimeDependency)
    {
        Verify(someRuntimeDependency.SomeDependency == "local-string");
        Verify(someRuntimeDependency.IntDependency == 20);
        Verify(someRuntimeDependency.CValue == "CValue");
    }
}
