using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.KeyedTests;

public partial class KeyedRegistrationTests
{
    [VerifyTest]
    [KeyedModule]
    public void AKeyTest(IServiceProvider serviceProvider)
    {
        var aService = serviceProvider.GetKeyedService<IKeyedRegistration>("A");

        Verify(aService is not null);
        Verify(aService!.Key == "A");
    }

    [VerifyTest]
    [KeyedModule]
    public void BKeyTest(IServiceProvider serviceProvider)
    {
        var aService = serviceProvider.GetKeyedService<IKeyedRegistration>("B");

        Verify(aService is not null);
        Verify(aService!.Key == "B");
    }

    [VerifyTest]
    [KeyedModule]
    public void CKeyTest(IServiceProvider serviceProvider)
    {
        var aService = serviceProvider.GetKeyedService<IKeyedRegistration>("C");

        Verify(aService is not null);
        Verify(aService!.Key == "C");
    }

    [VerifyTest]
    [KeyedModule]
    public void AllKeyTest(
        [FromKeyedServices("A")] IKeyedRegistration aService,
        [FromKeyedServices("B")] IKeyedRegistration bService,
        [FromKeyedServices("C")] IKeyedRegistration cService
    )
    {
        Verify(aService is not null);
        Verify(bService is not null);
        Verify(cService is not null);
        Verify(aService.Key == "A");
        Verify(bService.Key == "B");
        Verify(cService.Key == "C");
    }
}
