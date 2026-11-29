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
        Verify(genericInterface is not null);
        Verify(genericInterface!.Value is not null);
    }

    [VerifyTest]
    public void ResolveClosedGeneric(IGenericInterface<string> genericInterface)
    {
        Verify(genericInterface is not null);
        Verify(genericInterface!.GetType() == typeof(StringGeneric));
    }

    [VerifyTest]
    [SutModule]
    [GenericListModule]
    public void ResolveList(IReadOnlyList<IDependencyOne> genericList)
    {
        Verify(genericList is not null);
    }
}
