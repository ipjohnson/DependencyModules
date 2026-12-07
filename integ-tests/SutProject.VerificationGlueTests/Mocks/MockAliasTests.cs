using DependencyModules.Testing.Attributes;
using VerificationGlue.Mocks;

namespace SutProject.VerificationGlueTests.Mocks;

// Both imported namespaces declare MockAttribute. [Mock] compiles because VerificationGlue.Tests
// adds a global MockAttribute alias to VerificationGlue.Mocks.MockAttribute.
[SutModule]
public partial class MockAliasTests
{
    [VerifyTest]
    public void MockBindsThroughTheAlias(
        IDependencyOne dependencyOne,
        [Mock] IScopedService scopedService
    )
    {
        dependencyOne.ScopedService.Should().BeSameAs(scopedService);
    }

    [VerifyTest]
    public void DependencyModulesMockIsReadTheSameWay(
        IDependencyOne dependencyOne,
        [DependencyModules.Testing.Attributes.Mock] ISingletonService singletonService
    )
    {
        singletonService.GetName().Returns("from DependencyModules' Mock");

        dependencyOne.SingletonService.GetName().Should().Be("from DependencyModules' Mock");
    }

    [VerifyTest]
    [TestExport(typeof(IScopedService), Implementation = typeof(ScopedService))]
    public void TheOtherTestingAttributesStillResolve(IDependencyOne dependencyOne)
    {
        dependencyOne.ScopedService.Should().BeAssignableTo<ScopedService>();
    }
}
