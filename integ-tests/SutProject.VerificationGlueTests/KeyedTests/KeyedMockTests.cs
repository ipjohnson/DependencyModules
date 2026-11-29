using Microsoft.Extensions.DependencyInjection;
using VerificationGlue.Mocks;

namespace SutProject.VerificationGlueTests.KeyedTests;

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
