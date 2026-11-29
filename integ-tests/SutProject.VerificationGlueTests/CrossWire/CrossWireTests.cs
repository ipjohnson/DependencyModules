using DependencyModules.Runtime.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.CrossWire;

[DependencyModule(OnlyRealm = true)]
public partial class CrossWireModule { }

[DependencyModule(OnlyRealm = true)]
public partial class CrossWireScopedModule { }

public interface IInterface1 { }

public interface IInterface2 { }

[CrossWireService(Realm = typeof(CrossWireModule))]
public class CrossWireService : IInterface1, IInterface2 { }

[CrossWireService(Lifetime = ServiceLifetime.Scoped, Realm = typeof(CrossWireScopedModule))]
public class ScopedCrossWireService : IInterface1, IInterface2 { }

/// <summary>
/// The contract of [CrossWireService] is that one instance is reachable through the implementation
/// type and through every interface it implements. Asserting that a resolved service equals itself
/// would pass no matter what the generator emitted, so each test here compares the instances
/// obtained through different service types.
/// </summary>
public partial class CrossWireTests
{
    [VerifyTest]
    [CrossWireModule]
    public void CrossWire_SharesOneInstanceAcrossItsInterfaces(
        IInterface1 interface1,
        IInterface2 interface2
    )
    {
        Verify(interface1 is not null);
        Verify(interface2 is not null);
        Verify(ReferenceEquals(interface1, interface2));
    }

    [VerifyTest]
    [CrossWireModule]
    public void CrossWire_ResolvesTheImplementationType(
        IInterface1 interface1,
        CrossWireService implementation
    )
    {
        Verify(implementation is not null);
        Verify(ReferenceEquals(interface1, implementation));
    }

    [VerifyTest]
    [CrossWireModule]
    public void CrossWire_DefaultsToASingleInstanceAcrossScopes(IServiceProvider provider)
    {
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Verify(
            ReferenceEquals(
                first.ServiceProvider.GetService<IInterface1>(),
                second.ServiceProvider.GetService<IInterface1>()
            )
        );
    }

    [VerifyTest]
    [CrossWireScopedModule]
    public void ScopedCrossWire_SharesOneInstanceWithinAScope(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();

        var asInterface1 = scope.ServiceProvider.GetService<IInterface1>();
        var asInterface2 = scope.ServiceProvider.GetService<IInterface2>();

        Verify(asInterface1 is not null);
        Verify(ReferenceEquals(asInterface1, asInterface2));
    }

    /// <summary>
    /// The assertion that makes the scoped variant meaningfully different from the singleton one.
    /// </summary>
    [VerifyTest]
    [CrossWireScopedModule]
    public void ScopedCrossWire_DiffersBetweenScopes(IServiceProvider provider)
    {
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Verify(
            !ReferenceEquals(
                first.ServiceProvider.GetService<IInterface1>(),
                second.ServiceProvider.GetService<IInterface1>()
            )
        );
    }
}
