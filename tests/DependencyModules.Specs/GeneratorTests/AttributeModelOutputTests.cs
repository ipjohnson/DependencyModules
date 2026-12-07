using CSharpAuthor;
using DependencyModules.SourceGenerator.Impl;
using DependencyModules.SourceGenerator.Impl.Models;

namespace DependencyModules.Specs.GeneratorTests;

/// <summary>
/// AttributeModel turns the values captured from a source attribute back into C# for the generated
/// module attribute. Each supported value shape has to round-trip into code that compiles.
/// </summary>
public partial class AttributeModelOutputTests
{
    private static readonly ITypeDefinition SomeType = TypeDefinition.Get("Ns", "SomeType");

    [VerifyTest]
    public void GetArguments_WithNoArguments_ReturnsNothing()
    {
        Attribute().GetArguments().Any().Should().BeFalse();
    }

    [VerifyTest]
    public void GetArguments_QuotesStringValues()
    {
        var rendered = Render(
            Attribute(arguments: [new AttributeArgumentValue("name", "hello")]).GetArguments()
        );

        rendered.Should().Contain("\"hello\"");
    }

    [VerifyTest]
    public void GetArguments_WritesTypeValuesAsTypeof()
    {
        var rendered = Render(
            Attribute(arguments: [new AttributeArgumentValue("type", SomeType)]).GetArguments()
        );

        rendered.Should().Contain("typeof(");
        rendered.Should().Contain("SomeType");
    }

    [VerifyTest]
    public void GetArguments_WritesPrimitiveValuesVerbatim()
    {
        var rendered = Render(
            Attribute(arguments: [new AttributeArgumentValue("count", 42)]).GetArguments()
        );

        rendered.Should().Contain("42");
    }

    [VerifyTest]
    public void GetArguments_WritesBooleanValues()
    {
        var rendered = Render(
            Attribute(arguments: [new AttributeArgumentValue("flag", true)]).GetArguments()
        );

        rendered.Contains("True", StringComparison.OrdinalIgnoreCase).Should().BeTrue();
    }

    [VerifyTest]
    public void GetArguments_SkipsNullValues()
    {
        Attribute(arguments: [new AttributeArgumentValue("nothing", null)])
            .GetArguments()
            .Any()
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void GetArguments_WritesStringArraysAsACollection()
    {
        var rendered = Render(
            Attribute(arguments: [new AttributeArgumentValue("names", new[] { "a", "b" })])
                .GetArguments()
        );

        rendered.Should().StartWith("[");
        rendered.Should().EndWith("]");
        rendered.Should().Contain("\"a\"");
        rendered.Should().Contain("\"b\"");
        rendered.Should().Contain(",");
    }

    [VerifyTest]
    public void GetArguments_PassesThroughOutputComponents()
    {
        var component = CodeOutputComponent.Get("SomeExpression");

        var rendered = Render(
            Attribute(arguments: [new AttributeArgumentValue("value", component)]).GetArguments()
        );

        rendered.Should().Contain("SomeExpression");
    }

    [VerifyTest]
    public void GetArguments_PreservesArgumentOrder()
    {
        var rendered = Render(
            Attribute(
                    arguments:
                    [
                        new AttributeArgumentValue("first", "one"),
                        new AttributeArgumentValue("second", "two"),
                    ]
                )
                .GetArguments()
        );

        rendered
            .IndexOf("one", StringComparison.Ordinal)
            .Should()
            .BeLessThan(
                rendered.IndexOf("two", StringComparison.Ordinal),
                $"Arguments came out in the wrong order: {rendered}"
            );
    }

    [VerifyTest]
    public void PropertyValues_WithNoProperties_ReturnsNothing()
    {
        Attribute().PropertyValues().Any().Should().BeFalse();
    }

    [VerifyTest]
    public void PropertyValues_WritesNamedAssignments()
    {
        var rendered = Render(
            Attribute(properties: [new AttributeArgumentValue("Name", "value")]).PropertyValues()
        );

        rendered.Should().Contain("Name");
        rendered.Should().Contain("=");
        rendered.Should().Contain("\"value\"");
    }

    /// <summary>
    /// Property values arrive from the syntax tree already quoted; re-quoting would emit
    /// a doubly-quoted literal.
    /// </summary>
    [VerifyTest]
    public void PropertyValues_DoesNotDoubleQuoteAnAlreadyQuotedString()
    {
        var rendered = Render(
            Attribute(properties: [new AttributeArgumentValue("Name", "\"value\"")])
                .PropertyValues()
        );

        rendered.Should().NotContain("\"\"");
        rendered.Should().Contain("\"value\"");
    }

    [VerifyTest]
    public void PropertyValues_WritesTypeValuesAsTypeof()
    {
        var rendered = Render(
            Attribute(properties: [new AttributeArgumentValue("As", SomeType)]).PropertyValues()
        );

        rendered.Should().Contain("typeof(");
    }

    [VerifyTest]
    public void PropertyValues_SkipsNullValues()
    {
        Attribute(properties: [new AttributeArgumentValue("Name", null)])
            .PropertyValues()
            .Any()
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void CollectionSyntax_WithNoItems_WritesEmptyBrackets()
    {
        Render(new CollectionSyntaxDeclaration()).Should().Be("[]");
    }

    [VerifyTest]
    public void CollectionSyntax_QuotesStringItems()
    {
        var collection = new CollectionSyntaxDeclaration();
        collection.Add("value");

        Render(collection).Should().Be("[\"value\"]");
    }

    [VerifyTest]
    public void CollectionSyntax_SeparatesItemsWithCommas()
    {
        var collection = new CollectionSyntaxDeclaration();
        collection.Add("one");
        collection.Add("two");

        Render(collection).Should().Be("[\"one\", \"two\"]");
    }

    [VerifyTest]
    public void CollectionSyntax_WritesNonStringItemsVerbatim()
    {
        var collection = new CollectionSyntaxDeclaration();
        collection.Add(1);
        collection.Add(2);

        Render(collection).Should().Be("[1, 2]");
    }

    [VerifyTest]
    public void CollectionSyntax_WithTheSameItems_IsEqual()
    {
        var first = new CollectionSyntaxDeclaration();
        first.Add("a");

        var second = new CollectionSyntaxDeclaration();
        second.Add("a");

        first.Equals(second).Should().BeTrue();
    }

    [VerifyTest]
    public void CollectionSyntax_WithDifferentItems_IsNotEqual()
    {
        var first = new CollectionSyntaxDeclaration();
        first.Add("a");

        var second = new CollectionSyntaxDeclaration();
        second.Add("b");

        first.Equals(second).Should().BeFalse();
    }

    [VerifyTest]
    public void CollectionSyntax_WithDifferentCounts_IsNotEqual()
    {
        var first = new CollectionSyntaxDeclaration();
        first.Add("a");

        first.Equals(new CollectionSyntaxDeclaration()).Should().BeFalse();
    }

    [VerifyTest]
    public void CollectionSyntax_IsNotEqualToOtherTypes()
    {
        new CollectionSyntaxDeclaration().Equals("not a collection").Should().BeFalse();
    }

    private static AttributeModel Attribute(
        IReadOnlyList<AttributeArgumentValue>? arguments = null,
        IReadOnlyList<AttributeArgumentValue>? properties = null
    ) => new(SomeType, arguments ?? [], properties ?? [], []);

    private static string Render(IEnumerable<IOutputComponent> components)
    {
        var context = new OutputContext(
            new OutputContextOptions { TypeOutputMode = TypeOutputMode.Global }
        );

        foreach (var component in components)
        {
            component.WriteOutput(context);
        }

        return context.Output();
    }

    private static string Render(IOutputComponent component) => Render([component]);
}
