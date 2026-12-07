using DependencyModules.Runtime;
using DependencyModules.Runtime.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using SecondarySutProject;

namespace SutProject.VerificationGlueTests.ConventionTests;

/// <summary>
/// The corners of convention registration.
/// </summary>
public partial class ConventionEdgeTests
{
    private static ServiceProvider Provider(params IDependencyModule[] modules)
    {
        var collection = new ServiceCollection();

        collection.AddModules(modules);

        return collection.BuildServiceProvider();
    }

    /// <summary>
    /// Decoration declared on the module rather than on the class — the form to use when the
    /// decorator or the service comes from an assembly you do not control.
    /// </summary>
    [VerifyTest]
    public void ModuleLevelDecorateWrapsAConventionRegistration()
    {
        var provider = Provider(new ConventionModuleDecorateModule());

        provider.GetRequiredService<IModuleDecorated>().Describe().Should().Be("wrapped(core)");
    }

    /// <summary>
    /// Two modules scanning one interface, composed into one application. Convention registrations
    /// name their declaring module as their realm, so both arrive rather than one displacing the
    /// other.
    /// </summary>
    [VerifyTest]
    public void TwoModulesScanningOneInterfaceBothContribute()
    {
        var names = Provider(new ConventionSharedFirstModule(), new ConventionSharedSecondModule())
            .GetServices<IShared>()
            .Select(shared => shared.Name)
            .OrderBy(name => name)
            .ToArray();

        names.Should().Equal(["first", "second"]);
    }

    /// <summary>
    /// A namespace filter reaches the namespaces beneath it, or "MyApp.Order" would not cover
    /// "MyApp.Order.Handlers".
    /// </summary>
    [VerifyTest]
    public void InNamespaceOfReachesNestedNamespaces()
    {
        var names = Provider(new ConventionPrefixNamespaceModule())
            .GetServices<INamespaceScanned>()
            .Select(scanned => scanned.Name)
            .OrderBy(name => name)
            .ToArray();

        names.Should().Equal(["nested", "root"]);
    }

    /// <summary>And InExactNamespaces is how you say you meant only that one.</summary>
    [VerifyTest]
    public void InExactNamespacesExcludesNestedNamespaces()
    {
        var names = Provider(new ConventionExactNamespaceModule())
            .GetServices<INamespaceScanned>()
            .Select(scanned => scanned.Name)
            .ToArray();

        names.Should().Equal(["root"]);
    }

    [VerifyTest]
    public void NotInNamespaceOfExcludesThatNamespace()
    {
        var names = Provider(new ConventionExcludedNamespaceModule())
            .GetServices<INamespaceScanned>()
            .Select(scanned => scanned.Name)
            .ToArray();

        names.Should().Equal(["root"]);
    }

    /// <summary>
    /// A generic implementation closing nothing registers as the open generic, and the container
    /// closes it per request.
    /// </summary>
    [VerifyTest]
    public void AnOpenGenericRegistrationResolvesAtEveryClosing()
    {
        var provider = Provider(new ConventionOpenGenericModule());

        provider.GetRequiredService<IOpenCache<string>>().Describe().Should().Be("cache:String");
        provider.GetRequiredService<IOpenCache<int>>().Describe().Should().Be("cache:Int32");
    }

    [VerifyTest]
    public void ADeclaredScopedLifetimeActuallyScopes()
    {
        var provider = Provider(new ConventionLifetimeModule());

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var one = first.ServiceProvider.GetRequiredService<IScopedByConvention>();

        one.Should().BeSameAs(first.ServiceProvider.GetRequiredService<IScopedByConvention>());
        one.Should().NotBeSameAs(second.ServiceProvider.GetRequiredService<IScopedByConvention>());
    }

    /// <summary>
    /// The container owns what it constructed, however the registration was declared.
    /// </summary>
    [VerifyTest]
    public void AConventionRegisteredSingletonIsDisposedWithTheProvider()
    {
        var provider = Provider(new ConventionLifetimeModule());
        var disposable = provider.GetRequiredService<IDisposableByConvention>();

        disposable.Disposed.Should().BeFalse();

        provider.Dispose();

        disposable.Disposed.Should().BeTrue();
    }

    /// <summary>
    /// An internal implementation is a candidate in the compilation being built. The same type in a
    /// referenced assembly is not, because only public types cross the boundary — a difference
    /// nothing can report, since it cannot see what it cannot see.
    /// </summary>
    [VerifyTest]
    public void AnInternalImplementationIsACandidateInThisCompilation()
    {
        var provider = Provider(new ConventionLifetimeModule());

        provider.GetRequiredService<IInternallyImplemented>().Name.Should().Be("internal");
    }

    /// <summary>
    /// Decoration passes the wrapped instance positionally and resolves everything else from the
    /// container, so a decorator's own dependencies can be convention-registered too.
    /// </summary>
    [VerifyTest]
    public void ADecoratorResolvesItsOwnConventionRegisteredDependencies()
    {
        var provider = Provider(new ConventionDecoratorDependencyModule());

        provider.GetRequiredService<IDependentlyDecorated>().Describe().Should().Be("dep(core)");
    }

    /// <summary>
    /// Filters and shapes apply to a metadata scan the same way they apply to local types.
    /// </summary>
    [VerifyTest]
    public void AFilteredMetadataScanRegistersTheConcreteType()
    {
        var provider = Provider(new ConventionFilteredScanModule());

        provider.GetRequiredService<FirstPackagePolicy>().Name.Should().Be("first");

        // Narrowed by name, and reshaped, so neither the interface nor the other policy is there.
        provider.GetService<IPackagePolicy>().Should().BeNull();
        provider.GetService<SecondPackagePolicy>().Should().BeNull();
    }
}
