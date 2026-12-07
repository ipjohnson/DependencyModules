using DependencyModules.Runtime.Attributes;
using DependencyModules.Runtime.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.GenericTests;

[DependencyModule]
public partial class GenericListModule : IServiceCollectionConfiguration
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient(typeof(IReadOnlyList<>), typeof(List<>));
    }
}

[SutModule]
public partial class ResolveGenericTypeTests
{
    [VerifyTest]
    public void ResolveGenericType(IGenericInterface<IDependencyOne> genericInterface)
    {
        genericInterface.Should().NotBeNull();
        genericInterface!.Value.Should().NotBeNull();
    }

    [VerifyTest]
    public void ResolveClosedGeneric(IGenericInterface<string> genericInterface)
    {
        genericInterface.Should().NotBeNull();
        genericInterface!.GetType().Should().Be(typeof(StringGeneric));
    }

    [VerifyTest]
    [SutModule]
    [GenericListModule]
    public void ResolveList(IReadOnlyList<IDependencyOne> genericList)
    {
        genericList.Should().NotBeNull();
    }
}
