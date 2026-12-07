using DependencyModules.Runtime;
using DependencyModules.Runtime.Attributes;
using DependencyModules.Runtime.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.EnvironmentTests;

public class TestEnvironment : IModuleEnvironment
{
    public string EnvironmentName { get; }

    private readonly Dictionary<string, string> _values;

    public TestEnvironment(string environmentName, Dictionary<string, string>? values = null)
    {
        EnvironmentName = environmentName;
        _values = values ?? new Dictionary<string, string>();
    }

    public string? Value(string name)
    {
        return _values.TryGetValue(name, out var value) ? value : null;
    }
}

public interface IEnvironmentDependency
{
    string EnvironmentName { get; }
}

public class EnvironmentDependency(string environmentName) : IEnvironmentDependency
{
    public string EnvironmentName { get; } = environmentName;
}

[DependencyModule]
public partial class EnvironmentAwareModule : IEnvironmentServiceCollectionConfiguration
{
    public void ConfigureServices(IServiceCollection services, IModuleEnvironment environment)
    {
        var envName = environment.EnvironmentName;
        services.AddSingleton<IEnvironmentDependency>(new EnvironmentDependency(envName));
    }
}

[DependencyModule]
public partial class DualConfigModule
    : IServiceCollectionConfiguration,
        IEnvironmentServiceCollectionConfiguration
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(new StringMarker("from-configure"));
    }

    public void ConfigureServices(IServiceCollection services, IModuleEnvironment environment)
    {
        var envName = environment.EnvironmentName;
        services.AddSingleton<IEnvironmentDependency>(new EnvironmentDependency(envName));
    }
}

public class StringMarker(string value)
{
    public string Value { get; } = value;
}

public partial class EnvironmentConfigurationTests
{
    [VerifyTest]
    public void EnvironmentPassedToModule_WhenRegistered()
    {
        var serviceCollection = new ServiceCollection();
        var environment = new TestEnvironment("Production");

        serviceCollection.AddModules(environment, new EnvironmentAwareModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();
        var dependency = serviceProvider.GetRequiredService<IEnvironmentDependency>();

        dependency.EnvironmentName.Should().Be("Production");
    }

    /// <summary>
    /// No environment supplied means the process default rather than null.
    /// </summary>
    [VerifyTest]
    public void ProcessEnvironment_WhenNotRegistered()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddModules(new EnvironmentAwareModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();
        var dependency = serviceProvider.GetRequiredService<IEnvironmentDependency>();

        dependency.EnvironmentName.Should().Be(ModuleEnvironment.CreateDefault().EnvironmentName);
    }

    /// <summary>
    /// An application with genuinely no environment says so, and gets a real object rather than a
    /// null to branch on.
    /// </summary>
    [VerifyTest]
    public void ModuleEnvironmentNone_HasNoNameAndNoValues()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddModules(ModuleEnvironment.None, new EnvironmentAwareModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();
        var dependency = serviceProvider.GetRequiredService<IEnvironmentDependency>();

        dependency.EnvironmentName.Should().Be("");
    }

    [VerifyTest]
    public void EnvironmentRegisteredAsSingleton_WhenProvided()
    {
        var serviceCollection = new ServiceCollection();
        var environment = new TestEnvironment("Development");

        serviceCollection.AddModules(environment, new EnvironmentAwareModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();
        var resolved = serviceProvider.GetRequiredService<IModuleEnvironment>();

        resolved.Should().BeSameAs(environment);
    }

    [VerifyTest]
    public void EnvironmentValues_AccessibleInModule()
    {
        var serviceCollection = new ServiceCollection();
        var values = new Dictionary<string, string>
        {
            { "Region", "us-east-1" },
            { "Feature.NewUI", "true" },
        };
        var environment = new TestEnvironment("Staging", values);

        serviceCollection.AddModules(environment, new EnvironmentAwareModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();
        var resolved = serviceProvider.GetRequiredService<IModuleEnvironment>();

        resolved.Value("Region").Should().Be("us-east-1");
        resolved.Value("Feature.NewUI").Should().Be("true");
        resolved.Value("NonExistent").Should().BeNull();
    }

    [VerifyTest]
    public void BothConfigurationInterfaces_CalledCorrectly()
    {
        var serviceCollection = new ServiceCollection();
        var environment = new TestEnvironment("Test");

        serviceCollection.AddModules(environment, new DualConfigModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();
        var envDep = serviceProvider.GetRequiredService<IEnvironmentDependency>();
        var marker = serviceProvider.GetRequiredService<StringMarker>();

        envDep.EnvironmentName.Should().Be("Test");
        marker.Value.Should().Be("from-configure");
    }

    /// <summary>
    /// Nothing supplied registers the process default, so the environment that decided the
    /// registrations is the same one that resolves.
    /// </summary>
    [VerifyTest]
    public void NullEnvironmentParameter_RegistersTheProcessDefault()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddModules((IModuleEnvironment?)null, new EnvironmentAwareModule());

        // The registered instance is the one that decided the registrations. CreateDefault builds a
        // fresh environment per call, so the invariant is that these are the same object, not that
        // either matches something asked for later.
        var registrations = serviceCollection
            .Where(descriptor => descriptor.ServiceType == typeof(IModuleEnvironment))
            .ToList();
        registrations.Count.Should().Be(1);
        var registered = registrations[0];

        var serviceProvider = serviceCollection.BuildServiceProvider();

        registered
            .ImplementationInstance.Should()
            .BeSameAs(serviceProvider.GetRequiredService<IModuleEnvironment>());
        serviceProvider
            .GetRequiredService<IModuleEnvironment>()
            .EnvironmentName.Should()
            .Be(ModuleEnvironment.CreateDefault().EnvironmentName);
    }

    /// <summary>
    /// An environment the application supplied is never displaced by the default.
    /// </summary>
    [VerifyTest]
    public void SuppliedEnvironmentIsNotReplacedByTheDefault()
    {
        var serviceCollection = new ServiceCollection();
        var environment = new TestEnvironment("Staging");

        serviceCollection.AddModules(environment, new EnvironmentAwareModule());

        var serviceProvider = serviceCollection.BuildServiceProvider();

        serviceProvider.GetRequiredService<IModuleEnvironment>().Should().BeSameAs(environment);
        serviceCollection.Count(d => d.ServiceType == typeof(IModuleEnvironment)).Should().Be(1);
    }
}
