using CSharpAuthor;
using DependencyModules.SourceGenerator.Impl.Models;

namespace DependencyModules.Specs.GeneratorTests;

/// <summary>
/// The generator's model records feed Roslyn's incremental cache, so two structurally identical
/// models built on consecutive runs must compare equal. A positional record compares
/// IReadOnlyList members by reference, which silently disables caching — these tests pin the
/// structural semantics that replaced it.
/// </summary>
public partial class ModelEqualityTests
{
    private static readonly ITypeDefinition SomeType = TypeDefinition.Get("Ns", "SomeType");
    private static readonly ITypeDefinition OtherType = TypeDefinition.Get("Ns", "OtherType");

    [VerifyTest]
    public void AttributeModel_WithSeparateButEqualLists_IsEqual()
    {
        var first = Attribute(arguments: [new AttributeArgumentValue("key", "value")]);
        var second = Attribute(arguments: [new AttributeArgumentValue("key", "value")]);

        first.Equals(second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [VerifyTest]
    public void AttributeModel_WithEmptyLists_IsEqual()
    {
        Attribute().Equals(Attribute()).Should().BeTrue();
    }

    [VerifyTest]
    public void AttributeModel_WithDifferentArguments_IsNotEqual()
    {
        var first = Attribute(arguments: [new AttributeArgumentValue("key", "one")]);
        var second = Attribute(arguments: [new AttributeArgumentValue("key", "two")]);

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void AttributeModel_WithDifferentArgumentCounts_IsNotEqual()
    {
        var first = Attribute(arguments: [new AttributeArgumentValue("key", "one")]);
        var second = Attribute();

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void AttributeModel_WithDifferentProperties_IsNotEqual()
    {
        var first = Attribute(properties: [new AttributeArgumentValue("P", 1)]);
        var second = Attribute(properties: [new AttributeArgumentValue("P", 2)]);

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void AttributeModel_WithDifferentImplementedInterfaces_IsNotEqual()
    {
        var first = Attribute(interfaces: [SomeType]);
        var second = Attribute(interfaces: [OtherType]);

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void AttributeModel_WithDifferentType_IsNotEqual()
    {
        var first = new AttributeModel(SomeType, [], [], []);
        var second = new AttributeModel(OtherType, [], [], []);

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void AttributeArgumentValue_WithEqualArrayValues_IsEqual()
    {
        var first = new AttributeArgumentValue("names", new[] { "a", "b" });
        var second = new AttributeArgumentValue("names", new[] { "a", "b" });

        first.Equals(second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [VerifyTest]
    public void AttributeArgumentValue_WithDifferentArrayValues_IsNotEqual()
    {
        var first = new AttributeArgumentValue("names", new[] { "a", "b" });
        var second = new AttributeArgumentValue("names", new[] { "a", "c" });

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void AttributeArgumentValue_WithDifferentArrayLengths_IsNotEqual()
    {
        var first = new AttributeArgumentValue("names", new[] { "a" });
        var second = new AttributeArgumentValue("names", new[] { "a", "b" });

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void AttributeArgumentValue_WithDifferentNames_IsNotEqual()
    {
        new AttributeArgumentValue("one", "value")
            .Equals(new AttributeArgumentValue("two", "value"))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void AttributeArgumentValue_WithNullValues_IsEqual()
    {
        new AttributeArgumentValue("key", null)
            .Equals(new AttributeArgumentValue("key", null))
            .Should()
            .BeTrue();
    }

    [VerifyTest]
    public void AttributeArgumentValue_NullVersusValue_IsNotEqual()
    {
        new AttributeArgumentValue("key", null)
            .Equals(new AttributeArgumentValue("key", "value"))
            .Should()
            .BeFalse();
    }

    /// <summary>
    /// A string is IEnumerable; it must not be compared character by character against a
    /// char collection.
    /// </summary>
    [VerifyTest]
    public void AttributeArgumentValue_StringVersusCharArray_IsNotEqual()
    {
        new AttributeArgumentValue("key", "ab")
            .Equals(new AttributeArgumentValue("key", new[] { 'a', 'b' }))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void ParameterInfoModel_WithSeparateButEqualAttributes_IsEqual()
    {
        var first = new ParameterInfoModel("name", SomeType, null, [Attribute()]);
        var second = new ParameterInfoModel("name", SomeType, null, [Attribute()]);

        first.Equals(second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [VerifyTest]
    public void ParameterInfoModel_WithDifferentNames_IsNotEqual()
    {
        new ParameterInfoModel("one", SomeType, null, [])
            .Equals(new ParameterInfoModel("two", SomeType, null, []))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void ParameterInfoModel_WithDifferentTypes_IsNotEqual()
    {
        new ParameterInfoModel("name", SomeType, null, [])
            .Equals(new ParameterInfoModel("name", OtherType, null, []))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void ParameterInfoModel_WithDifferentDefaultValues_IsNotEqual()
    {
        new ParameterInfoModel("name", SomeType, 1, [])
            .Equals(new ParameterInfoModel("name", SomeType, 2, []))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void ConstructorInfoModel_WithSeparateButEqualParameters_IsEqual()
    {
        var first = new ConstructorInfoModel([new ParameterInfoModel("a", SomeType, null, [])]);
        var second = new ConstructorInfoModel([new ParameterInfoModel("a", SomeType, null, [])]);

        first.Equals(second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [VerifyTest]
    public void ConstructorInfoModel_WithDifferentParameters_IsNotEqual()
    {
        new ConstructorInfoModel([new ParameterInfoModel("a", SomeType, null, [])])
            .Equals(new ConstructorInfoModel([new ParameterInfoModel("b", SomeType, null, [])]))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void ServiceFactoryModel_WithSeparateButEqualParameters_IsEqual()
    {
        var first = new ServiceFactoryModel(
            SomeType,
            "Create",
            [new ParameterInfoModel("a", SomeType, null, [])]
        );
        var second = new ServiceFactoryModel(
            SomeType,
            "Create",
            [new ParameterInfoModel("a", SomeType, null, [])]
        );

        first.Equals(second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [VerifyTest]
    public void ServiceFactoryModel_WithDifferentMethodNames_IsNotEqual()
    {
        new ServiceFactoryModel(SomeType, "Create", [])
            .Equals(new ServiceFactoryModel(SomeType, "Build", []))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void ServiceFactoryModel_WithDifferentDeclaringTypes_IsNotEqual()
    {
        new ServiceFactoryModel(SomeType, "Create", [])
            .Equals(new ServiceFactoryModel(OtherType, "Create", []))
            .Should()
            .BeFalse();
    }

    private static AttributeModel Attribute(
        IReadOnlyList<AttributeArgumentValue>? arguments = null,
        IReadOnlyList<AttributeArgumentValue>? properties = null,
        IReadOnlyList<ITypeDefinition>? interfaces = null
    ) =>
        new(
            SomeType,
            arguments ?? new List<AttributeArgumentValue>(),
            properties ?? new List<AttributeArgumentValue>(),
            interfaces ?? new List<ITypeDefinition>()
        );
}
