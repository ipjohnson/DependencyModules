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

        valuesArray.Length.Should().Be(3);
        valuesArray.Count(v => v.Value == "A").Should().Be(1);
        valuesArray.Count(v => v.Value == "B").Should().Be(1);
        valuesArray.Count(v => v.Value == "C").Should().Be(1);
    }
}
