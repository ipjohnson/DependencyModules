using DependencyModules.Runtime;
using Microsoft.Extensions.DependencyInjection;
using SecondarySutProject;

namespace SutProject.VerificationGlueTests.StandardTests;

[SutModule]
public partial class ModuleDuplicationTests
{
    [VerifyTest]
    [SutModule]
    public void AModuleOnTheClassAndTheMethodRegistersOnce(IEnumerable<IDependencyOne> dependencies)
    {
        dependencies.Should().HaveCount(1);
    }

    [VerifyTest]
    [CombinedModule]
    public void TwoModulesThatComposeOneModuleRegisterItOnce(
        IEnumerable<IDependencyOne> dependencies
    )
    {
        dependencies.Should().HaveCount(1);
    }

    [VerifyTest]
    [SecondarySutModule]
    public void AModuleNamedDirectlyAndThroughAnotherRegistersOnce(
        IEnumerable<ISingletonService> singletons
    )
    {
        singletons.Should().HaveCount(1);
    }
}

public partial class DuplicateModuleTests
{
    [VerifyTest]
    [DuplicateModule]
    public void DuplicateModuleTest(IEnumerable<IDependencyOne> dependencies)
    {
        dependencies.Should().HaveCount(1);
    }

    [VerifyTest]
    [CombinedModule]
    [DuplicateModule]
    public void CombinedAndDuplicateModuleTest(IEnumerable<IDependencyOne> dependencies)
    {
        dependencies.Should().HaveCount(1);
    }

    [VerifyTest]
    public void CombinedModuleAddModules()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddModules(new CombinedModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();

        var dependencies = serviceProvider.GetServices<IDependencyOne>();

        dependencies.Should().HaveCount(1);
    }

    [VerifyTest]
    public void MultipleDuplicatesAddModules()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddModules(new CombinedModule(), new DuplicateModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();

        var dependencies = serviceProvider.GetServices<IDependencyOne>();

        dependencies.Should().HaveCount(1);
    }
}
