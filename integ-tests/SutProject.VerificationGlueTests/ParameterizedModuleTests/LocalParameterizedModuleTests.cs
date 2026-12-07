using SecondarySutProject.ParameterizedModules;

namespace SutProject.VerificationGlueTests.ParameterizedModuleTests;

public partial class LocalParameterizedModuleTests
{
    [VerifyTest]
    [LocalParameterizedModule]
    public void ParameterTest(SomeRuntimeDependency someRuntimeDependency)
    {
        someRuntimeDependency.SomeDependency.Should().Be("local-string");
        someRuntimeDependency.IntDependency.Should().Be(20);
        someRuntimeDependency.CValue.Should().Be("CValue");
    }
}
