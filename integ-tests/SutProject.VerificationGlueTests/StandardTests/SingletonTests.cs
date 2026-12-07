namespace SutProject.VerificationGlueTests.StandardTests;

public partial class SingletonTests
{
    [VerifyTest]
    [SutModule]
    public void ResolveSingleton(
        ISingletonService singletonService,
        ISingletonService otherSingletonService
    )
    {
        singletonService.Should().NotBeNull();
        otherSingletonService.Should().NotBeNull();
        singletonService.Should().BeSameAs(otherSingletonService);
    }
}
