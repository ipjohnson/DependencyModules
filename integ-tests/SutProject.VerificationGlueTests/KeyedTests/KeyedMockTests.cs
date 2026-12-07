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

        dependency.Registration.Should().BeSameAs(registration);
        dependency.Registration.Key.Should().Be("mocked");
    }

    [VerifyTest]
    public void AKeyedMockLeavesTheOtherKeys(
        [Mock] [FromKeyedServices("C")] IKeyedRegistration registration,
        [FromKeyedServices("A")] IKeyedRegistration aRegistration
    )
    {
        aRegistration.Should().BeAssignableTo<AKeyedRegistration>();
        (registration is not CKeyedRegistration).Should().BeTrue();
    }

    [VerifyTest]
    public void WithoutTheMockTheKeyedServiceIsReal(CKeyedDependency dependency)
    {
        dependency.Registration.Should().BeAssignableTo<CKeyedRegistration>();
    }
}
