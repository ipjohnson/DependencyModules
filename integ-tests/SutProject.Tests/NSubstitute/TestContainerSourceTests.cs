using DependencyModules.NSubstitute;
using DependencyModules.Runtime.Attributes;
using DependencyModules.Testing.Attributes;
using DependencyModules.Testing.Attributes.Interfaces;
using DependencyModules.xUnit.Attributes;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace SutProject.Tests.NSubstitute;

[DependencyModule(OnlyRealm = true)]
public partial class ContainerSourceModule { }

public interface IAudit
{
    void Record(string what);
}

/// <summary>
/// A mock of DependencyModules.NSubstitute in the containers that a test builds of its own.
/// </summary>
/// <remarks>
/// The other <see cref="ITestContainerSource"/> tests are in
/// integ-tests/SutProject.VerificationGlueTests. These stay on xUnit because VerificationGlue gives
/// a [Mock] parameter its own mock, so [NSubstituteSupport] makes no mock there.
/// </remarks>
[NSubstituteSupport]
public class TestContainerSourceTests
{
    /// <summary>
    /// The reason [Mock] declares itself shared: the substitute the test holds is the one every
    /// container was built against, so what a container did is visible here.
    /// </summary>
    [ModuleTest(typeof(ContainerSourceModule))]
    public async Task AMockIsTheSameObjectInEveryContainer(
        ITestContainerSource source,
        [Mock] IAudit audit
    )
    {
        var first = await source.CreateAsync();
        var second = await source.CreateAsync();

        Assert.Same(audit, first.GetRequiredService<IAudit>());
        Assert.Same(audit, second.GetRequiredService<IAudit>());

        first.GetRequiredService<IAudit>().Record("one");
        second.GetRequiredService<IAudit>().Record("two");

        Received.InOrder(() =>
        {
            audit.Record("one");
            audit.Record("two");
        });
    }

    /// <summary>
    /// The container the test itself resolves from is one of the set, not something beside it.
    /// </summary>
    [ModuleTest(typeof(ContainerSourceModule))]
    public async Task TheTestsOwnContainerHoldsTheSameMock(
        ITestContainerSource source,
        IServiceProvider own,
        [Mock] IAudit audit
    )
    {
        var built = await source.CreateAsync();

        Assert.Same(audit, own.GetRequiredService<IAudit>());
        Assert.Same(audit, built.GetRequiredService<IAudit>());
        Assert.NotSame(own, built);
    }
}
