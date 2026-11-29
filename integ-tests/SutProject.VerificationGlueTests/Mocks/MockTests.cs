using VerificationGlue.Mocks;

namespace SutProject.VerificationGlueTests.Mocks;

[SutModule]
public partial class MockTests
{
    [VerifyTest]
    public void TheServiceReceivesTheMock(
        IDependencyOne dependencyOne,
        [Mock] IScopedService scopedService
    )
    {
        Verify(ReferenceEquals(dependencyOne.ScopedService, scopedService));
        Verify(scopedService is not ScopedService);
    }

    [VerifyTest]
    public void AMockSetUpWithReturnsAnswersTheService(
        [Mock] ISingletonService singletonService,
        IDependencyOne dependencyOne
    )
    {
        singletonService.GetName().Returns("mocked");

        Verify(dependencyOne.SingletonService.GetName() == "mocked");
    }

    [VerifyTest]
    public void ATestWithoutTheMockGetsTheRealService(IDependencyOne dependencyOne)
    {
        Verify(dependencyOne.ScopedService is ScopedService);
        Verify(dependencyOne.SingletonService is SingletonService);
    }
}
