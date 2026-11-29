namespace SutProject.VerificationGlueTests.GenerateFactories;

public partial class GenerateFactoryTests
{
    [VerifyTest]
    [GenerateFactoryModule]
    public void ConstructGeneratedFactories(KeyedDependency keyedDependency, IDependencyOne dep)
    {
        Verify(keyedDependency is not null);
        Verify(dep is not null);

        Verify(dep.ScopedService is null);
        Verify(dep.SingletonService is null);

        Verify(keyedDependency.Registration.Key == "Keyed");
    }
}
