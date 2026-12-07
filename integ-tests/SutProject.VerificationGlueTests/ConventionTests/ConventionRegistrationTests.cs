using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.ConventionTests;

/// <summary>
/// Convention registration compiled by the real analyzer through MSBuild, then resolved from a real
/// provider.
/// </summary>
/// <remarks>
/// The generator unit tests drive Roslyn in memory, which cannot show that the analyzer loads from
/// an ordinary ProjectReference, that its post-initialization contract types are visible to the code
/// that implements them, or that two analyzer packages contribute to the same partial module without
/// colliding. That is what this file is for.
/// </remarks>
[ConventionSutModule]
public partial class ConventionRegistrationTests
{
    [VerifyTest]
    public void RegistersTypeDeclaringTheInterfaceDirectly(IEnumerable<IConventionService> services)
    {
        services.Select(service => service.Name).Should().Contain("direct");
    }

    [VerifyTest]
    public void RegistersTypeReachingTheInterfaceThroughInterfaceInheritance(
        IEnumerable<IConventionService> services
    )
    {
        services.Select(service => service.Name).Should().Contain("inherited");
    }

    [VerifyTest]
    public void RegistersExactlyTheTwoMatchingTypes(IEnumerable<IConventionService> services)
    {
        services
            .Select(service => service.Name)
            .OrderBy(name => name)
            .ToList()
            .Should()
            .Equal(["direct", "inherited"]);
    }

    [VerifyTest]
    public void RegistersTheDeclaredLifetime(IConventionService first, IConventionService second)
    {
        // Declared AsSingleton, so one instance serves both parameters.
        first.Should().BeSameAs(second);
    }

    // -----------------------------------------------------------------------
    // Open generics.
    // -----------------------------------------------------------------------

    /// <summary>
    /// The make-or-break behaviour: an open generic convention registers each match against the
    /// closed construction it actually implements, not against the open definition.
    /// </summary>
    [VerifyTest]
    public void ClosesAnOpenGenericAgainstEachImplementation(
        IConventionHandler<CreateOrder, OrderId> create,
        IConventionHandler<RenameOrder, OrderId> rename
    )
    {
        create.Should().BeOfType<CreateOrderHandler>();
        rename.Should().BeOfType<RenameOrderHandler>();

        create.Handle(new CreateOrder()).Value.Should().Be(1);
        rename.Handle(new RenameOrder()).Value.Should().Be(2);
    }

    /// <summary>
    /// A generic implementation passing its own parameter straight through registers as the open
    /// generic, so the container closes it per request.
    /// </summary>
    [VerifyTest]
    public void RegistersAGenericImplementationAsAnOpenGeneric(
        IConventionCache<int> ints,
        IConventionCache<string> strings
    )
    {
        ints.Should().BeOfType<PassThroughCache<int>>();
        strings.Should().BeOfType<PassThroughCache<string>>();

        ints.Describe().Should().Be("open:Int32");
        strings.Describe().Should().Be("open:String");
    }

    /// <summary>
    /// Reaching an open generic through interface inheritance still registers the closed
    /// construction: StringStore declares IAuditedStore&lt;string&gt;, never IConventionStore&lt;string&gt;.
    /// </summary>
    [VerifyTest]
    public void ClosesAnOpenGenericReachedThroughInterfaceInheritance(
        IConventionStore<string> store
    )
    {
        store.Should().BeOfType<StringStore>();
        store.Describe().Should().Be("audited:string");
    }

    /// <summary>An open generic convention registers nothing for a construction nobody implements.</summary>
    [VerifyTest]
    public void DoesNotRegisterAnUnimplementedConstruction(IServiceProvider provider)
    {
        provider.GetService<IConventionStore<int>>().Should().BeNull();
        provider.GetService<IConventionHandler<CreateOrder, CreateOrder>>().Should().BeNull();
    }

    // -----------------------------------------------------------------------
    // Precedence.
    // -----------------------------------------------------------------------

    [VerifyTest]
    public void AnExplicitAttributeStillRegistersAlongsideTheConvention(
        IEnumerable<IAttributeWinsService> services
    )
    {
        var names = services.Select(service => service.Name).OrderBy(name => name).ToArray();

        names.Should().Equal(["attributed", "by-convention"]);
    }

    [VerifyTest]
    public void TheAttributedTypeKeepsItsOwnLifetime(
        IEnumerable<IAttributeWinsService> first,
        IEnumerable<IAttributeWinsService> second
    )
    {
        // The attribute declared Singleton and the convention declared Transient. The attributed
        // type is registered once, by its attribute, so it survives across resolutions while the
        // convention-registered one does not.
        var attributedFirst = first.Single(service => service.Name == "attributed");
        var attributedSecond = second.Single(service => service.Name == "attributed");

        attributedFirst.Should().BeSameAs(attributedSecond);

        var conventionFirst = first.Single(service => service.Name == "by-convention");
        var conventionSecond = second.Single(service => service.Name == "by-convention");

        conventionFirst.Should().NotBeSameAs(conventionSecond);
    }
}

/// <summary>
/// The base-class hop, proven from both sides against the same interface.
/// </summary>
public partial class ConventionBaseClassReachTests
{
    [VerifyTest]
    [ConventionNoBaseClassModule]
    public void ABaseClassHopIsNotMatchedByDefault(IEnumerable<IBaseClassReachService> services)
    {
        services
            .Select(service => service.Name)
            .OrderBy(name => name)
            .ToList()
            .Should()
            .Equal(["direct-reach"]);
    }

    [VerifyTest]
    [ConventionBaseClassModule]
    public void ABaseClassHopIsMatchedWhenOptedIn(IEnumerable<IBaseClassReachService> services)
    {
        services
            .Select(service => service.Name)
            .OrderBy(name => name)
            .ToList()
            .Should()
            .Equal(["direct-reach", "through-base"]);
    }
}
