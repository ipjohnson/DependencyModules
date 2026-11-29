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
        Verify(greeting.Text == "Hello World");
    }

    [VerifyTest]
    [GreetingImportModule(Name = "Ann", Count = 2)]
    public void TheModuleAttributeSetsTheParameters(ImportedGreeting greeting)
    {
        Verify(greeting.Text == "Hello Ann Hello Ann");
    }

    [VerifyTest]
    [GreetingImportModule]
    [SecondGreetingImportModule]
    public void TwoImportingModulesRunTheMethodOnce(IEnumerable<ImportedGreetingMarker> markers)
    {
        Verify(markers.Count() == 1);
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

        Verify(provider.GetRequiredService<ImportedGreeting>().Text == "HELLO WORLD");
        Verify(provider.GetServices<ImportedGreetingMarker>().Count() == 1);
    }
}
