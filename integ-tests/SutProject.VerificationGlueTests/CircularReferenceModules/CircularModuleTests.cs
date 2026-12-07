using SecondarySutProject.CircularReferenceModules;

namespace SutProject.VerificationGlueTests.CircularReferenceModules;

public partial class CircularModuleTests
{
    [VerifyTest]
    [ModuleA]
    public void LoadModuleATest(ServiceA serviceA, ServiceB serviceB)
    {
        serviceA.Should().NotBeNull();
        serviceB.Should().NotBeNull();
    }

    [VerifyTest]
    [ModuleB]
    public void LoadModuleBTest(ServiceA serviceA, ServiceB serviceB)
    {
        serviceA.Should().NotBeNull();
        serviceB.Should().NotBeNull();
    }

    [VerifyTest]
    [ModuleA]
    [ModuleB]
    public void LoadModuleBothTest(ServiceA serviceA, ServiceB serviceB)
    {
        serviceA.Should().NotBeNull();
        serviceB.Should().NotBeNull();
    }
}
