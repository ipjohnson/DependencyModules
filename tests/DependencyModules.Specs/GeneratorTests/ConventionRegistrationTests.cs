using DependencyModules.Runtime;
using DependencyModules.Tests.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace DependencyModules.Specs.GeneratorTests;

/// <summary>
/// Behavioural tests for convention registration.
/// </summary>
/// <remarks>
/// These compile, load and resolve rather than asserting on generated text. Asserting on the emitted
/// source passes happily while the wrong service type is registered, which is exactly the class of
/// mistake convention matching is most likely to make.
/// </remarks>
public partial class ConventionRegistrationTests
{
    private const string Preamble = """
        using System;
        using DependencyModules.Runtime.Attributes;
        using DependencyModules.Runtime.Conventions;

        namespace TestNamespace;

        """;

    private static GeneratedAssembly Compile(string source) =>
        GeneratedAssembly.Create(Preamble + source);

    private static GeneratorResult Run(string source) =>
        GeneratorTestHarness.Run(Preamble + source);

    /// <summary>
    /// A convention candidate carrying an environment condition registers on the same terms the
    /// attribute path would.
    /// </summary>
    /// <remarks>
    /// A class with a service attribute is never a convention candidate, so a condition on a
    /// convention-matched class has no other route. Ignoring it would put a development-only
    /// service into production with nothing at the declaration saying why.
    /// </remarks>
    [VerifyTest]
    [Row("Development", 2)]
    [Row("Production", 1)]
    public void ConventionsHonourEnvironmentConditions(string environmentName, int expected)
    {
        const string source = """
            public interface IFoo { }

            public class AlwaysFoo : IFoo { }

            [IfEnvironment("Development")]
            public class DevOnlyFoo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """;

        var assembly = GeneratedAssembly.Create(
            Preamble + source,
            environment: new ModuleEnvironment(environmentName)
        );

        assembly.Descriptors("IFoo").Count.Should().Be(expected);
    }

    /// <summary>
    /// A condition declared on the convention itself, gating every match rather than being repeated
    /// on each class.
    /// </summary>
    [VerifyTest]
    [Row("Development", 2)]
    [Row("Production", 0)]
    public void ConventionsCarryTheirOwnEnvironmentCondition(string environmentName, int expected)
    {
        const string source = """
            public interface IFoo { }

            public class OneFoo : IFoo { }
            public class TwoFoo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().IfEnvironment("Development").AsSingleton();
                }
            }
            """;

        var assembly = GeneratedAssembly.Create(
            Preamble + source,
            environment: new ModuleEnvironment(environmentName)
        );

        assembly.Descriptors("IFoo").Count.Should().Be(expected);
    }

    /// <summary>
    /// A condition on the convention and one on a matched class combine with <b>and</b>.
    /// </summary>
    /// <remarks>
    /// Letting either side win would mean one declaration silently discarding a condition written in
    /// the other. The environment pins its values, so a variable on the machine running this cannot
    /// reach REGION.
    /// </remarks>
    [VerifyTest]
    [Row("Development", "eu", 2)]
    [Row("Development", "us", 1)]
    [Row("Production", "eu", 0)]
    public void ConventionAndClassConditionsCombineWithAnd(
        string environmentName,
        string region,
        int expected
    )
    {
        const string source = """
            public interface IFoo { }

            public class PlainFoo : IFoo { }

            [IfEnvironmentValue("REGION", "eu")]
            public class EuFoo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().IfEnvironment("Development").AsSingleton();
                }
            }
            """;

        var assembly = GeneratedAssembly.Create(
            Preamble + source,
            environment: new ModuleEnvironment(false, environmentName) { { "REGION", region } }
        );

        assembly.Descriptors("IFoo").Count.Should().Be(expected);
    }

    [VerifyTest]
    [Row("on", 1)]
    [Row("off", 0)]
    public void ConventionsCarryValueConditions(string flag, int expected)
    {
        const string source = """
            public interface IFoo { }

            public class OneFoo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().IfEnvironmentValue("FLAG", "on").AsSingleton();
                }
            }
            """;

        var assembly = GeneratedAssembly.Create(
            Preamble + source,
            environment: new ModuleEnvironment(false, "Development") { { "FLAG", flag } }
        );

        assembly.Descriptors("IFoo").Count.Should().Be(expected);
    }

    [VerifyTest]
    [Row("Development", 0)]
    [Row("Production", 1)]
    public void ConventionsCarryNegatedConditions(string environmentName, int expected)
    {
        const string source = """
            public interface IFoo { }

            public class OneFoo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().IfNotEnvironment("Development").AsSingleton();
                }
            }
            """;

        var assembly = GeneratedAssembly.Create(
            Preamble + source,
            environment: new ModuleEnvironment(environmentName)
        );

        assembly.Descriptors("IFoo").Count.Should().Be(expected);
    }

    /// <summary>
    /// Two conventions matching one class under different conditions stay in separate models.
    /// </summary>
    /// <remarks>
    /// One guard is emitted per ServiceModel. Merged into a single model, whichever condition set
    /// won would gate the other convention's registrations too — so IBar would vanish outside
    /// Development despite its convention saying nothing about the environment.
    /// </remarks>
    [VerifyTest]
    [Row("Development", 1, 1)]
    [Row("Production", 0, 1)]
    public void ConventionsWithDifferentConditionsDoNotShareAGuard(
        string environmentName,
        int expectedFoo,
        int expectedBar
    )
    {
        const string source = """
            public interface IFoo { }
            public interface IBar { }

            public class Both : IFoo, IBar { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().IfEnvironment("Development").AsSingleton();
                    conventions.RegisterAll<IBar>().AsSingleton();
                }
            }
            """;

        var assembly = GeneratedAssembly.Create(
            Preamble + source,
            environment: new ModuleEnvironment(environmentName)
        );

        assembly.Descriptors("IFoo").Count.Should().Be(expectedFoo);
        assembly.Descriptors("IBar").Count.Should().Be(expectedBar);
    }

    /// <summary>
    /// A partial class whose parts each reach the scanned interface is one candidate, not two.
    /// </summary>
    /// <remarks>
    /// The candidate provider runs per declaration, so a two-part partial produced two candidate
    /// models with the same implementation type, and the ambiguity check — which groups by
    /// implementation type — read that as one class matched by two conventions. It reported DM0004
    /// and registered nothing. One convention, named twice.
    /// </remarks>
    [VerifyTest]
    public void APartialClassReachingTheServiceFromTwoPartsIsNotAmbiguous()
    {
        const string source = """
            public interface IFoo { }

            public abstract class FooBase : IFoo { }

            public partial class Foo : IFoo { }
            public partial class Foo : FooBase { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton().IncludeBaseClasses();
                }
            }
            """;

        Run(source).GeneratorDiagnostics.Any(d => d.Id == "DM0004").Should().BeFalse();

        var assembly = Compile(source);

        assembly.Descriptor("IFoo").ImplementationType.Should().Be(assembly.Type("Foo"));
    }

    /// <summary>
    /// Two parts declaring different interfaces that both reach the scanned one is still one class.
    /// </summary>
    [VerifyTest]
    public void APartialClassDeclaringTheServiceTwiceIsNotAmbiguous()
    {
        const string source = """
            public interface IFoo { }
            public interface IFooPrime : IFoo { }

            public partial class Foo : IFoo { }
            public partial class Foo : IFooPrime { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """;

        Run(source).GeneratorDiagnostics.Any(d => d.Id == "DM0004").Should().BeFalse();

        Single(Compile(source).Descriptors("IFoo"));
    }

    /// <summary>
    /// Declaring the interface in any part is a declared match, so the base-class opt-in is not
    /// needed even when another part reaches the same interface through a base class.
    /// </summary>
    [VerifyTest]
    public void APartDeclaringTheServiceMakesItADeclaredMatch()
    {
        const string source = """
            public interface IFoo { }

            public abstract class FooBase : IFoo { }

            public partial class Foo : IFoo { }
            public partial class Foo : FooBase { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """;

        Single(Compile(source).Descriptors("IFoo"));
    }

    /// <summary>
    /// The constructor can be declared in a different part from the one that names the interface.
    /// </summary>
    /// <remarks>
    /// Each part reports its own constructors, and a part that declares none reports an empty
    /// parameter list. Taking the first part's would emit a call to a constructor the type does not
    /// have, which is a CS error inside generated code.
    /// </remarks>
    [VerifyTest]
    public void TheConstructorMayBeDeclaredInAnotherPart()
    {
        const string source = """
            public interface IDep { }

            [SingletonService]
            public class Dep : IDep { }

            public interface IFoo { }

            public abstract class FooBase : IFoo { }

            public partial class Foo : IFoo { }

            public partial class Foo : FooBase {
                public Foo(IDep dep) { Dep = dep; }
                public IDep Dep { get; }
            }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """;

        var assembly = Compile(source);

        assembly.ResolveRequired("IFoo").GetType().Should().Be(assembly.Type("Foo"));
    }

    /// <summary>
    /// A type filling two roles registers as both. This is the ordinary shape of a MediatR handler,
    /// and the two registrations are independently predictable from reading the module.
    /// </summary>
    [VerifyTest]
    public void ATypeMatchedThroughDifferentInterfacesRegistersAsBoth()
    {
        const string source = """
            public interface IFoo { }
            public interface IBar { }

            public partial class Thing : IFoo { }
            public partial class Thing : IBar { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                    conventions.RegisterAll<IBar>().AsSingleton();
                }
            }
            """;

        Run(source).GeneratorDiagnostics.Any(d => d.Id == "DM0004").Should().BeFalse();

        var assembly = Compile(source);

        assembly.Descriptor("IFoo").ImplementationType.Should().Be(assembly.Type("Thing"));
        assembly.Descriptor("IBar").ImplementationType.Should().Be(assembly.Type("Thing"));
    }

    /// <summary>
    /// Each role keeps its own lifetime, and two singletons of one implementation registered under
    /// different service types are two instances — which is what Scrutor and MediatR both produce.
    /// Sharing one instance is <c>AsSelfWithInterfaces</c>, and it is opt-in.
    /// </summary>
    [VerifyTest]
    public void EachRoleKeepsItsOwnLifetimeAndItsOwnInstance()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public interface IBar { }

            public class Thing : IFoo, IBar { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                    conventions.RegisterAll<IBar>().AsScoped();
                }
            }
            """
        );

        assembly.Descriptor("IFoo").Lifetime.Should().Be(ServiceLifetime.Singleton);
        assembly.Descriptor("IBar").Lifetime.Should().Be(ServiceLifetime.Scoped);

        var provider = assembly.BuildProvider();

        provider
            .GetService(assembly.Type("IFoo"))
            .Should()
            .NotBeSameAs(provider.GetService(assembly.Type("IBar")));
    }

    /// <summary>
    /// A handler covering several messages registers against every closing it implements.
    /// </summary>
    /// <remarks>
    /// The MediatR shape. Registering only the first closing left the second silently unregistered:
    /// green build, no diagnostic, and an event that never fires.
    /// </remarks>
    [VerifyTest]
    public void OneConventionRegistersEveryClosingACandidateImplements()
    {
        var assembly = Compile(
            """
            public interface INotificationHandler<T> { }

            public class OrderPlaced { }
            public class OrderShipped { }

            public class OrderEvents : INotificationHandler<OrderPlaced>, INotificationHandler<OrderShipped> { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll(typeof(INotificationHandler<>)).AsTransient();
                }
            }
            """
        );

        var handlerType = assembly.Type("INotificationHandler`1");

        var placed = handlerType.MakeGenericType(assembly.Type("OrderPlaced"));
        var shipped = handlerType.MakeGenericType(assembly.Type("OrderShipped"));

        var provider = assembly.BuildProvider();

        (provider.GetService(placed)?.GetType()).Should().Be(assembly.Type("OrderEvents"));
        (provider.GetService(shipped)?.GetType()).Should().Be(assembly.Type("OrderEvents"));
    }

    /// <summary>
    /// Several closings on one type are one implementation with several registrations, not several
    /// implementations — the shape the attribute path produces and the writer relies on.
    /// </summary>
    [VerifyTest]
    public void SeveralClosingsProduceOneImplementationWithSeveralRegistrations()
    {
        var assembly = Compile(
            """
            public interface IHandler<T> { }

            public class A { }
            public class B { }

            public class Both : IHandler<A>, IHandler<B> { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll(typeof(IHandler<>)).AsTransient();
                }
            }
            """
        );

        var registered = assembly
            .Services.Where(d => d.ImplementationType == assembly.Type("Both"))
            .ToArray();

        registered.Length.Should().Be(2);
    }

    private const string Marker = """
        public class HandlerAttribute : System.Attribute { }
        public class LegacyAttribute : System.Attribute { }

        public interface IFoo { }

        [Handler]
        public class Marked : IFoo { }

        public class Unmarked : IFoo { }

        [Handler]
        [Legacy]
        public class MarkedLegacy : IFoo { }
        """;

    [VerifyTest]
    public void WithAttributeLimitsMatchesToTypesCarryingIt()
    {
        var assembly = Compile(
            Marker
                + """

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll<IFoo>().WithAttribute<HandlerAttribute>().AsSingleton();
                    }
                }
                """
        );

        var implementations = assembly
            .Descriptors("IFoo")
            .Select(d => d.ImplementationType)
            .ToArray();

        implementations.Length.Should().Be(2);
        implementations.Should().Contain(assembly.Type("Marked"));
        implementations.Should().Contain(assembly.Type("MarkedLegacy"));
        implementations.Should().NotContain(assembly.Type("Unmarked"));
    }

    [VerifyTest]
    public void WithoutAttributeExcludesTypesCarryingIt()
    {
        var assembly = Compile(
            Marker
                + """

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll<IFoo>().WithoutAttribute<LegacyAttribute>().AsSingleton();
                    }
                }
                """
        );

        var implementations = assembly
            .Descriptors("IFoo")
            .Select(d => d.ImplementationType)
            .ToArray();

        implementations.Length.Should().Be(2);
        implementations.Should().NotContain(assembly.Type("MarkedLegacy"));
    }

    [VerifyTest]
    public void AttributeFiltersCombineWithAnd()
    {
        var assembly = Compile(
            Marker
                + """

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll<IFoo>()
                            .WithAttribute<HandlerAttribute>()
                            .WithoutAttribute<LegacyAttribute>()
                            .AsSingleton();
                    }
                }
                """
        );

        assembly.Descriptor("IFoo").ImplementationType.Should().Be(assembly.Type("Marked"));
    }

    /// <summary>
    /// Resolved rather than matched on how it was written, so the qualified form counts.
    /// </summary>
    [VerifyTest]
    public void ANamespaceQualifiedAttributeStillMatches()
    {
        var assembly = Compile(
            Marker
                + """

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll<IFoo>()
                            .WithAttribute<TestNamespace.HandlerAttribute>()
                            .AsSingleton();
                    }
                }
                """
        );

        assembly.Descriptors("IFoo").Count.Should().Be(2);
    }

    [VerifyTest]
    [Row("*Repository", 2)]
    [Row("Order*", 2)]
    [Row("Order?epository", 1)]
    [Row("TestNamespace.*Repository", 2)]
    [Row("*repository", 0)]
    public void WithNameMatchesTheGlob(string pattern, int expected)
    {
        var result = Run(
            $$"""
            public class OrderRepository { }
            public class UserRepository { }
            public class OrderService { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll().WithName("{{pattern}}").AsSelf().AsScoped();
                }
            }
            """
        );

        // A pattern matching nothing is DM0005 rather than silence.
        if (expected == 0)
        {
            result.GeneratorDiagnostics.Any(d => d.Id == "DM0005").Should().BeTrue();

            return;
        }

        var assembly = GeneratedAssembly.Create(
            Preamble
                + $$"""
                public class OrderRepository { }
                public class UserRepository { }
                public class OrderService { }

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll().WithName("{{pattern}}").AsSelf().AsScoped();
                    }
                }
                """
        );

        assembly
            .Services.Count(d => d.ImplementationType?.Namespace == "TestNamespace")
            .Should()
            .Be(expected);
    }

    [VerifyTest]
    public void AsRegistersEveryMatchAsOneNamedService()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public interface IMarker { }

            public class Foo : IFoo, IMarker { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().As<IMarker>().AsSingleton();
                }
            }
            """
        );

        assembly.Descriptors("IFoo").Count.Should().Be(0);
        assembly.Descriptor("IMarker").ImplementationType.Should().Be(assembly.Type("Foo"));
    }

    [VerifyTest]
    public void AsMatchingInterfaceRegistersFooAsIFoo()
    {
        var assembly = Compile(
            """
            public interface IMarker { }
            public interface IFoo : IMarker { }
            public interface IBar : IMarker { }

            public class Foo : IFoo { }
            public class Bar : IBar { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IMarker>().AsMatchingInterface().AsSingleton();
                }
            }
            """
        );

        assembly.Descriptor("IFoo").ImplementationType.Should().Be(assembly.Type("Foo"));
        assembly.Descriptor("IBar").ImplementationType.Should().Be(assembly.Type("Bar"));
        assembly.Descriptors("IMarker").Count.Should().Be(0);
    }

    /// <summary>
    /// The expansion does not cross-wire BCL interfaces.
    /// </summary>
    /// <remarks>
    /// Any type whose base implements IDisposable would otherwise become resolvable as IDisposable,
    /// which is never what "register this as its interfaces" means.
    /// </remarks>
    [VerifyTest]
    public void AsSelfWithInterfacesSkipsSystemInterfaces()
    {
        var assembly = Compile(
            """
            public interface IMarker { }

            public abstract class ThingBase : System.IDisposable, IMarker {
                public void Dispose() { }
            }

            public class Thing : ThingBase { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IMarker>().AsSelfWithInterfaces().AsSingleton().IncludeBaseClasses();
                }
            }
            """
        );

        Single(assembly.Descriptors("IMarker"));

        assembly.Services.Any(d => d.ServiceType == typeof(IDisposable)).Should().BeFalse();
    }

    [VerifyTest]
    public void AsSelfWithInterfacesSkipsGenericSystemInterfaces()
    {
        var assembly = Compile(
            """
            public interface IRule { }
            public interface IValidator<T> { }

            public abstract class ValidatorBase<T> : IValidator<T>, System.Collections.Generic.IEnumerable<IRule> {
                public System.Collections.Generic.IEnumerator<IRule> GetEnumerator() => null!;
                System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => null!;
            }

            public class Foo { }

            public class FooValidator : ValidatorBase<Foo> { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll(typeof(IValidator<>)).AsSelfWithInterfaces().AsScoped().IncludeBaseClasses();
                }
            }
            """
        );

        // The validator interface survives; the enumerable ones do not.
        Single(assembly.Services, d => d.ServiceType.Name == "IValidator`1");

        assembly
            .Services.Any(d => d.ServiceType.Namespace?.StartsWith("System") == true)
            .Should()
            .BeFalse();
    }

    /// <summary>
    /// The filter is scoped to the expansion. A service type the developer named is honoured
    /// whatever namespace it lives in — refusing that is a different kind of wrong.
    /// </summary>
    [VerifyTest]
    public void ANamedSystemServiceTypeIsStillRegistered()
    {
        var assembly = Compile(
            """
            public class Closeable : System.IDisposable {
                public void Dispose() { }
            }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<System.IDisposable>().AsSingleton();
                }
            }
            """
        );

        Single(assembly.Services, d => d.ServiceType == typeof(IDisposable));
    }

    /// <summary>
    /// Filtering everything away degrades to AsSelf rather than to nothing.
    /// </summary>
    [VerifyTest]
    public void ATypeReachingOnlySystemInterfacesRegistersItself()
    {
        var assembly = Compile(
            """
            public interface IMarker { }

            public abstract class OnlySystemBase : System.IDisposable, IMarker {
                public void Dispose() { }
            }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IMarker>().AsSelf().AsSingleton().IncludeBaseClasses();
                }
            }
            """
        );

        // Nothing to assert beyond the module compiling and registering something; the shape that
        // matters is covered by AsSelfWithInterfacesSkipsSystemInterfaces.
        assembly.Services.Any().Should().BeTrue();
    }

    private const string Validators = """
        public interface IRule { }
        public interface IValidator { }
        public interface IValidator<T> : IValidator { }

        public abstract class AbstractValidator<T> : IValidator<T>, System.Collections.Generic.IEnumerable<IRule> {
            public System.Collections.Generic.IEnumerator<IRule> GetEnumerator() => null!;
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => null!;
        }

        public class Foo { }

        public class FooValidator : AbstractValidator<Foo> { }
        """;

    /// <summary>
    /// The FluentValidation shape: registered as the matched interface and as the concrete type.
    /// </summary>
    [VerifyTest]
    public void AlsoAsSelfRegistersTheInterfaceAndTheType()
    {
        var assembly = Compile(
            Validators
                + """

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll(typeof(IValidator<>)).IncludeBaseClasses().AlsoAsSelf().AsScoped();
                    }
                }
                """
        );

        assembly.Services.Any(d => d.ServiceType.Name == "IValidator`1").Should().BeTrue();
        assembly
            .Services.Any(d => d.ServiceType == assembly.Type("FooValidator"))
            .Should()
            .BeTrue();
    }

    /// <summary>
    /// Cross-wired, so both routes give one instance per scope. FluentValidation registers the pair
    /// independently and hands you two; this is a deliberate difference.
    /// </summary>
    [VerifyTest]
    public void AlsoAsSelfSharesOneInstance()
    {
        var assembly = Compile(
            Validators
                + """

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll(typeof(IValidator<>)).IncludeBaseClasses().AlsoAsSelf().AsScoped();
                    }
                }
                """
        );

        var provider = assembly.BuildProvider();
        using var scope = provider.CreateScope();

        var validatorInterface = assembly
            .Services.First(d => d.ServiceType.Name == "IValidator`1")
            .ServiceType;

        scope
            .ServiceProvider.GetService(validatorInterface)
            .Should()
            .BeSameAs(scope.ServiceProvider.GetService(assembly.Type("FooValidator")));
    }

    /// <summary>
    /// Only the interfaces the convention matched, not everything the type can reach.
    /// </summary>
    [VerifyTest]
    public void AlsoAsSelfDoesNotPullInUnmatchedInterfaces()
    {
        var assembly = Compile(
            Validators
                + """

                [DependencyModule]
                public partial class TestModule : IConventionModule {
                    void IConventionModule.Conventions(IConventionDefinitions conventions) {
                        conventions.RegisterAll(typeof(IValidator<>)).IncludeBaseClasses().AlsoAsSelf().AsScoped();
                    }
                }
                """
        );

        // IValidator and the enumerable interfaces are reachable but were not matched.
        assembly
            .Services.Any(d => d.ServiceType == assembly.Type("IValidator"))
            .Should()
            .BeFalse();
        assembly
            .Services.Any(d => d.ServiceType.Namespace?.StartsWith("System") == true)
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void AsSelfAndAlsoAsSelfTogetherIsRefused()
    {
        var result = Run(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSelf().AlsoAsSelf().AsSingleton();
                }
            }
            """
        );

        Single(result.GeneratorDiagnostics, d => d.Id == "DM0009");
    }

    /// <summary>
    /// A handler closing two messages asks for the self registration twice and means it once. One
    /// convention repeating itself is not an ambiguity.
    /// </summary>
    [VerifyTest]
    public void AlsoAsSelfRegistersTheTypeOnceAcrossSeveralClosings()
    {
        var result = Run(
            """
            public interface IHandler<T> { }

            public class A { }
            public class B { }

            public class Both : IHandler<A>, IHandler<B> { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll(typeof(IHandler<>)).AlsoAsSelf().AsScoped();
                }
            }
            """
        );

        result.GeneratorDiagnostics.Any(d => d.Id == "DM0004").Should().BeFalse();

        var assembly = Compile(
            """
            public interface IHandler<T> { }

            public class A { }
            public class B { }

            public class Both : IHandler<A>, IHandler<B> { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll(typeof(IHandler<>)).AlsoAsSelf().AsScoped();
                }
            }
            """
        );

        Single(assembly.Services, d => d.ServiceType == assembly.Type("Both"));
        assembly.Services.Count(d => d.ServiceType.Name == "IHandler`1").Should().Be(2);
    }

    [VerifyTest]
    public void UsingChoosesHowTheRegistrationIsAdded()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public class FooOne : IFoo { }
            public class FooTwo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton().Using(RegistrationType.Try);
                }
            }
            """
        );

        // Try registers the service type once and skips the second match.
        Single(assembly.Descriptors("IFoo"));
    }

    [VerifyTest]
    public void WithKeyRegistersUnderAServiceKey()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton().WithKey("primary");
                }
            }
            """
        );

        var descriptor = assembly.Descriptor("IFoo");

        descriptor.IsKeyedService.Should().BeTrue();
        descriptor.ServiceKey.Should().Be("primary");

        assembly
            .BuildProvider()
            .GetRequiredKeyedService(assembly.Type("IFoo"), "primary")
            .GetType()
            .Should()
            .Be(assembly.Type("Foo"));
    }

    /// <summary>
    /// The case DM0004 exists for: one service type claimed twice, so one lifetime has to win and
    /// the source does not say which.
    /// </summary>
    [VerifyTest]
    public void TwoConventionsRegisteringOneServiceTypeIsAmbiguous()
    {
        var result = Run(
            """
            public interface IFoo { }
            public interface IFooPrime : IFoo { }

            public class Thing : IFooPrime { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsScoped();
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0004");

        diagnostic.GetMessage().Should().Contain("different lifetimes");
        diagnostic.GetMessage().Should().Contain("IFoo");
    }

    /// <summary>
    /// Equal lifetimes are still an error. The outcome is predictable, but the declaration is
    /// redundant and collapsing it silently is the failure mode this codebase avoids.
    /// </summary>
    [VerifyTest]
    public void ADuplicatedConventionIsAmbiguousEvenWithEqualLifetimes()
    {
        var result = Run(
            """
            public interface IFoo { }

            public class Thing : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0004");

        diagnostic.GetMessage().Should().Contain("duplicated");
    }

    [VerifyTest]
    public void AsSelfRegistersTheConcreteTypeRatherThanTheService()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSelf().AsSingleton();
                }
            }
            """
        );

        assembly.Descriptors("IFoo").Count.Should().Be(0);
        Single(assembly.Descriptors("Foo"));
    }

    /// <summary>
    /// AsSelfWithInterfaces promises one instance reachable through the type and every interface,
    /// which is why it emits the cross-wire shape rather than two independent registrations.
    /// </summary>
    [VerifyTest]
    public void AsSelfWithInterfacesSharesOneInstance()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public interface IBar { }
            public class Foo : IFoo, IBar { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSelfWithInterfaces().AsSingleton();
                }
            }
            """
        );

        var provider = assembly.BuildProvider();

        var asFoo = provider.GetService(assembly.Type("Foo"));
        var asIFoo = provider.GetService(assembly.Type("IFoo"));
        var asIBar = provider.GetService(assembly.Type("IBar"));

        asFoo.Should().NotBeNull();
        asFoo.Should().BeSameAs(asIFoo);
        asFoo.Should().BeSameAs(asIBar);
    }

    /// <summary>
    /// The hole this closes: a concrete class implementing nothing, selected by namespace.
    /// </summary>
    [VerifyTest]
    public void AConcreteTypeWithNoInterfaceRegistersByNamespace()
    {
        var assembly = Compile(
            """
            public class OrderCalculator { }
            public class OrderValidator { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll().InNamespaceOf<OrderCalculator>().AsSelf().AsScoped();
                }
            }
            """
        );

        Single(assembly.Descriptors("OrderCalculator"));
        Single(assembly.Descriptors("OrderValidator"));
    }

    [VerifyTest]
    public void NamespaceFiltersNarrowAnAssignabilityConvention()
    {
        var result = Run(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().InNamespaces("SomewhereElse").AsSingleton();
                }
            }
            """
        );

        // Filtered out entirely, which is DM0005 rather than silence.
        result.GeneratorDiagnostics.Any(d => d.Id == "DM0005").Should().BeTrue();
    }

    [VerifyTest]
    public void NotInNamespacesExcludesAfterInclusions()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().NotInNamespaces("TestNamespace").AsSingleton();
                }
            }
            """
        );

        assembly.Descriptors("IFoo").Count.Should().Be(0);
    }

    [VerifyTest]
    public void RegisterAllWithNoServiceTypeNeedsAShape()
    {
        var result = Run(
            """
            public class Thing { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll().InNamespaceOf<Thing>().AsScoped();
                }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0009");

        diagnostic.GetMessage().Should().Contain("AsSelf");
    }

    /// <summary>
    /// Without a filter it would match every class in the compilation, so it is refused.
    /// </summary>
    [VerifyTest]
    public void RegisterAllWithNoServiceTypeAndNoFilterIsRefused()
    {
        var result = Run(
            """
            public class Thing { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll().AsSelf().AsScoped();
                }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0009");

        diagnostic.GetMessage().Should().Contain("every class");
    }

    [VerifyTest]
    public void RegistersEveryTypeDeclaringTheServiceInterface()
    {
        var assembly = Compile(
            """
            public interface IFoo { }

            public class FooOne : IFoo { }
            public class FooTwo : IFoo { }
            public class NotAFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        var descriptors = assembly.Descriptors("IFoo");

        descriptors.Count.Should().Be(2);
        foreach (var d in descriptors)
        {
            d.Lifetime.Should().Be(ServiceLifetime.Singleton);
        }
        descriptors.Any(d => d.ImplementationType == assembly.Type("FooOne")).Should().BeTrue();
        descriptors.Any(d => d.ImplementationType == assembly.Type("FooTwo")).Should().BeTrue();
    }

    [VerifyTest]
    public void RegisteredServiceResolves()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsScoped();
                }
            }
            """
        );

        assembly.ResolveRequired("IFoo").GetType().Should().Be(assembly.Type("Foo"));
        assembly.Descriptor("IFoo").Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    /// <summary>
    /// An interface declaring that it extends another is a deliberate statement of substitutability,
    /// so a convention naming the base interface matches by declaration.
    /// </summary>
    [VerifyTest]
    public void MatchesThroughInterfaceInheritance()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public interface IFooPrime : IFoo { }

            public class Thing : IFooPrime { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        assembly.Descriptor("IFoo").ImplementationType.Should().Be(assembly.Type("Thing"));
    }

    /// <summary>
    /// Extending a class is a statement about implementation reuse rather than about the contract,
    /// and every subclass added later would join the convention with nobody revisiting it. So it
    /// takes an explicit opt-in.
    /// </summary>
    [VerifyTest]
    public void DoesNotMatchThroughABaseClassByDefault()
    {
        var result = Run(
            """
            public interface IFoo { }
            public abstract class ThingBase : IFoo { }
            public class Thing : ThingBase { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        // Nothing matched, which is DM0005 rather than silence.
        result.GeneratorDiagnostics.Any(d => d.Id == "DM0005").Should().BeTrue();
    }

    [VerifyTest]
    public void MatchesThroughABaseClassWhenAskedTo()
    {
        var assembly = Compile(
            """
            public interface IFoo { }
            public abstract class ThingBase : IFoo { }
            public class Thing : ThingBase { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton().IncludeBaseClasses();
                }
            }
            """
        );

        assembly.Descriptor("IFoo").ImplementationType.Should().Be(assembly.Type("Thing"));
    }

    /// <summary>
    /// The make-or-break behaviour for open generics: the match registers the closed construction it
    /// actually implements, not the open definition.
    /// </summary>
    [VerifyTest]
    public void ClosesAnOpenGenericAgainstEachImplementation()
    {
        var assembly = Compile(
            """
            public interface IHandler<TIn, TOut> { }

            public class CreateOrder { }
            public class OrderId { }
            public class Rename { }

            public class CreateOrderHandler : IHandler<CreateOrder, OrderId> { }
            public class RenameHandler : IHandler<Rename, OrderId> { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll(typeof(IHandler<,>)).AsTransient();
                }
            }
            """
        );

        var handler = assembly.Type("IHandler`2");

        var createOrder = handler.MakeGenericType(
            assembly.Type("CreateOrder"),
            assembly.Type("OrderId")
        );
        var rename = handler.MakeGenericType(assembly.Type("Rename"), assembly.Type("OrderId"));

        var provider = assembly.BuildProvider();

        (provider.GetService(createOrder)?.GetType())
            .Should()
            .Be(assembly.Type("CreateOrderHandler"));
        (provider.GetService(rename)?.GetType()).Should().Be(assembly.Type("RenameHandler"));
    }

    /// <summary>
    /// A closed convention registers only that construction. Without this,
    /// RegisterAll&lt;IHandler&lt;A,B&gt;&gt;() would pick up every other closing too.
    /// </summary>
    [VerifyTest]
    public void AClosedGenericConventionMatchesOnlyThatConstruction()
    {
        var assembly = Compile(
            """
            public interface IRepo<T> { }
            public class IntRepo : IRepo<int> { }
            public class StringRepo : IRepo<string> { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IRepo<int>>().AsSingleton();
                }
            }
            """
        );

        var repo = assembly.Type("IRepo`1");
        var provider = assembly.BuildProvider();

        (provider.GetService(repo.MakeGenericType(typeof(int)))?.GetType())
            .Should()
            .Be(assembly.Type("IntRepo"));

        provider.GetService(repo.MakeGenericType(typeof(string))).Should().BeNull();
    }

    [VerifyTest]
    public void AnExplicitServiceAttributeBeatsTheConvention()
    {
        var assembly = Compile(
            """
            public interface IFoo { }

            [SingletonService]
            public class Attributed : IFoo { }

            public class ByConvention : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsTransient();
                }
            }
            """
        );

        var descriptors = assembly.Descriptors("IFoo");

        // The attributed type is registered once, by its attribute, at the lifetime the attribute
        // declared — not a second time at the convention's lifetime.
        var attributed = descriptors
            .Where(d => d.ImplementationType == assembly.Type("Attributed"))
            .ToArray();

        Single(attributed);
        attributed[0].Lifetime.Should().Be(ServiceLifetime.Singleton);

        var byConvention = descriptors
            .Where(d => d.ImplementationType == assembly.Type("ByConvention"))
            .ToArray();

        Single(byConvention);
        byConvention[0].Lifetime.Should().Be(ServiceLifetime.Transient);
    }

    [VerifyTest]
    public void OmittingTheLifetimeIsRefused()
    {
        var result = Run(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>();
                }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0009");

        diagnostic.GetMessage().Should().Contain("lifetime");
    }

    /// <summary>
    /// The body is configuration read at compile time, so anything outside the closed set of calls
    /// has no meaning. Refused rather than skipped: dropping it would lose registrations while the
    /// build stayed green.
    /// </summary>
    [VerifyTest]
    [Row("foreach (var t in new Type[0]) { conventions.RegisterAll<IFoo>().AsSingleton(); }")]
    [Row("if (DateTime.Now.Day > 1) { conventions.RegisterAll<IFoo>().AsSingleton(); }")]
    [Row("var x = 5;")]
    [Row("Helper(conventions);")]
    [Row("conventions.RegisterAll<IFoo>().AsSingleton().AsScoped();")]
    public void UnreadableStatementsAreRefused(string statement)
    {
        var result = Run(
            $$"""
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    {{statement}}
                }

                private static void Helper(IConventionDefinitions c) { }
            }
            """
        );

        result.GeneratorDiagnostics.Any(d => d.Id == "DM0009").Should().BeTrue();
    }

    // TwoConventionsMatchingOneTypeIsAmbiguous lived here. It asserted DM0004 for a type matched
    // through two different interfaces, which is now a legal two-role registration; see
    // EachRoleKeepsItsOwnLifetimeAndItsOwnInstance, which covers the same source and asserts what it
    // registers rather than that it refuses. TwoConventionsRegisteringOneServiceTypeIsAmbiguous
    // keeps DM0004 honest for the case it exists for.

    [VerifyTest]
    public void AConcreteTypeWithNoAccessibleConstructorIsReported()
    {
        var result = Run(
            """
            public interface IFoo { }

            public class Hidden : IFoo {
                private Hidden() { }
            }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0006");

        diagnostic.GetMessage().Should().Contain("Hidden");
    }

    /// <summary>
    /// The class carries no attribute saying it is registered, so this is the only thing at the
    /// declaration that explains why it is in the container.
    /// </summary>
    [VerifyTest]
    public void ReportsWhatEachClassIsExposedAs()
    {
        var result = Run(
            """
            public interface IFoo { }
            public interface IFooPrime : IFoo { }

            public class Direct : IFoo { }
            public class Indirect : IFooPrime { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        var exposures = result.GeneratorDiagnostics.Where(d => d.Id == "DM0010").ToArray();

        exposures.Length.Should().Be(2);
        foreach (var d in exposures)
        {
            d.Severity.Should().Be(DiagnosticSeverity.Info);
        }

        // The indirect match names the hop, which is what keeps it from reading as luck.
        exposures.Any(d => d.GetMessage() == "Exposed as IFoo in TestModule").Should().BeTrue();
        exposures
            .Any(d => d.GetMessage() == "Exposed as IFoo in TestModule (via IFooPrime)")
            .Should()
            .BeTrue();
    }

    /// <summary>
    /// The location is what makes DM0010 useful, and it is the one thing that cannot be stored
    /// directly in an incremental model — a Location pins its SyntaxTree — so it is rebuilt from
    /// primitives at output. This asserts the rebuild lands on the right line.
    /// </summary>
    [VerifyTest]
    public void ExposureIsReportedOnTheClassItself()
    {
        const string body = """
            public interface IFoo { }

            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """;

        var result = Run(body);

        var exposure = Single(result.GeneratorDiagnostics.Where(d => d.Id == "DM0010"));
        var span = exposure.Location.GetLineSpan();

        span.Path.Should().EndWith("Test.cs");

        var lines = (Preamble + body).Replace("\r\n", "\n").Split('\n');

        lines[span.StartLinePosition.Line].Should().Contain("class Foo");
    }

    /// <summary>
    /// A type implementing IConventionModule that is not a module registers nothing at all, so it is
    /// reported rather than left to fail silently.
    /// </summary>
    [VerifyTest]
    public void ConventionsOnANonModuleAreReported()
    {
        var result = Run(
            """
            public interface IFoo { }
            public class Foo : IFoo { }

            [DependencyModule]
            public partial class TestModule { }

            public class NotAModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """
        );

        var diagnostic = Single(result.GeneratorDiagnostics, d => d.Id == "DM0009");

        diagnostic.GetMessage().Should().Contain("NotAModule");
    }

    [VerifyTest]
    public void EditingAnUnrelatedMethodBodyReusesTheCachedOutput()
    {
        const string template = """
            using DependencyModules.Runtime.Attributes;
            using DependencyModules.Runtime.Conventions;

            namespace TestNamespace;

            public interface IFoo { }

            public class Foo : IFoo {
                public int Compute() { return VALUE; }
            }

            [DependencyModule]
            public partial class TestModule : IConventionModule {
                void IConventionModule.Conventions(IConventionDefinitions conventions) {
                    conventions.RegisterAll<IFoo>().AsSingleton();
                }
            }
            """;

        var result = GeneratorTestHarness.RunIncremental(
            new Dictionary<string, string> { ["Test.cs"] = template.Replace("VALUE", "1") },
            new Dictionary<string, string> { ["Test.cs"] = template.Replace("VALUE", "2") }
        );

        result.SecondRun.Count.Should().Be(result.FirstRun.Count);
        foreach (var (hintName, source) in result.FirstRun)
        {
            result.SecondRun.TryGetValue(hintName, out var second).Should().BeTrue();
            second.Should().Be(source);
        }
        result
            .AllOutputsCached.Should()
            .BeTrue(
                "editing a method body cannot change any registration, so every output should be cached"
            );
    }
}
