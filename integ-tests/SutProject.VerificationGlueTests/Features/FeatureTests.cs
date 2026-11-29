namespace SutProject.VerificationGlueTests.Features;

public partial class FeatureTests
{
    [VerifyTest]
    [FeatureModuleHandler]
    [FeatureModuleA]
    [FeatureModuleB]
    [FeatureModuleC]
    public void FeatureTest(IEnumerable<DependencyValue> values)
    {
        var valuesArray = values.ToArray();

        Verify(valuesArray.Length == 3);
        Verify(valuesArray.Count(v => v.Value == "A") == 1);
        Verify(valuesArray.Count(v => v.Value == "B") == 1);
        Verify(valuesArray.Count(v => v.Value == "C") == 1);
    }
}
