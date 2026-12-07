using DependencyModules.Runtime;
using Microsoft.Extensions.DependencyInjection;
using SecondarySutProject.ImportedServices;

namespace SutProject.VerificationGlueTests.ImportServicesTests;

public partial class ImportServicesTests
{
    [VerifyTest]
    [GreetingImportModule]
    public void TheImportedMethodRegistersItsServices(ImportedGreeting greeting)
    {
        greeting.Text.Should().Be("Hello World");
    }

    [VerifyTest]
    [GreetingImportModule(Name = "Ann", Count = 2)]
    public void TheModuleAttributeSetsTheParameters(ImportedGreeting greeting)
    {
        greeting.Text.Should().Be("Hello Ann Hello Ann");
    }

    [VerifyTest]
    [GreetingImportModule]
    [SecondGreetingImportModule]
    public void TwoImportingModulesRunTheMethodOnce(IEnumerable<ImportedGreetingMarker> markers)
    {
        markers.Count().Should().Be(1);
    }

    [VerifyTest]
    public void AFuncParameterIsSetInCode()
    {
        var services = new ServiceCollection();

        services.AddModules(
            new GreetingImportModule { Decorate = text => text.ToUpperInvariant() },
            new SecondGreetingImportModule()
        );

        var provider = services.BuildServiceProvider();

        provider.GetRequiredService<ImportedGreeting>().Text.Should().Be("HELLO WORLD");
        provider.GetServices<ImportedGreetingMarker>().Count().Should().Be(1);
    }
}
