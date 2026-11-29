using DependencyModules.Runtime.Attributes;
using DependencyModules.Testing.Attributes;
using DependencyModules.Testing.Attributes.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.TestFramework;

/// <summary>
/// A test that builds containers of its own, and what crosses between them.
/// </summary>
/// <remarks>
/// Everything is rebuilt and pinned services are not. Both halves are asserted against real
/// containers rather than against the collector's answer. The cases with a mock of
/// DependencyModules.NSubstitute stay in tests/DependencyModules.xUnit.Tests, because
/// VerificationGlue gives a [Mock] parameter its own mock.
/// </remarks>
[DependencyModule(OnlyRealm = true)]
public partial class ContainerSourceModule { }

/// <summary>A module with no services, for the tests whose services come from [TestExport].</summary>
[DependencyModule(OnlyRealm = true)]
public partial class ContainerSourceExportModule { }

public interface ICounter
{
    int Value { get; }

    void Bump();
}

[SingletonService(Realm = typeof(ContainerSourceModule))]
public class Counter : ICounter
{
    public int Value { get; private set; }

    public void Bump() => Value++;
}

[ContainerSourceModule]
public partial class TestContainerSourceTests
{
    /// <summary>
    /// A parameter the test holds crosses every container, with nothing said about it.
    /// </summary>
    /// <remarks>
    /// Pinning it is the default because a parameter exists to be looked at, and looking at one
    /// container's instance while the work ran in another says nothing.
    /// </remarks>
    [VerifyTest]
    public async Task ABareParameterIsTheSameObjectInEveryContainer(
        ITestContainerSource source,
        ICounter counter
    )
    {
        var first = await source.CreateAsync();
        var second = await source.CreateAsync();

        first.GetRequiredService<ICounter>().Bump();
        second.GetRequiredService<ICounter>().Bump();

        Verify(ReferenceEquals(counter, first.GetRequiredService<ICounter>()));
        Verify(counter.Value == 2);
    }

    /// <summary>
    /// A singleton is a singleton inside one container and nothing more.
    /// </summary>
    /// <remarks>
    /// Asserted on a service the test does <em>not</em> take as a parameter, because taking one
    /// pins it.
    /// </remarks>
    [VerifyTest]
    public async Task EachContainerGetsItsOwnApplicationSingleton(ITestContainerSource source)
    {
        var first = await source.CreateAsync();
        var second = await source.CreateAsync();

        first.GetRequiredService<ICounter>().Bump();
        first.GetRequiredService<ICounter>().Bump();
        second.GetRequiredService<ICounter>().Bump();

        Verify(first.GetRequiredService<ICounter>().Value == 2);
        Verify(second.GetRequiredService<ICounter>().Value == 1);
        Verify(
            !ReferenceEquals(
                first.GetRequiredService<ICounter>(),
                second.GetRequiredService<ICounter>()
            )
        );
    }

    /// <summary>
    /// Asking twice gives two containers. Nothing caches, because a caller asking again is a caller
    /// that wants a cold one.
    /// </summary>
    [VerifyTest]
    public async Task EveryCallBuildsAContainer(ITestContainerSource source)
    {
        var first = await source.CreateAsync();
        var second = await source.CreateAsync();

        Verify(!ReferenceEquals(first, second));
    }

    /// <summary>
    /// A parameter pins its type, and the keyed registrations of that type cross to every container
    /// as they were written.
    /// </summary>
    [VerifyTest]
    [KeyedGreeters]
    public async Task TheKeyedRegistrationsOfAPinnedTypeAreKept(
        ITestContainerSource source,
        IGreeter greeter
    )
    {
        var built = await source.CreateAsync();

        Verify(ReferenceEquals(greeter, built.GetRequiredService<IGreeter>()));
        Verify(built.GetRequiredKeyedService<IGreeter>("loud").Greet() == "HELLO");
    }

    /// <summary>
    /// [Shared] on a value parameter is redundant rather than wrong, and says the same thing the
    /// default already says.
    /// </summary>
    [VerifyTest]
    public async Task SharedOnAValueParameterIsRedundant(
        ITestContainerSource source,
        [Shared] ICounter counter
    )
    {
        var first = await source.CreateAsync();
        var second = await source.CreateAsync();

        first.GetRequiredService<ICounter>().Bump();
        second.GetRequiredService<ICounter>().Bump();

        Verify(ReferenceEquals(counter, first.GetRequiredService<ICounter>()));
        Verify(ReferenceEquals(counter, second.GetRequiredService<ICounter>()));
        Verify(counter.Value == 2);
    }
}

/// <summary>
/// An export is per container until the use site says otherwise.
/// </summary>
[ContainerSourceExportModule]
[TestExport(
    typeof(ICounter),
    Implementation = typeof(Counter),
    Lifetime = ServiceLifetime.Singleton
)]
public partial class IsolatedTestExportTests
{
    [VerifyTest]
    public async Task AnExportIsRebuiltWithEachContainer(ITestContainerSource source)
    {
        var first = await source.CreateAsync();
        var second = await source.CreateAsync();

        first.GetRequiredService<ICounter>().Bump();

        Verify(
            !ReferenceEquals(
                first.GetRequiredService<ICounter>(),
                second.GetRequiredService<ICounter>()
            )
        );
        Verify(first.GetRequiredService<ICounter>().Value == 1);
        Verify(second.GetRequiredService<ICounter>().Value == 0);
    }
}

[ContainerSourceExportModule]
[TestExport(
    typeof(ICounter),
    Implementation = typeof(Counter),
    Lifetime = ServiceLifetime.Singleton,
    Shared = true
)]
public partial class SharedTestExportTests
{
    [VerifyTest]
    public async Task AnExportAskingToBeSharedCrossesEveryContainer(ITestContainerSource source)
    {
        var first = await source.CreateAsync();
        var second = await source.CreateAsync();

        first.GetRequiredService<ICounter>().Bump();
        second.GetRequiredService<ICounter>().Bump();

        Verify(
            ReferenceEquals(
                first.GetRequiredService<ICounter>(),
                second.GetRequiredService<ICounter>()
            )
        );
        Verify(first.GetRequiredService<ICounter>().Value == 2);
    }

    /// <summary>
    /// Shared wins over Lifetime, because keeping one object is an instance registration whatever the
    /// registration said.
    /// </summary>
    [VerifyTest]
    [TestExport(
        typeof(IAudit),
        Implementation = typeof(RecordingAudit),
        Lifetime = ServiceLifetime.Transient,
        Shared = true
    )]
    public async Task SharedOverridesATransientLifetime(ITestContainerSource source)
    {
        var built = await source.CreateAsync();

        Verify(
            ReferenceEquals(built.GetRequiredService<IAudit>(), built.GetRequiredService<IAudit>())
        );
    }
}

/// <summary>
/// A shared export that the test's own container cannot produce.
/// </summary>
/// <remarks>
/// The container validates scopes, so a scoped export cannot come from its root. Every container
/// built after it would then get its own instance of an export that asked to be one object.
/// </remarks>
[ContainerSourceExportModule]
public partial class UnsharableTestExportTests
{
    [VerifyTest]
    [ValidateScopes]
    [TestExport(
        typeof(IClock),
        Implementation = typeof(FakeClock),
        Lifetime = ServiceLifetime.Scoped,
        Shared = true
    )]
    public async Task ASharedExportTheTestsContainerCannotProduceIsReported(
        ITestContainerSource source
    )
    {
        InvalidOperationException? refused = null;

        try
        {
            await source.CreateAsync();
        }
        catch (InvalidOperationException exception)
        {
            refused = exception;
        }

        Verify(refused != null);
        Verify(refused!.Message.Contains(typeof(IClock).FullName!));
    }
}

public interface IAudit
{
    void Record(string what);
}

public class RecordingAudit : IAudit
{
    public List<string> Records { get; } = [];

    public void Record(string what) => Records.Add(what);
}

public interface IGreeter
{
    string Greet();
}

public class Greeter : IGreeter
{
    public string Greet() => "hello";
}

public class LoudGreeter : IGreeter
{
    public string Greet() => "HELLO";
}

public class KeyedGreetersAttribute : Attribute, ITestServiceSetupAttribute
{
    public void SetupServiceCollection(
        ITestMethodContext testMethod,
        IServiceCollection serviceCollection
    )
    {
        serviceCollection.AddSingleton<IGreeter, Greeter>();
        serviceCollection.AddKeyedSingleton<IGreeter, LoudGreeter>("loud");
    }
}

public interface IClock;

public class FakeClock : IClock;

public class ValidateScopesAttribute : Attribute, IServiceProviderBuilderAttribute
{
    public IServiceProvider BuildServiceProvider(
        ITestMethodContext testMethod,
        IServiceCollection serviceCollection
    ) =>
        serviceCollection.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true }
        );
}
