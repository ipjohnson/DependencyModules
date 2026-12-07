namespace SutProject.VerificationGlueTests.GenerateFactories;

public partial class GenerateFactoryTests
{
    [VerifyTest]
    [GenerateFactoryModule]
    public void ConstructGeneratedFactories(KeyedDependency keyedDependency, IDependencyOne dep)
    {
        keyedDependency.Should().NotBeNull();
        dep.Should().NotBeNull();

        dep.ScopedService.Should().BeNull();
        dep.SingletonService.Should().BeNull();

        keyedDependency.Registration.Key.Should().Be("Keyed");
    }
}
