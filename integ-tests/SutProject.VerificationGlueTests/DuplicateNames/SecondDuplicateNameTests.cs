namespace SutProject.VerificationGlueTests.DuplicateNames;

/// <summary>
/// See <see cref="FirstDuplicateNameTests"/>.
/// </summary>
public partial class SecondDuplicateNameTests
{
    [VerifyTest]
    [SutModule]
    public void SharedMethodName(IDependencyOne dependency)
    {
        Verify(dependency is not null);
    }
}
