using DependencyModules.Runtime.Attributes;
using Microsoft.Extensions.DependencyInjection;
using VerificationGlue.Mocks;

namespace SutProject.VerificationGlueTests.KeyedTests;

public interface IKeyedRegistration
{
    string Key { get; }
}

[SingletonService(Key = "A", Realm = typeof(KeyedModule))]
public class AKeyedRegistration : IKeyedRegistration
{
    public string Key => "A";
}

[SingletonService(Key = "C", Realm = typeof(KeyedModule))]
public class CKeyedRegistration : IKeyedRegistration
{
    public string Key => "C";
}

[SingletonService(Realm = typeof(KeyedModule))]
public class CKeyedDependency([FromKeyedServices("C")] IKeyedRegistration registration)
{
    public IKeyedRegistration Registration { get; } = registration;
}

[DependencyModule(OnlyRealm = true)]
public partial class KeyedModule;

[KeyedModule]
public partial class KeyedMockTests
{
    [VerifyTest]
    public void AKeyedMockReachesTheServiceThatInjectsTheKey(
        [Mock] [FromKeyedServices("C")] IKeyedRegistration registration,
        CKeyedDependency dependency
    )
    {
        registration.Key.Returns("mocked");

        Verify(ReferenceEquals(dependency.Registration, registration));
        Verify(dependency.Registration.Key == "mocked");
    }

    [VerifyTest]
    public void AKeyedMockLeavesTheOtherKeys(
        [Mock] [FromKeyedServices("C")] IKeyedRegistration registration,
        [FromKeyedServices("A")] IKeyedRegistration aRegistration
    )
    {
        Verify(aRegistration is AKeyedRegistration);
        Verify(registration is not CKeyedRegistration);
    }

    [VerifyTest]
    public void WithoutTheMockTheKeyedServiceIsReal(CKeyedDependency dependency)
    {
        Verify(dependency.Registration is CKeyedRegistration);
    }
}
