namespace SutProject.VerificationGlueTests.Features;

public partial class OrderFeatureTests
{
    [VerifyTest]
    [FirstFeatureHandler]
    [SecondFeatureHandler]
    [ThirdFeatureHandler]
    public void OrderTest(IEnumerable<DependencyValue> values)
    {
        var valuesList = values as List<DependencyValue> ?? values.ToList();

        valuesList.Count.Should().Be(3);
        valuesList[0].Value.Should().Be("1");
        valuesList[1].Value.Should().Be("2");
        valuesList[2].Value.Should().Be("3");
    }
}
