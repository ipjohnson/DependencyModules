using CSharpAuthor;

namespace DependencyModules.SourceGenerator.Impl.Models;

/// <summary>
/// One method that a module imports with <c>[ImportServices]</c>, selected and ready to call.
/// </summary>
/// <param name="DeclaringType">The type that declares the method.</param>
/// <param name="MethodName">The selected method.</param>
/// <param name="Environment">The <c>Environment</c> of the attribute, or null.</param>
/// <param name="Arguments">
/// The module members passed after the service collection, in parameter order.
/// </param>
public record ImportedServicesModel(
    ITypeDefinition DeclaringType,
    string MethodName,
    string? Environment,
    IReadOnlyList<string> Arguments
)
{
    public virtual bool Equals(ImportedServicesModel? other) =>
        other is not null
        && DeclaringType.Equals(other.DeclaringType)
        && MethodName == other.MethodName
        && Environment == other.Environment
        && ModelEquality.ListEquals(Arguments, other.Arguments);

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = DeclaringType.GetHashCode();
            hash = hash * 31 + MethodName.GetHashCode();
            hash = hash * 31 + (Environment?.GetHashCode() ?? 0);
            hash = hash * 31 + ModelEquality.ListHashCode(Arguments);
            return hash;
        }
    }
}

/// <summary>
/// A module member that the generator adds for a parameter of an imported method.
/// </summary>
/// <param name="PropertyName">The property, the parameter name in PascalCase.</param>
/// <param name="ParameterName">The parameter name, used for a generated constructor parameter.</param>
/// <param name="PropertyType">The type of the property.</param>
/// <param name="DefaultValue">
/// The C# expression of the parameter's default value, or null when the type's default is the value.
/// </param>
/// <param name="IsConstructorParameter">
/// The parameter is required, so the generated constructor sets the property.
/// </param>
/// <param name="IsAttributeLegal">An attribute can hold the type, so the module attribute gets it.</param>
/// <param name="IsValueType">The property cannot be null.</param>
/// <param name="IsDelegate">The generated <c>Equals</c> compares the value by reference.</param>
public record ImportedMemberModel(
    string PropertyName,
    string ParameterName,
    ITypeDefinition PropertyType,
    string? DefaultValue,
    bool IsConstructorParameter,
    bool IsAttributeLegal,
    bool IsValueType,
    bool IsDelegate
);

public enum ImportServicesProblem
{
    /// <summary>No method name given, and the type has no Add method or more than one.</summary>
    NoSingleAddMethod,

    /// <summary>The named method does not exist or is not a candidate.</summary>
    MethodNotFound,

    /// <summary>The first parameter is the concrete <c>ServiceCollection</c>.</summary>
    ConcreteServiceCollection,

    /// <summary>A required parameter has no member and the module declares a constructor.</summary>
    RequiredParameterNotSupplied,

    /// <summary>A parameter has the name of a member or another parameter of a different type.</summary>
    ParameterTypeConflict,
}

/// <summary>
/// A problem with an <c>[ImportServices]</c> attribute, reported by
/// <c>ModuleEntryPointDiagnostics</c>.
/// </summary>
public record ImportServicesDiagnosticModel(
    ImportServicesProblem Problem,
    LocationModel Location,
    IReadOnlyList<string> Arguments
)
{
    public virtual bool Equals(ImportServicesDiagnosticModel? other) =>
        other is not null
        && Problem == other.Problem
        && ModelEquality.ListEquals(Arguments, other.Arguments);

    public override int GetHashCode() =>
        unchecked((int)Problem * 31 + ModelEquality.ListHashCode(Arguments));
}
