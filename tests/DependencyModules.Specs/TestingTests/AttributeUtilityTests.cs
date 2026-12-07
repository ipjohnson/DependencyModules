using System.Reflection;
using DependencyModules.Testing.Impl;

namespace DependencyModules.Specs.TestingTests;

/// <summary>
/// AttributeUtility backs the documented "test attributes can be applied at the assembly, class,
/// and test method level" behaviour, so the lookup order across those levels is the contract.
/// </summary>
public partial class AttributeUtilityTests
{
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)]
    private class MarkerAttribute(string source) : Attribute
    {
        public string Source { get; } = source;
    }

    [AttributeUsage(AttributeTargets.All)]
    private class UnusedAttribute : Attribute;

    [Marker("class")]
    private class WithClassAttribute
    {
        [Marker("method")]
        public void MethodWithItsOwn(string plain) { }

        public void MethodWithout(string plain) { }

        public void MethodWithParameterAttribute([Marker("parameter")] string annotated) { }
    }

    private static MethodInfo Method(string name) =>
        typeof(WithClassAttribute).GetMethod(name, BindingFlags.Public | BindingFlags.Instance)!;

    private static ParameterInfo Parameter(string methodName) =>
        Method(methodName).GetParameters()[0];

    [VerifyTest]
    public void GetTestAttribute_FindsAnAttributeOnTheMethod()
    {
        var attribute = Method(nameof(WithClassAttribute.MethodWithItsOwn))
            .GetTestAttribute<MarkerAttribute>();

        (attribute?.Source).Should().Be("method");
    }

    [VerifyTest]
    public void GetTestAttribute_FallsBackToTheDeclaringType()
    {
        var attribute = Method(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttribute<MarkerAttribute>();

        (attribute?.Source).Should().Be("class");
    }

    [VerifyTest]
    public void GetTestAttribute_ReturnsNullWhenNothingMatches()
    {
        Method(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttribute<UnusedAttribute>()
            .Should()
            .BeNull();
    }

    [VerifyTest]
    public void GetTestAttribute_OnAParameter_PrefersTheParameterAttribute()
    {
        var attribute = Parameter(nameof(WithClassAttribute.MethodWithParameterAttribute))
            .GetTestAttribute<MarkerAttribute>();

        (attribute?.Source).Should().Be("parameter");
    }

    [VerifyTest]
    public void GetTestAttribute_OnAnUnannotatedParameter_FallsBackToTheMethod()
    {
        var attribute = Parameter(nameof(WithClassAttribute.MethodWithItsOwn))
            .GetTestAttribute<MarkerAttribute>();

        (attribute?.Source).Should().Be("method");
    }

    [VerifyTest]
    public void GetTestAttribute_OnAnUnannotatedParameter_FallsBackToTheDeclaringType()
    {
        var attribute = Parameter(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttribute<MarkerAttribute>();

        (attribute?.Source).Should().Be("class");
    }

    [VerifyTest]
    public void GetTestAttribute_OnAParameter_ReturnsNullWhenNothingMatches()
    {
        Parameter(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttribute<UnusedAttribute>()
            .Should()
            .BeNull();
    }

    [VerifyTest]
    public void GetTestAttributes_AccumulatesTypeThenMethod()
    {
        var sources = Method(nameof(WithClassAttribute.MethodWithItsOwn))
            .GetTestAttributes<MarkerAttribute>()
            .Select(attribute => attribute.Source)
            .ToArray();

        sources.Should().Equal(["class", "method"]);
    }

    [VerifyTest]
    public void GetTestAttributes_ReturnsJustTheTypeAttributeWhenTheMethodHasNone()
    {
        var sources = Method(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttributes<MarkerAttribute>()
            .Select(attribute => attribute.Source)
            .ToArray();

        sources.Should().Equal(["class"]);
    }

    [VerifyTest]
    public void GetTestAttributes_ReturnsEmptyWhenNothingMatches()
    {
        Method(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttributes<UnusedAttribute>()
            .Should()
            .BeEmpty();
    }

    [VerifyTest]
    public void GetTestAttributes_OnAParameter_AccumulatesTypeMethodThenParameter()
    {
        var sources = Parameter(nameof(WithClassAttribute.MethodWithParameterAttribute))
            .GetTestAttributes<MarkerAttribute>()
            .Select(attribute => attribute.Source)
            .ToArray();

        sources.Should().Equal(["class", "parameter"]);
    }

    [VerifyTest]
    public void GetTestAttributes_OnAParameter_ReturnsEmptyWhenNothingMatches()
    {
        Parameter(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttributes<UnusedAttribute>()
            .Should()
            .BeEmpty();
    }
}
