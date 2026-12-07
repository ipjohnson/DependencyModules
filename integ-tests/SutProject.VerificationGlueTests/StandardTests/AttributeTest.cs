using DependencyModules.Runtime.Attributes;
using DependencyModules.Runtime.Interfaces;

namespace SutProject.VerificationGlueTests.StandardTests;

public interface ICustomAttributeInterface { }

public partial class AttributeTestModuleAttribute : ICustomAttributeInterface { }

[DependencyModule(OnlyRealm = true)]
public partial class AttributeTestModule { }

[DependencyModule]
[AttributeTestModule]
public partial class SomeModule { }

public partial class AttributeTest
{
    [VerifyTest]
    public void AttributePartialTest()
    {
        var attributeType = typeof(AttributeTestModuleAttribute);

        var interfaces = attributeType.GetInterfaces();

        interfaces.Should().Contain(typeof(ICustomAttributeInterface));
        interfaces.Should().Contain(typeof(IDependencyModuleProvider));
    }
}
