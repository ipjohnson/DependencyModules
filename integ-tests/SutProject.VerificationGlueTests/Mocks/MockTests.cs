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
        dependencyOne.ScopedService.Should().BeSameAs(scopedService);
        (scopedService is not ScopedService).Should().BeTrue();
    }

    [VerifyTest]
    public void AMockSetUpWithReturnsAnswersTheService(
        [Mock] ISingletonService singletonService,
        IDependencyOne dependencyOne
    )
    {
        singletonService.GetName().Returns("mocked");

        dependencyOne.SingletonService.GetName().Should().Be("mocked");
    }

    [VerifyTest]
    public void ATestWithoutTheMockGetsTheRealService(IDependencyOne dependencyOne)
    {
        dependencyOne.ScopedService.Should().BeAssignableTo<ScopedService>();
        dependencyOne.SingletonService.Should().BeAssignableTo<SingletonService>();
    }
}
