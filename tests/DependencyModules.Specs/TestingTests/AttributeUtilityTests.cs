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

        Verify(attribute?.Source == "method");
    }

    [VerifyTest]
    public void GetTestAttribute_FallsBackToTheDeclaringType()
    {
        var attribute = Method(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttribute<MarkerAttribute>();

        Verify(attribute?.Source == "class");
    }

    [VerifyTest]
    public void GetTestAttribute_ReturnsNullWhenNothingMatches()
    {
        Verify(
            Method(nameof(WithClassAttribute.MethodWithout)).GetTestAttribute<UnusedAttribute>()
                == null
        );
    }

    [VerifyTest]
    public void GetTestAttribute_OnAParameter_PrefersTheParameterAttribute()
    {
        var attribute = Parameter(nameof(WithClassAttribute.MethodWithParameterAttribute))
            .GetTestAttribute<MarkerAttribute>();

        Verify(attribute?.Source == "parameter");
    }

    [VerifyTest]
    public void GetTestAttribute_OnAnUnannotatedParameter_FallsBackToTheMethod()
    {
        var attribute = Parameter(nameof(WithClassAttribute.MethodWithItsOwn))
            .GetTestAttribute<MarkerAttribute>();

        Verify(attribute?.Source == "method");
    }

    [VerifyTest]
    public void GetTestAttribute_OnAnUnannotatedParameter_FallsBackToTheDeclaringType()
    {
        var attribute = Parameter(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttribute<MarkerAttribute>();

        Verify(attribute?.Source == "class");
    }

    [VerifyTest]
    public void GetTestAttribute_OnAParameter_ReturnsNullWhenNothingMatches()
    {
        Verify(
            Parameter(nameof(WithClassAttribute.MethodWithout)).GetTestAttribute<UnusedAttribute>()
                == null
        );
    }

    [VerifyTest]
    public void GetTestAttributes_AccumulatesTypeThenMethod()
    {
        var sources = Method(nameof(WithClassAttribute.MethodWithItsOwn))
            .GetTestAttributes<MarkerAttribute>()
            .Select(attribute => attribute.Source)
            .ToArray();

        Verify(sources.SequenceEqual(["class", "method"]));
    }

    [VerifyTest]
    public void GetTestAttributes_ReturnsJustTheTypeAttributeWhenTheMethodHasNone()
    {
        var sources = Method(nameof(WithClassAttribute.MethodWithout))
            .GetTestAttributes<MarkerAttribute>()
            .Select(attribute => attribute.Source)
            .ToArray();

        Verify(sources.SequenceEqual(["class"]));
    }

    [VerifyTest]
    public void GetTestAttributes_ReturnsEmptyWhenNothingMatches()
    {
        Verify(
            !Method(nameof(WithClassAttribute.MethodWithout))
                .GetTestAttributes<UnusedAttribute>()
                .Any()
        );
    }

    [VerifyTest]
    public void GetTestAttributes_OnAParameter_AccumulatesTypeMethodThenParameter()
    {
        var sources = Parameter(nameof(WithClassAttribute.MethodWithParameterAttribute))
            .GetTestAttributes<MarkerAttribute>()
            .Select(attribute => attribute.Source)
            .ToArray();

        Verify(sources.SequenceEqual(["class", "parameter"]));
    }

    [VerifyTest]
    public void GetTestAttributes_OnAParameter_ReturnsEmptyWhenNothingMatches()
    {
        Verify(
            !Parameter(nameof(WithClassAttribute.MethodWithout))
                .GetTestAttributes<UnusedAttribute>()
                .Any()
        );
    }
}
