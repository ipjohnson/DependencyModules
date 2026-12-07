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

        SharedInstances.Where(seen => !ReferenceEquals(seen, shared)).Should().BeEmpty();
        Mocks.Count(seen => ReferenceEquals(seen, scopedService)).Should().Be(1);
        dependencyOne.ScopedService.Should().BeSameAs(scopedService);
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

        SharedInstances.Where(seen => !ReferenceEquals(seen, shared)).Should().BeEmpty();
        Mocks.Count(seen => ReferenceEquals(seen, scopedService)).Should().Be(1);
        dependencyOne.ScopedService.Should().BeSameAs(scopedService);
    }

    [VerifyTest]
    public void ATestWithoutSharedGetsItsOwnInstance(ISingletonService own)
    {
        OwnInstances.Add(own);

        SharedInstances.Where(seen => ReferenceEquals(seen, own)).Should().BeEmpty();
        OwnInstances.Count(seen => ReferenceEquals(seen, own)).Should().Be(1);
    }

    [VerifyTest]
    public void AnotherTestWithoutSharedGetsItsOwnInstance(ISingletonService own)
    {
        OwnInstances.Add(own);

        SharedInstances.Where(seen => ReferenceEquals(seen, own)).Should().BeEmpty();
        OwnInstances.Count(seen => ReferenceEquals(seen, own)).Should().Be(1);
    }
}
