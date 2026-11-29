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
        Verify(dependencies.Count() == 1);
    }

    [VerifyTest]
    [CombinedModule]
    public void TwoModulesThatComposeOneModuleRegisterItOnce(
        IEnumerable<IDependencyOne> dependencies
    )
    {
        Verify(dependencies.Count() == 1);
    }

    [VerifyTest]
    [SecondarySutModule]
    public void AModuleNamedDirectlyAndThroughAnotherRegistersOnce(
        IEnumerable<ISingletonService> singletons
    )
    {
        Verify(singletons.Count() == 1);
    }
}

public partial class DuplicateModuleTests
{
    [VerifyTest]
    [DuplicateModule]
    public void DuplicateModuleTest(IEnumerable<IDependencyOne> dependencies)
    {
        Verify(dependencies.Count() == 1);
    }

    [VerifyTest]
    [CombinedModule]
    [DuplicateModule]
    public void CombinedAndDuplicateModuleTest(IEnumerable<IDependencyOne> dependencies)
    {
        Verify(dependencies.Count() == 1);
    }

    [VerifyTest]
    public void CombinedModuleAddModules()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddModules(new CombinedModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();

        var dependencies = serviceProvider.GetServices<IDependencyOne>();

        Verify(dependencies.Count() == 1);
    }

    [VerifyTest]
    public void MultipleDuplicatesAddModules()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddModules(new CombinedModule(), new DuplicateModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();

        var dependencies = serviceProvider.GetServices<IDependencyOne>();

        Verify(dependencies.Count() == 1);
    }
}
