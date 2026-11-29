using DependencyModules.Testing.Attributes;

namespace SutProject.VerificationGlueTests.TestFramework;

public record InjectModel(IDependencyOne DependencyOne, string StringValue);

[SutModule]
public partial class InjectValueTests
{
    [VerifyTest]
    public void InjectTestValue([InjectValues("Hello World!")] InjectModel injectModel)
    {
        Verify(injectModel.DependencyOne is DependencyOne);
        Verify(injectModel.StringValue == "Hello World!");
    }
}
