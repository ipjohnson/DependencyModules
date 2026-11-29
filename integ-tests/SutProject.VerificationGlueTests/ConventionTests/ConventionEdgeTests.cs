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

        Verify(provider.GetRequiredService<IModuleDecorated>().Describe() == "wrapped(core)");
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

        Verify(names.SequenceEqual(["first", "second"]));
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

        Verify(names.SequenceEqual(["nested", "root"]));
    }

    /// <summary>And InExactNamespaces is how you say you meant only that one.</summary>
    [VerifyTest]
    public void InExactNamespacesExcludesNestedNamespaces()
    {
        var names = Provider(new ConventionExactNamespaceModule())
            .GetServices<INamespaceScanned>()
            .Select(scanned => scanned.Name)
            .ToArray();

        Verify(names.SequenceEqual(["root"]));
    }

    [VerifyTest]
    public void NotInNamespaceOfExcludesThatNamespace()
    {
        var names = Provider(new ConventionExcludedNamespaceModule())
            .GetServices<INamespaceScanned>()
            .Select(scanned => scanned.Name)
            .ToArray();

        Verify(names.SequenceEqual(["root"]));
    }

    /// <summary>
    /// A generic implementation closing nothing registers as the open generic, and the container
    /// closes it per request.
    /// </summary>
    [VerifyTest]
    public void AnOpenGenericRegistrationResolvesAtEveryClosing()
    {
        var provider = Provider(new ConventionOpenGenericModule());

        Verify(provider.GetRequiredService<IOpenCache<string>>().Describe() == "cache:String");
        Verify(provider.GetRequiredService<IOpenCache<int>>().Describe() == "cache:Int32");
    }

    [VerifyTest]
    public void ADeclaredScopedLifetimeActuallyScopes()
    {
        var provider = Provider(new ConventionLifetimeModule());

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var one = first.ServiceProvider.GetRequiredService<IScopedByConvention>();

        Verify(
            ReferenceEquals(one, first.ServiceProvider.GetRequiredService<IScopedByConvention>())
        );
        Verify(
            !ReferenceEquals(one, second.ServiceProvider.GetRequiredService<IScopedByConvention>())
        );
    }

    /// <summary>
    /// The container owns what it constructed, however the registration was declared.
    /// </summary>
    [VerifyTest]
    public void AConventionRegisteredSingletonIsDisposedWithTheProvider()
    {
        var provider = Provider(new ConventionLifetimeModule());
        var disposable = provider.GetRequiredService<IDisposableByConvention>();

        Verify(!disposable.Disposed);

        provider.Dispose();

        Verify(disposable.Disposed);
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

        Verify(provider.GetRequiredService<IInternallyImplemented>().Name == "internal");
    }

    /// <summary>
    /// Decoration passes the wrapped instance positionally and resolves everything else from the
    /// container, so a decorator's own dependencies can be convention-registered too.
    /// </summary>
    [VerifyTest]
    public void ADecoratorResolvesItsOwnConventionRegisteredDependencies()
    {
        var provider = Provider(new ConventionDecoratorDependencyModule());

        Verify(provider.GetRequiredService<IDependentlyDecorated>().Describe() == "dep(core)");
    }

    /// <summary>
    /// Filters and shapes apply to a metadata scan the same way they apply to local types.
    /// </summary>
    [VerifyTest]
    public void AFilteredMetadataScanRegistersTheConcreteType()
    {
        var provider = Provider(new ConventionFilteredScanModule());

        Verify(provider.GetRequiredService<FirstPackagePolicy>().Name == "first");

        // Narrowed by name, and reshaped, so neither the interface nor the other policy is there.
        Verify(provider.GetService<IPackagePolicy>() is null);
        Verify(provider.GetService<SecondPackagePolicy>() is null);
    }
}
