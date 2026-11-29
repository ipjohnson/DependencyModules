using SecondarySutProject.ParameterizedModules;

namespace SutProject.VerificationGlueTests.StandardTests;

[Container<SutModule>]
public partial class ContainerOfModuleTests
{
    [VerifyTest]
    public void TheNamedModuleRegistersItsServices(IDependencyOne dependencyOne)
    {
        Verify(dependencyOne is DependencyOne);
    }

    [VerifyTest]
    [ParameterizedModule("method-string", 5, C = "method-c")]
    public void TheModuleAttributesInScopeLoadWithIt(
        IDependencyOne dependencyOne,
        SomeRuntimeDependency dependency
    )
    {
        Verify(dependencyOne is DependencyOne);
        Verify(dependency.SomeDependency == "method-string");
    }
}
