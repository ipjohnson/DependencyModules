using DependencyModules.Runtime.Attributes;
using SutProject;

[DependencyModule]
public partial class TestModule { }

[DependencyModule(OnlyRealm = true)]
public partial class NoNamespaceTestModule { }

#pragma warning disable CS8618
[SingletonService(Realm = typeof(NoNamespaceTestModule))]
public class SomeDependency : IDependencyOne
{
    public ISingletonService SingletonService { get; }

    public IScopedService ScopedService { get; }
}
#pragma warning restore CS8618

public partial class NoNamespaceTests
{
    [VerifyTest]
    [NoNamespaceTestModule]
    public void NoNamespaceTest(IDependencyOne dependency)
    {
        Verify(dependency is not null);
        Verify(dependency!.GetType() == typeof(SomeDependency));
    }
}
