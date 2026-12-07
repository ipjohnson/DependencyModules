using SecondarySutProject.ParameterizedModules;

namespace SutProject.VerificationGlueTests.StandardTests;

[Container<SutModule>]
public partial class ContainerOfModuleTests
{
    [VerifyTest]
    public void TheNamedModuleRegistersItsServices(IDependencyOne dependencyOne)
    {
        dependencyOne.Should().BeAssignableTo<DependencyOne>();
    }

    [VerifyTest]
    [ParameterizedModule("method-string", 5, C = "method-c")]
    public void TheModuleAttributesInScopeLoadWithIt(
        IDependencyOne dependencyOne,
        SomeRuntimeDependency dependency
    )
    {
        dependencyOne.Should().BeAssignableTo<DependencyOne>();
        dependency.SomeDependency.Should().Be("method-string");
    }
}
