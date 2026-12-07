using SecondarySutProject;

namespace SutProject.VerificationGlueTests.StandardTests;

[SutModule]
public partial class SimpleResolveTests
{
    [VerifyTest]
    public void SimpleTest(IDependencyOne dependencyOne)
    {
        dependencyOne.Should().BeAssignableTo<DependencyOne>();
        dependencyOne.SingletonService.Should().BeAssignableTo<SingletonService>();
        dependencyOne.ScopedService.Should().BeAssignableTo<ScopedService>();
    }

    [VerifyTest]
    public void ResolveServiceProvider(
        IDependencyOne dependencyOne,
        IServiceProvider serviceProvider
    )
    {
        serviceProvider.GetService(typeof(IDependencyOne)).Should().BeAssignableTo<DependencyOne>();
        dependencyOne.Should().BeAssignableTo<DependencyOne>();
    }
}

public partial class SecondarySutProjectTests
{
    [VerifyTest]
    [SecondarySutModule]
    public void OverrideDependency(IDependencyOne dependencyOne)
    {
        dependencyOne.Should().BeAssignableTo<BetterDependencyOne>();
    }
}
