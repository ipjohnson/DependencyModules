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
        Verify(singletonService is not null);
        Verify(otherSingletonService is not null);
        Verify(ReferenceEquals(singletonService, otherSingletonService));
    }
}
