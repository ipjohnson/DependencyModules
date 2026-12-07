namespace SutProject.VerificationGlueTests.DuplicateNames;

/// <summary>
/// Paired with <see cref="SecondDuplicateNameTests"/>: both declare a [VerifyTest] method with the
/// same name. A test ID built from the bare method name collides across classes, and a runner
/// can drop the duplicate without failing, so both of these must still run.
/// </summary>
public partial class FirstDuplicateNameTests
{
    [VerifyTest]
    [SutModule]
    public void SharedMethodName(IDependencyOne dependency)
    {
        dependency.Should().NotBeNull();
    }
}
