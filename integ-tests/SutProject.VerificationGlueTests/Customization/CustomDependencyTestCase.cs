namespace SutProject.VerificationGlueTests.Customization;

[SutModule]
public partial class CustomDependencyTestCase
{
    [VerifyTest]
    [CustomServiceProvider]
    public void TestCase(ICustomTestDependency dependency)
    {
        Verify(dependency is CustomTestDependency);
    }
}
