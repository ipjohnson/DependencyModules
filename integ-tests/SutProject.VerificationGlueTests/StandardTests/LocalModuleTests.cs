using DependencyModules.Runtime.Attributes;

namespace SutProject.VerificationGlueTests.StandardTests;

public interface IGreeter
{
    string Greet(string name);
}

[SingletonService(Realm = typeof(LocalModule))]
public class Greeter : IGreeter
{
    public string Greet(string name) => $"Hello {name}";
}

[DependencyModule(OnlyRealm = true)]
public partial class LocalModule;

[LocalModule]
public partial class LocalModuleTests
{
    [VerifyTest]
    public void AModuleOfTheTestProjectRegistersItsServices(IGreeter greeter)
    {
        greeter.Greet("World").Should().Be("Hello World");
    }
}
