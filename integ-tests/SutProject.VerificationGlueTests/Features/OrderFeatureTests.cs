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

        Verify(valuesList.Count == 3);
        Verify(valuesList[0].Value == "1");
        Verify(valuesList[1].Value == "2");
        Verify(valuesList[2].Value == "3");
    }
}
