using System.Linq;
using DependencyModules.Runtime;
using DependencyModules.Runtime.Interfaces;
using DependencyModules.Tests.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace DependencyModules.Specs.GeneratorTests;

/// <summary>
/// <c>[ImportServices]</c>. The registration methods live in a referenced library, so the generator
/// reads them from metadata the way it does for a package.
/// </summary>
public partial class ImportServicesTests
{
    private const string LibrarySource = """
        using System;
        using System.Linq;
        using Microsoft.Extensions.DependencyInjection;

        namespace ImportLibrary;

        public enum Tone { Plain, Loud }

        public class Greeting
        {
            public Greeting(string text) => Text = text;
            public string Text { get; }
        }

        public class Marker { }

        public static class Greetings
        {
            public static IServiceCollection AddGreeting(
                this IServiceCollection services,
                string name = "World",
                int repeat = 1,
                Tone tone = Tone.Loud,
                Func<string, string>? decorate = null)
            {
                var text = string.Concat(Enumerable.Repeat("Hello " + name, repeat));
                if (tone == Tone.Loud) { text = text + "!"; }
                if (decorate != null) { text = decorate(text); }
                services.AddSingleton(new Greeting(text));
                services.AddSingleton<Marker>();
                return services;
            }

            // Not selected: the name does not start with Add and an uppercase letter.
            public static IServiceCollection ConfigureGreeting(this IServiceCollection services) =>
                services;

            public static void Address(this IServiceCollection services) { }
        }

        public static class NoAdd
        {
            public static IServiceCollection ConfigureThing(this IServiceCollection services) => services;
            public static void Address(this IServiceCollection services) { }
        }

        public static class TwoAdds
        {
            public static void AddFirst(this IServiceCollection services) { }
            public static void AddSecond(this IServiceCollection services) { }
        }

        public static class Concrete
        {
            public static void AddConcrete(this ServiceCollection services) { }
        }

        public class Connection
        {
            public Connection(string value) => Value = value;
            public string Value { get; }
        }

        public static class Required
        {
            public static void AddConnection(this IServiceCollection services, string connection) =>
                services.AddSingleton(new Connection(connection));
        }

        public static class OtherName
        {
            public static void AddOther(this IServiceCollection services, int name = 3) { }
        }

        public class Label
        {
            public Label(string value) => Value = value;
            public string Value { get; }
        }

        public static class SharedName
        {
            public static void AddLabel(this IServiceCollection services, string name = "Label") =>
                services.AddSingleton(new Label(name));
        }
        """;

    private const string Preamble = """
        using DependencyModules.Runtime.Attributes;
        using ImportLibrary;

        namespace TestNamespace;

        """;

    private static (MetadataReference Reference, System.Reflection.Assembly Assembly) Library() =>
        GeneratorTestHarness.CompileLibrary(LibrarySource, "ImportServicesLibrary");

    private static GeneratorResult Run(string source) =>
        GeneratorTestHarness.Run(
            new Dictionary<string, string> { ["Test.cs"] = Preamble + source },
            additionalReferences: new[] { Library().Reference }
        );

    private static GeneratedAssembly Load(string source, IModuleEnvironment? environment = null) =>
        GeneratedAssembly.Create(
            Preamble + source,
            environment: environment,
            additionalReferences: new[] { Library().Reference }
        );

    private static string GreetingText(GeneratedAssembly assembly)
    {
        var greetingType = Library().Assembly.GetType("ImportLibrary.Greeting")!;
        var greeting = assembly.BuildProvider().GetRequiredService(greetingType);

        return (string)greetingType.GetProperty("Text")!.GetValue(greeting)!;
    }

    private static int MarkerCount(GeneratedAssembly assembly) =>
        assembly.Services.Count(d => d.ServiceType.FullName == "ImportLibrary.Marker");

    [VerifyTest]
    public void TheAddMethodOfAReferencedType_RegistersItsServices()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        GreetingText(assembly).Should().Be("Hello World!");
        MarkerCount(assembly).Should().Be(1);
    }

    [VerifyTest]
    public void TwoModulesImportingOneMethod_RunItOnce()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class OtherModule;

            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            [OtherModule]
            public partial class TestModule;
            """
        );

        MarkerCount(assembly).Should().Be(1);
    }

    [VerifyTest]
    public void TwoModulesPassedToAddModules_RunTheMethodOnce()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class OtherModule;

            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        var services = new ServiceCollection();
        services.AddModules(
            (IDependencyModule)Activator.CreateInstance(assembly.Type("TestModule"))!,
            (IDependencyModule)Activator.CreateInstance(assembly.Type("OtherModule"))!
        );

        services.Count(d => d.ServiceType.FullName == "ImportLibrary.Marker").Should().Be(1);
    }

    [VerifyTest]
    public void ANamedMethod_IsSelected()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings), "ConfigureGreeting")]
            public partial class TestModule;
            """
        );

        result.Errors.Any().Should().BeFalse();
        result
            .GeneratedSources.Values.Any(s => s.Contains("ConfigureGreeting(services)"))
            .Should()
            .BeTrue();
    }

    [VerifyTest]
    public void TheImportAttribute_IsNotCreatedAsAModule()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        result
            .GeneratedSources.Values.Any(s =>
                s.Contains(
                    "new global::DependencyModules.Runtime.Attributes.ImportServicesAttribute"
                )
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void Parameters_BecomeModuleProperties()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        var module = assembly.Type("TestModule");

        (module.GetProperty("Name")?.PropertyType).Should().Be(typeof(string));
        (module.GetProperty("Repeat")?.PropertyType).Should().Be(typeof(int));
        (module.GetProperty("Decorate")?.PropertyType).Should().Be(typeof(Func<string, string>));
        (module.GetProperty("Name")?.CanWrite).Should().Be(true);
    }

    [VerifyTest]
    public void AttributeLegalParameters_AreSetFromTheModuleAttribute()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class GreetingModule;

            [DependencyModule]
            [GreetingModule(Name = "Ann", Repeat = 2, Tone = Tone.Plain)]
            public partial class TestModule;
            """
        );

        GreetingText(assembly).Should().Be("Hello AnnHello Ann");
    }

    [VerifyTest]
    public void AFuncParameter_IsNotOnTheModuleAttribute()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        var attribute = assembly.Type("TestModuleAttribute");

        attribute.GetProperty("Decorate").Should().BeNull();
        attribute.GetProperty("Name").Should().NotBeNull();
    }

    [VerifyTest]
    public void DefaultValues_AreKeptWhenTheAttributeSetsNothing()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class GreetingModule;

            [DependencyModule]
            [GreetingModule]
            public partial class TestModule;
            """
        );

        GreetingText(assembly).Should().Be("Hello World!");
    }

    [VerifyTest]
    public void AFuncParameter_IsSetInCode()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        var module = (IDependencyModule)Activator.CreateInstance(assembly.Type("TestModule"))!;
        Func<string, string> decorate = text => "<" + text + ">";
        module.GetType().GetProperty("Decorate")!.SetValue(module, decorate);

        var services = new ServiceCollection();
        services.AddModules(module);

        var greetingType = Library().Assembly.GetType("ImportLibrary.Greeting")!;
        var greeting = services.BuildServiceProvider().GetRequiredService(greetingType);

        ((string)greetingType.GetProperty("Text")!.GetValue(greeting)!)
            .Should()
            .Be("<Hello World!>");
    }

    [VerifyTest]
    public void AModuleProperty_IsPassedAndNotDuplicated()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule
            {
                public string Name { get; set; } = "Bob";

                public override bool Equals(object? obj) => obj is TestModule;

                public override int GetHashCode() => 1;
            }
            """
        );

        GreetingText(assembly).Should().Be("Hello Bob!");
    }

    [VerifyTest]
    public void AStoredConstructorParameter_IsPassed()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Required))]
            public partial class TestModule
            {
                private readonly string _connection;

                public TestModule(string connection)
                {
                    _connection = connection;
                }
            }
            """
        );

        result.Errors.Any().Should().BeFalse();
        result
            .GeneratedSources.Values.Any(s =>
                s.Contains("AddConnection(services, this._connection)")
            )
            .Should()
            .BeTrue();
    }

    [VerifyTest]
    public void ARequiredParameter_BecomesAConstructorParameter()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Required))]
            public partial class ConnectionModule;

            [DependencyModule]
            [ConnectionModule("Server=.")]
            public partial class TestModule;
            """
        );

        var connectionType = Library().Assembly.GetType("ImportLibrary.Connection")!;
        var connection = assembly.BuildProvider().GetRequiredService(connectionType);

        ((string)connectionType.GetProperty("Value")!.GetValue(connection)!)
            .Should()
            .Be("Server=.");
    }

    [VerifyTest]
    public void ARequiredParameterWithADeclaredConstructor_IsReported()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Required))]
            public partial class TestModule
            {
                public TestModule(int other) { }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0035");

        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage().Should().Contain("connection");
    }

    [VerifyTest]
    public void AClassWithNoAddMethod_IsReportedWithItsCandidates()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(NoAdd))]
            public partial class TestModule;
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0032");
        var message = diagnostic.GetMessage();

        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        message.Should().Contain("ConfigureThing(IServiceCollection)");
        message.Should().Contain("Address(IServiceCollection)");
    }

    [VerifyTest]
    public void AClassWithTwoAddMethods_IsReportedWithBoth()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(TwoAdds))]
            public partial class TestModule;
            """
        );

        var message = Single(result.GeneratorDiagnostics, d => d.Id == "DM0032").GetMessage();

        message.Should().Contain("more than one Add method");
        message.Should().Contain("AddFirst");
        message.Should().Contain("AddSecond");
    }

    [VerifyTest]
    public void AMissingNamedMethod_IsReported()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings), "AddNothing")]
            public partial class TestModule;
            """
        );

        var message = Single(result.GeneratorDiagnostics, d => d.Id == "DM0033").GetMessage();

        message.Should().Contain("AddNothing");
        message.Should().Contain("AddGreeting");
    }

    [VerifyTest]
    public void AConcreteServiceCollectionParameter_IsReported()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Concrete))]
            public partial class TestModule;
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0034");

        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage().Should().Contain("AddConcrete(ServiceCollection)");
    }

    [VerifyTest]
    public void TwoParametersWithOneNameAndDifferentTypes_AreReported()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            [ImportServices(typeof(OtherName))]
            public partial class TestModule;
            """
        );

        var message = Single(result.GeneratorDiagnostics, d => d.Id == "DM0036").GetMessage();

        message.Should().Contain("'name'");
        message.Should().Contain("string");
    }

    [VerifyTest]
    public void TwoParametersWithOneNameAndType_ShareOneProperty()
    {
        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            [ImportServices(typeof(SharedName))]
            public partial class GreetingModule;

            [DependencyModule]
            [GreetingModule(Name = "Ann")]
            public partial class TestModule;
            """
        );

        var labelType = Library().Assembly.GetType("ImportLibrary.Label")!;
        var label = assembly.BuildProvider().GetRequiredService(labelType);

        GreetingText(assembly).Should().Be("Hello Ann!");
        ((string)labelType.GetProperty("Value")!.GetValue(label)!).Should().Be("Ann");
        assembly.Type("GreetingModule").GetProperties().Count(p => p.Name == "Name").Should().Be(1);
    }

    [VerifyTest]
    public void GeneratedMembers_TakePartInEquality()
    {
        var result = Run(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        result.GeneratorDiagnostics.Any(d => d.Id == "DM0018").Should().BeFalse();

        var assembly = Load(
            """
            [DependencyModule]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        var type = assembly.Type("TestModule");

        object Create(string name)
        {
            var module = Activator.CreateInstance(type)!;
            type.GetProperty("Name")!.SetValue(module, name);
            return module;
        }

        Create("A").Equals(Create("A")).Should().BeTrue();
        Create("A").GetHashCode().Should().Be(Create("A").GetHashCode());
        Create("A").Equals(Create("B")).Should().BeFalse();
    }

    [VerifyTest]
    public void TheEnvironment_LimitsTheMethod()
    {
        const string source = """
            [DependencyModule]
            [ImportServices(typeof(Greetings), Environment = "Development")]
            public partial class TestModule;
            """;

        var development = Load(source, new ModuleEnvironment("development"));
        var production = Load(source, new ModuleEnvironment("Production"));

        MarkerCount(development).Should().Be(1);
        MarkerCount(production).Should().Be(0);
    }

    [VerifyTest]
    public void AnOnlyRealmModule_RunsTheMethod()
    {
        var assembly = Load(
            """
            [DependencyModule(OnlyRealm = true)]
            [ImportServices(typeof(Greetings))]
            public partial class TestModule;
            """
        );

        MarkerCount(assembly).Should().Be(1);
    }
}
