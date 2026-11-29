using DependencyModules.Runtime;
using DependencyModules.xUnit.Attributes;
using Microsoft.Extensions.DependencyInjection;
using SecondarySutProject.ImportedServices;
using Xunit;

namespace SutProject.Tests.ImportServicesTests;

public class ImportServicesTests
{
    [ModuleTest]
    [GreetingImportModule]
    public void TheImportedMethodRegistersItsServices(ImportedGreeting greeting)
    {
        Assert.Equal("Hello World", greeting.Text);
    }

    [ModuleTest]
    [GreetingImportModule(Name = "Ann", Count = 2)]
    public void TheModuleAttributeSetsTheParameters(ImportedGreeting greeting)
    {
        Assert.Equal("Hello Ann Hello Ann", greeting.Text);
    }

    [ModuleTest]
    [GreetingImportModule]
    [SecondGreetingImportModule]
    public void TwoImportingModulesRunTheMethodOnce(IEnumerable<ImportedGreetingMarker> markers)
    {
        Assert.Single(markers);
    }

    [Fact]
    public void AFuncParameterIsSetInCode()
    {
        var services = new ServiceCollection();

        services.AddModules(
            new GreetingImportModule { Decorate = text => text.ToUpperInvariant() },
            new SecondGreetingImportModule()
        );

        var provider = services.BuildServiceProvider();

        Assert.Equal("HELLO WORLD", provider.GetRequiredService<ImportedGreeting>().Text);
        Assert.Single(provider.GetServices<ImportedGreetingMarker>());
    }
}
