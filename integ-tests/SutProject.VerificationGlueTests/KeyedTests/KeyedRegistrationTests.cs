using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.KeyedTests;

public partial class KeyedRegistrationTests
{
    [VerifyTest]
    [KeyedModule]
    public void AKeyTest(IServiceProvider serviceProvider)
    {
        var aService = serviceProvider.GetKeyedService<IKeyedRegistration>("A");

        aService.Should().NotBeNull();
        aService!.Key.Should().Be("A");
    }

    [VerifyTest]
    [KeyedModule]
    public void BKeyTest(IServiceProvider serviceProvider)
    {
        var aService = serviceProvider.GetKeyedService<IKeyedRegistration>("B");

        aService.Should().NotBeNull();
        aService!.Key.Should().Be("B");
    }

    [VerifyTest]
    [KeyedModule]
    public void CKeyTest(IServiceProvider serviceProvider)
    {
        var aService = serviceProvider.GetKeyedService<IKeyedRegistration>("C");

        aService.Should().NotBeNull();
        aService!.Key.Should().Be("C");
    }

    [VerifyTest]
    [KeyedModule]
    public void AllKeyTest(
        [FromKeyedServices("A")] IKeyedRegistration aService,
        [FromKeyedServices("B")] IKeyedRegistration bService,
        [FromKeyedServices("C")] IKeyedRegistration cService
    )
    {
        aService.Should().NotBeNull();
        bService.Should().NotBeNull();
        cService.Should().NotBeNull();
        aService.Key.Should().Be("A");
        bService.Key.Should().Be("B");
        cService.Key.Should().Be("C");
    }
}
