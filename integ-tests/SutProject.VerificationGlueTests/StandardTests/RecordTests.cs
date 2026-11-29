namespace SutProject.VerificationGlueTests.StandardTests;

public partial class RecordServiceTests
{
    [VerifyTest]
    [SutModule]
    public void ResolveRecordService(IRecordService recordService)
    {
        Verify(recordService is not null);
        Verify(recordService!.GetName() == "RecordService");
    }

    [VerifyTest]
    [SutModule]
    public void RecordServiceIsSingleton(IRecordService first, IRecordService second)
    {
        Verify(ReferenceEquals(first, second));
    }
}

public partial class RecordModuleTests
{
    [VerifyTest]
    [RecordModule]
    public void ResolveServiceFromRecordModule(IRecordModuleService service)
    {
        Verify(service is not null);
        Verify(service!.Value == "FromRecordModule");
    }
}
