using DependencyModules.Runtime;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.StandardTests;

/// <summary>
/// Verifies the lifetimes the generator registers, against a real container built from real
/// generated code.
///
/// Resolving twice from one provider is not enough to tell a singleton from a scoped service:
/// inside a single scope both return the same instance, so a check like
/// <c>ReferenceEquals(a, b)</c> passes either way. Distinguishing them requires crossing a scope
/// boundary, which is what these tests do.
/// </summary>
public partial class LifetimeSemanticsTests
{
    [VerifyTest]
    [SutModule]
    public void Singleton_IsTheSameInstanceAcrossScopes(IServiceProvider provider)
    {
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var fromFirst = first.ServiceProvider.GetService<ISingletonService>();
        var fromSecond = second.ServiceProvider.GetService<ISingletonService>();

        fromFirst.Should().NotBeNull();
        fromFirst.Should().BeSameAs(fromSecond);
    }

    [VerifyTest]
    [SutModule]
    public void Singleton_IsTheSameInstanceAsTheRootProviders(IServiceProvider provider)
    {
        var fromRoot = provider.GetService<ISingletonService>();

        using var scope = provider.CreateScope();

        fromRoot.Should().BeSameAs(scope.ServiceProvider.GetService<ISingletonService>());
    }

    [VerifyTest]
    [SutModule]
    public void Scoped_IsSharedWithinAScope(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();

        var first = scope.ServiceProvider.GetService<IScopedService>();
        var second = scope.ServiceProvider.GetService<IScopedService>();

        first.Should().NotBeNull();
        first.Should().BeSameAs(second);
    }

    /// <summary>
    /// The assertion that separates scoped from singleton. If the generator registered scoped
    /// services as singletons, this is the test that fails.
    /// </summary>
    [VerifyTest]
    [SutModule]
    public void Scoped_DiffersBetweenScopes(IServiceProvider provider)
    {
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var fromFirst = first.ServiceProvider.GetService<IScopedService>();
        var fromSecond = second.ServiceProvider.GetService<IScopedService>();

        fromFirst.Should().NotBeNull();
        fromSecond.Should().NotBeNull();
        fromFirst.Should().NotBeSameAs(fromSecond);
    }

    /// <summary>
    /// The assertion that separates transient from both of the others.
    /// </summary>
    [VerifyTest]
    [SutModule]
    public void Transient_IsANewInstanceEveryResolution(IServiceProvider provider)
    {
        var first = provider.GetService<IDependencyOne>();
        var second = provider.GetService<IDependencyOne>();

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        first.Should().NotBeSameAs(second);
    }

    [VerifyTest]
    [SutModule]
    public void Transient_IsANewInstanceWithinASingleScope(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();

        var first = scope.ServiceProvider.GetService<IDependencyOne>();
        var second = scope.ServiceProvider.GetService<IDependencyOne>();

        first.Should().NotBeSameAs(second);
    }

    [VerifyTest]
    [SutModule]
    public void RegisteredLifetimes_MatchTheirAttributes(IServiceProvider provider)
    {
        // Resolving proves the wiring; the descriptors prove the lifetime the generator chose.
        var collection = new ServiceCollection();
        collection.AddModule<SutModule>();

        var singletons = collection.Where(d => d.ServiceType == typeof(ISingletonService)).ToList();
        var scoped = collection.Where(d => d.ServiceType == typeof(IScopedService)).ToList();
        var transients = collection.Where(d => d.ServiceType == typeof(IDependencyOne)).ToList();

        singletons.Should().HaveCount(1);
        singletons[0].Lifetime.Should().Be(ServiceLifetime.Singleton);

        scoped.Should().HaveCount(1);
        scoped[0].Lifetime.Should().Be(ServiceLifetime.Scoped);

        transients.Should().HaveCount(1);
        transients[0].Lifetime.Should().Be(ServiceLifetime.Transient);
    }
}
