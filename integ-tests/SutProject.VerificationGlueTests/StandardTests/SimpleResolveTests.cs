using SecondarySutProject;

namespace SutProject.VerificationGlueTests.StandardTests;

[SutModule]
public partial class SimpleResolveTests
{
    [VerifyTest]
    public void SimpleTest(IDependencyOne dependencyOne)
    {
        Verify(dependencyOne is DependencyOne);
        Verify(dependencyOne.SingletonService is SingletonService);
        Verify(dependencyOne.ScopedService is ScopedService);
    }

    [VerifyTest]
    public void ResolveServiceProvider(
        IDependencyOne dependencyOne,
        IServiceProvider serviceProvider
    )
    {
        Verify(serviceProvider.GetService(typeof(IDependencyOne)) is DependencyOne);
        Verify(dependencyOne is DependencyOne);
    }
}

public partial class SecondarySutProjectTests
{
    [VerifyTest]
    [SecondarySutModule]
    public void OverrideDependency(IDependencyOne dependencyOne)
    {
        Verify(dependencyOne is BetterDependencyOne);
    }
}
