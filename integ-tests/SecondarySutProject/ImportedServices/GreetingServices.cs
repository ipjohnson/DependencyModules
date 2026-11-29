using Microsoft.Extensions.DependencyInjection;

namespace SecondarySutProject.ImportedServices;

public class ImportedGreeting(string text)
{
    public string Text { get; } = text;
}

public class ImportedGreetingMarker { }

/// <summary>
/// Registrations written as a plain extension method, for the [ImportServices] tests. Nothing here
/// uses DependencyModules.
/// </summary>
public static class GreetingServices
{
    public static IServiceCollection AddImportedGreeting(
        this IServiceCollection services,
        string name = "World",
        int count = 1,
        Func<string, string>? decorate = null
    )
    {
        var text = string.Join(" ", Enumerable.Repeat("Hello " + name, count));

        services.AddSingleton(new ImportedGreeting(decorate == null ? text : decorate(text)));
        services.AddSingleton<ImportedGreetingMarker>();

        return services;
    }

    public static IServiceCollection ConfigureImportedGreeting(this IServiceCollection services) =>
        services;
}
