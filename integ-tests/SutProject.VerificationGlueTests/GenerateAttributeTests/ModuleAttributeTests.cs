namespace SutProject.VerificationGlueTests.GenerateAttributeTests;

public partial class ModuleAttributeTests
{
    [VerifyTest]
    public void AssertGenerateAttribute()
    {
        var assembly = GetType().Assembly;

        var withAttributeType = assembly.GetType(
            typeof(ModuleWithAttribute).FullName + "Attribute"
        );

        Verify(withAttributeType is not null);

        var withoutAttributeType = assembly.GetType(
            typeof(ModuleWithoutAttribute).FullName + "Attribute"
        );

        Verify(withoutAttributeType is null);
    }
}
