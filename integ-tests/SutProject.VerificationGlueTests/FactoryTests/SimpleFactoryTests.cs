using DependencyModules.Runtime.Attributes;

namespace SutProject.VerificationGlueTests.FactoryTests;

[DependencyModule(OnlyRealm = true)]
public partial class FactoryModule { }

public static class FactoryClass
{
    [SingletonService(Realm = typeof(FactoryModule))]
    public static IDependencyOne FactoryService(
        ISingletonService singletonService,
        IScopedService scopedService
    )
    {
        return new DependencyOne(singletonService, scopedService);
    }

    [SingletonService(Realm = typeof(FactoryModule))]
    public static ISingletonService SingletonService(IServiceProvider serviceProvider)
    {
        return new SingletonService();
    }

    [ScopedService(Realm = typeof(FactoryModule))]
    public static IScopedService ScopedService()
    {
        return new ScopedService();
    }
}

public partial class SimpleFactoryTests
{
    [VerifyTest]
    [FactoryModule]
    public void FactoryTest(IDependencyOne dependencyOne)
    {
        dependencyOne.Should().NotBeNull();
    }
}
