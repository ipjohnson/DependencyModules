using SecondarySutProject.CircularReferenceModules;

namespace SutProject.VerificationGlueTests.CircularReferenceModules;

public partial class CircularModuleTests
{
    [VerifyTest]
    [ModuleA]
    public void LoadModuleATest(ServiceA serviceA, ServiceB serviceB)
    {
        Verify(serviceA is not null);
        Verify(serviceB is not null);
    }

    [VerifyTest]
    [ModuleB]
    public void LoadModuleBTest(ServiceA serviceA, ServiceB serviceB)
    {
        Verify(serviceA is not null);
        Verify(serviceB is not null);
    }

    [VerifyTest]
    [ModuleA]
    [ModuleB]
    public void LoadModuleBothTest(ServiceA serviceA, ServiceB serviceB)
    {
        Verify(serviceA is not null);
        Verify(serviceB is not null);
    }
}
