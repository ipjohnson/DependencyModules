using SecondarySutProject.ParameterizedModules;

namespace SutProject.VerificationGlueTests.ParameterizedModuleTests;

public partial class ParameterizedModuleTests
{
    [VerifyTest]
    [ParameterizedModule("local-string", 20, C = "CValue")]
    public void ConstructorArgumentsAndNamedPropertiesReachTheModule(
        SomeRuntimeDependency someRuntimeDependency
    )
    {
        someRuntimeDependency.SomeDependency.Should().Be("local-string");
        someRuntimeDependency.IntDependency.Should().Be(20);
        someRuntimeDependency.CValue.Should().Be("CValue");
    }

    [VerifyTest]
    [SecondaryParameterizedModule]
    public void AModuleThatComposesAParameterizedModulePassesItsArguments(
        SomeRuntimeDependency someRuntimeDependency
    )
    {
        someRuntimeDependency.SomeDependency.Should().Be("test-string");
        someRuntimeDependency.IntDependency.Should().Be(10);
    }
}
