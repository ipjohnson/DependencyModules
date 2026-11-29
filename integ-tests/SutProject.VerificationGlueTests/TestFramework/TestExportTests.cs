using DependencyModules.Testing.Attributes;
using Microsoft.Extensions.DependencyInjection;
using VerificationGlue.Mocks;

namespace SutProject.VerificationGlueTests.TestFramework;

public class ExportedSingletonService : ISingletonService
{
    public string GetName() => nameof(ExportedSingletonService);
}

[SutModule]
public partial class TestExportTests
{
    [VerifyTest]
    [TestExport(typeof(ISingletonService), Implementation = typeof(ExportedSingletonService))]
    public void OverridesARegistrationForOneTest(ISingletonService singletonService)
    {
        Verify(singletonService is ExportedSingletonService);
    }

    [VerifyTest]
    public void TheOverrideDoesNotLeakIntoTheNextTest(ISingletonService singletonService)
    {
        Verify(singletonService is SingletonService);
    }

    [VerifyTest]
    [TestExport(
        typeof(ISingletonService),
        Implementation = typeof(ExportedSingletonService),
        Lifetime = ServiceLifetime.Singleton
    )]
    public void HonoursTheLifetimeItIsGiven(
        ISingletonService first,
        IServiceProvider serviceProvider
    )
    {
        Verify(ReferenceEquals(serviceProvider.GetRequiredService<ISingletonService>(), first));
    }
}

// DM0021 reports a [Mock] and a [TestExport] that name one service on the same method, so the
// export is on the class here.
[SutModule]
[TestExport(typeof(ISingletonService), Implementation = typeof(ExportedSingletonService))]
public partial class MockBeatsTestExportTests
{
    [VerifyTest]
    public void TheClassExportApplies(IDependencyOne dependencyOne)
    {
        Verify(dependencyOne.SingletonService is ExportedSingletonService);
    }

    [VerifyTest]
    public void AMockBeatsTheExport(
        IDependencyOne dependencyOne,
        [Mock] ISingletonService singletonService
    )
    {
        singletonService.GetName().Returns("mocked");

        Verify(ReferenceEquals(dependencyOne.SingletonService, singletonService));
        Verify(dependencyOne.SingletonService.GetName() == "mocked");
    }
}
