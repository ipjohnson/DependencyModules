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
        Verify(someRuntimeDependency.SomeDependency == "local-string");
        Verify(someRuntimeDependency.IntDependency == 20);
        Verify(someRuntimeDependency.CValue == "CValue");
    }

    [VerifyTest]
    [SecondaryParameterizedModule]
    public void AModuleThatComposesAParameterizedModulePassesItsArguments(
        SomeRuntimeDependency someRuntimeDependency
    )
    {
        Verify(someRuntimeDependency.SomeDependency == "test-string");
        Verify(someRuntimeDependency.IntDependency == 10);
    }
}
