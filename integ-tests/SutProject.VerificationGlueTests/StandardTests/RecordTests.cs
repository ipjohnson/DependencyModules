namespace SutProject.VerificationGlueTests.StandardTests;

public partial class RecordServiceTests
{
    [VerifyTest]
    [SutModule]
    public void ResolveRecordService(IRecordService recordService)
    {
        recordService.Should().NotBeNull();
        recordService!.GetName().Should().Be("RecordService");
    }

    [VerifyTest]
    [SutModule]
    public void RecordServiceIsSingleton(IRecordService first, IRecordService second)
    {
        first.Should().BeSameAs(second);
    }
}

public partial class RecordModuleTests
{
    [VerifyTest]
    [RecordModule]
    public void ResolveServiceFromRecordModule(IRecordModuleService service)
    {
        service.Should().NotBeNull();
        service!.Value.Should().Be("FromRecordModule");
    }
}
