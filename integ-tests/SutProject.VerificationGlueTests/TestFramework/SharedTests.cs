using System.Collections.Concurrent;
using DependencyModules.Testing.Attributes;
using VerificationGlue.Mocks;

namespace SutProject.VerificationGlueTests.TestFramework;

[Container<SutModule>(Scope = ContainerScope.Class)]
public partial class SharedTests
{
    private static readonly ConcurrentBag<ISingletonService> SharedInstances = [];

    private static readonly ConcurrentBag<IScopedService> Mocks = [];

    private static readonly ConcurrentBag<ISingletonService> OwnInstances = [];

    [VerifyTest]
    public void FirstTest(
        [Shared] ISingletonService shared,
        IDependencyOne dependencyOne,
        [Mock] IScopedService scopedService
    )
    {
        SharedInstances.Add(shared);
        Mocks.Add(scopedService);

        Verify(SharedInstances.All(seen => ReferenceEquals(seen, shared)));
        Verify(Mocks.Count(seen => ReferenceEquals(seen, scopedService)) == 1);
        Verify(ReferenceEquals(dependencyOne.ScopedService, scopedService));
    }

    [VerifyTest]
    public void SecondTest(
        [Shared] ISingletonService shared,
        IDependencyOne dependencyOne,
        [Mock] IScopedService scopedService
    )
    {
        SharedInstances.Add(shared);
        Mocks.Add(scopedService);

        Verify(SharedInstances.All(seen => ReferenceEquals(seen, shared)));
        Verify(Mocks.Count(seen => ReferenceEquals(seen, scopedService)) == 1);
        Verify(ReferenceEquals(dependencyOne.ScopedService, scopedService));
    }

    [VerifyTest]
    public void ATestWithoutSharedGetsItsOwnInstance(ISingletonService own)
    {
        OwnInstances.Add(own);

        Verify(!SharedInstances.Any(seen => ReferenceEquals(seen, own)));
        Verify(OwnInstances.Count(seen => ReferenceEquals(seen, own)) == 1);
    }

    [VerifyTest]
    public void AnotherTestWithoutSharedGetsItsOwnInstance(ISingletonService own)
    {
        OwnInstances.Add(own);

        Verify(!SharedInstances.Any(seen => ReferenceEquals(seen, own)));
        Verify(OwnInstances.Count(seen => ReferenceEquals(seen, own)) == 1);
    }
}
