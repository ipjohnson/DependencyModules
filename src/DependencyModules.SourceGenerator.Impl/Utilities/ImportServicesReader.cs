using System.Globalization;
using CSharpAuthor;
using DependencyModules.SourceGenerator.Impl.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DependencyModules.SourceGenerator.Impl.Utilities;

/// <summary>
/// Reads the <c>[ImportServices]</c> attributes of a module: selects each method and decides which
/// module member each of its parameters is passed from.
/// </summary>
/// <remarks>
/// Read from the module's symbol, so an attribute on any partial declaration counts and a method in
/// a referenced assembly is read from metadata. The generator's own output is not in the
/// compilation it reads, so a member it adds is never mistaken for one the developer wrote.
/// </remarks>
public static class ImportServicesReader
{
    private const string DependencyInjectionNamespace = "Microsoft.Extensions.DependencyInjection";

    public record Result(
        IReadOnlyList<ImportedServicesModel> Imports,
        IReadOnlyList<ImportedMemberModel> Members,
        IReadOnlyList<ImportServicesDiagnosticModel> Diagnostics
    )
    {
        public static readonly Result Empty = new(
            Array.Empty<ImportedServicesModel>(),
            Array.Empty<ImportedMemberModel>(),
            Array.Empty<ImportServicesDiagnosticModel>()
        );
    }

    /// <summary>
    /// A parameter name already bound, so a second method with the same parameter shares it.
    /// </summary>
    private record Binding(ITypeSymbol Type, string Argument, string Description);

    public static Result Read(INamedTypeSymbol module, CancellationToken cancellationToken)
    {
        var attributes = module
            .GetAttributes()
            .Where(a =>
                a.AttributeClass is { Name: "ImportServicesAttribute" } attributeClass
                && attributeClass.ContainingNamespace.ToDisplayString()
                    == KnownTypes.DependencyModules.Attributes.Namespace
            )
            .ToList();

        if (attributes.Count == 0)
        {
            return Result.Empty;
        }

        var imports = new List<ImportedServicesModel>();
        var members = new List<ImportedMemberModel>();
        var diagnostics = new List<ImportServicesDiagnosticModel>();
        var bindings = new Dictionary<string, Binding>(StringComparer.OrdinalIgnoreCase);
        var declaresConstructor = module.InstanceConstructors.Any(c => !c.IsImplicitlyDeclared);

        foreach (var attribute in attributes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // A typeof that does not bind is already a compiler error.
            if (
                attribute.ConstructorArguments.Length == 0
                || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol type
            )
            {
                continue;
            }

            var location = attribute.ApplicationSyntaxReference is { } reference
                ? LocationModel.From(reference.GetSyntax(cancellationToken))
                : LocationModel.None;

            var methodName =
                attribute.ConstructorArguments.Length > 1
                    ? attribute.ConstructorArguments[1].Value as string
                    : null;

            string? environment = null;

            foreach (var namedArgument in attribute.NamedArguments)
            {
                if (namedArgument.Key == "Environment")
                {
                    environment = namedArgument.Value.Value as string;
                }
            }

            var method = SelectMethod(module, type, methodName, location, diagnostics);

            if (method == null)
            {
                continue;
            }

            var arguments = new List<string>();
            var bound = true;

            foreach (var parameter in method.Parameters.Skip(1))
            {
                var argument = Bind(
                    module,
                    method,
                    parameter,
                    declaresConstructor,
                    bindings,
                    members,
                    location,
                    diagnostics
                );

                if (argument == null)
                {
                    bound = false;
                }
                else
                {
                    arguments.Add(argument);
                }
            }

            if (bound)
            {
                imports.Add(
                    new ImportedServicesModel(
                        type.GetTypeDefinition(),
                        method.Name,
                        environment,
                        arguments
                    )
                );
            }
        }

        return new Result(imports, members, diagnostics);
    }

    private static IMethodSymbol? SelectMethod(
        INamedTypeSymbol module,
        INamedTypeSymbol type,
        string? methodName,
        LocationModel location,
        List<ImportServicesDiagnosticModel> diagnostics
    )
    {
        var candidates = type.GetMembers()
            .OfType<IMethodSymbol>()
            .Where(m => WhyNotCandidate(m) == null)
            .ToList();

        var candidateList =
            candidates.Count == 0 ? "none" : string.Join(", ", candidates.Select(Display));

        IMethodSymbol selected;

        if (methodName == null)
        {
            var addMethods = candidates.Where(m => IsAddName(m.Name)).ToList();

            if (addMethods.Count != 1)
            {
                diagnostics.Add(
                    new ImportServicesDiagnosticModel(
                        ImportServicesProblem.NoSingleAddMethod,
                        location,
                        new[]
                        {
                            module.Name,
                            type.ToDisplayString(),
                            addMethods.Count == 0
                                ? "it has no public static method named Add followed by an uppercase "
                                    + "letter whose first parameter is IServiceCollection"
                                : "it has more than one Add method",
                            candidateList,
                        }
                    )
                );

                return null;
            }

            selected = addMethods[0];
        }
        else
        {
            var named = type.GetMembers(methodName).OfType<IMethodSymbol>().ToList();
            var namedCandidates = named.Where(m => WhyNotCandidate(m) == null).ToList();

            if (namedCandidates.Count != 1)
            {
                string reason;

                if (named.Count == 0)
                {
                    reason = "it has no method with that name";
                }
                else if (namedCandidates.Count > 1)
                {
                    reason = "more than one overload with that name is a candidate";
                }
                else
                {
                    reason = WhyNotCandidate(named[0])!;
                }

                diagnostics.Add(
                    new ImportServicesDiagnosticModel(
                        ImportServicesProblem.MethodNotFound,
                        location,
                        new[]
                        {
                            module.Name,
                            type.ToDisplayString(),
                            methodName,
                            reason,
                            candidateList,
                        }
                    )
                );

                return null;
            }

            selected = namedCandidates[0];
        }

        if (IsDependencyInjectionType(selected.Parameters[0].Type, "ServiceCollection"))
        {
            diagnostics.Add(
                new ImportServicesDiagnosticModel(
                    ImportServicesProblem.ConcreteServiceCollection,
                    location,
                    new[] { module.Name, type.ToDisplayString() + "." + Display(selected) }
                )
            );

            return null;
        }

        return selected;
    }

    /// <summary>
    /// Null when the generated module can call <paramref name="method"/>, otherwise why not.
    /// </summary>
    /// <remarks>
    /// A first parameter of the concrete <c>ServiceCollection</c> is a candidate here, so that
    /// selecting the method reports that problem rather than "no such method".
    /// </remarks>
    private static string? WhyNotCandidate(IMethodSymbol method)
    {
        if (method.MethodKind != MethodKind.Ordinary)
        {
            return "it is not an ordinary method";
        }

        if (!method.IsStatic || method.DeclaredAccessibility != Accessibility.Public)
        {
            return "it is not public static";
        }

        if (
            method.Parameters.Length == 0
            || !(
                IsDependencyInjectionType(method.Parameters[0].Type, "IServiceCollection")
                || IsDependencyInjectionType(method.Parameters[0].Type, "ServiceCollection")
            )
        )
        {
            return "its first parameter is not IServiceCollection";
        }

        if (method.IsGenericMethod)
        {
            return "it is generic";
        }

        if (method.Parameters.Any(p => p.RefKind is RefKind.Ref or RefKind.Out))
        {
            return "it has a ref or out parameter";
        }

        return null;
    }

    private static bool IsAddName(string name) =>
        name.Length > 3
        && name.StartsWith("Add", StringComparison.Ordinal)
        && char.IsUpper(name[3]);

    private static bool IsDependencyInjectionType(ITypeSymbol type, string name) =>
        type is INamedTypeSymbol namedType
        && namedType.Name == name
        && namedType.ContainingNamespace.ToDisplayString() == DependencyInjectionNamespace;

    private static string Display(IMethodSymbol method) =>
        method.Name
        + "("
        + string.Join(
            ", ",
            method.Parameters.Select(p =>
                p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            )
        )
        + ")";

    /// <summary>
    /// The argument expression for one parameter, or null after reporting why there is none.
    /// </summary>
    private static string? Bind(
        INamedTypeSymbol module,
        IMethodSymbol method,
        IParameterSymbol parameter,
        bool declaresConstructor,
        Dictionary<string, Binding> bindings,
        List<ImportedMemberModel> members,
        LocationModel location,
        List<ImportServicesDiagnosticModel> diagnostics
    )
    {
        var methodDisplay = method.ContainingType.ToDisplayString() + "." + method.Name;
        var typeDisplay = parameter.Type.ToDisplayString();

        string? Conflict(string description, ITypeSymbol? otherType)
        {
            diagnostics.Add(
                new ImportServicesDiagnosticModel(
                    ImportServicesProblem.ParameterTypeConflict,
                    location,
                    new[]
                    {
                        module.Name,
                        parameter.Name,
                        methodDisplay,
                        typeDisplay,
                        otherType == null
                            ? description
                            : $"{description}, which is '{otherType.ToDisplayString()}'",
                    }
                )
            );

            return null;
        }

        if (bindings.TryGetValue(parameter.Name, out var existing))
        {
            return SymbolEqualityComparer.Default.Equals(existing.Type, parameter.Type)
                ? existing.Argument
                : Conflict(existing.Description, existing.Type);
        }

        var property = module
            .GetMembers()
            .OfType<IPropertySymbol>()
            .FirstOrDefault(p =>
                !p.IsStatic
                && !p.IsIndexer
                && p.SetMethod != null
                && string.Equals(p.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)
            );

        if (property != null)
        {
            if (!SymbolEqualityComparer.Default.Equals(property.Type, parameter.Type))
            {
                return Conflict($"the module property '{property.Name}'", property.Type);
            }

            return Remember(
                bindings,
                parameter,
                "this." + property.Name,
                $"the module property '{property.Name}'"
            );
        }

        var stored = FindStoredConstructorParameter(module, parameter);

        if (stored != null)
        {
            return Remember(bindings, parameter, "this." + stored, $"the module member '{stored}'");
        }

        var propertyName = char.ToUpperInvariant(parameter.Name[0]) + parameter.Name.Substring(1);

        if (module.GetMembers(propertyName).Length > 0)
        {
            return Conflict(
                $"the module member '{propertyName}', which is not a settable property",
                null
            );
        }

        var optional = parameter.HasExplicitDefaultValue || parameter.IsOptional;

        if (!optional && declaresConstructor)
        {
            diagnostics.Add(
                new ImportServicesDiagnosticModel(
                    ImportServicesProblem.RequiredParameterNotSupplied,
                    location,
                    new[] { module.Name, parameter.Name, methodDisplay, typeDisplay, propertyName }
                )
            );

            return null;
        }

        var propertyType = parameter.Type.GetTypeDefinition();

        var defaultValue = optional ? DefaultValueExpression(parameter) : null;

        // A reference-typed parameter that defaults to null is a nullable property, whatever the
        // library's nullable context says.
        if (
            optional
            && parameter.Type.IsReferenceType
            && defaultValue == null
            && !propertyType.IsNullable
        )
        {
            propertyType = propertyType.MakeNullable();
        }

        members.Add(
            new ImportedMemberModel(
                propertyName,
                parameter.Name,
                propertyType,
                defaultValue,
                !optional,
                IsAttributeLegal(parameter.Type),
                parameter.Type.IsValueType,
                parameter.Type.TypeKind == TypeKind.Delegate
            )
        );

        return Remember(
            bindings,
            parameter,
            "this." + propertyName,
            $"the parameter '{parameter.Name}' of another imported method"
        );
    }

    private static string Remember(
        Dictionary<string, Binding> bindings,
        IParameterSymbol parameter,
        string argument,
        string description
    )
    {
        bindings[parameter.Name] = new Binding(parameter.Type, argument, description);

        return argument;
    }

    /// <summary>
    /// The field or property that stores a module constructor parameter with the parameter's name
    /// and type, or null.
    /// </summary>
    /// <remarks>
    /// The parameter itself cannot be passed. The generated half of the module is another partial
    /// declaration, and a primary constructor parameter is in scope only in its own declaration.
    /// </remarks>
    private static string? FindStoredConstructorParameter(
        INamedTypeSymbol module,
        IParameterSymbol parameter
    )
    {
        var hasConstructorParameter = module
            .InstanceConstructors.Where(c => !c.IsImplicitlyDeclared)
            .SelectMany(c => c.Parameters)
            .Any(p =>
                string.Equals(p.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)
                && SymbolEqualityComparer.Default.Equals(p.Type, parameter.Type)
            );

        if (!hasConstructorParameter)
        {
            return null;
        }

        foreach (var member in module.GetMembers())
        {
            if (member.IsStatic || member.IsImplicitlyDeclared)
            {
                continue;
            }

            var memberType = member switch
            {
                IFieldSymbol field => field.Type,
                IPropertySymbol { IsIndexer: false, GetMethod: not null } property => property.Type,
                _ => null,
            };

            if (
                memberType != null
                && string.Equals(
                    member.Name.TrimStart('_'),
                    parameter.Name,
                    StringComparison.OrdinalIgnoreCase
                )
                && SymbolEqualityComparer.Default.Equals(memberType, parameter.Type)
            )
            {
                return member.Name;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether an attribute property can have this type: a primitive, <c>string</c>, <c>Type</c>,
    /// an enum, or a one-dimensional array of these.
    /// </summary>
    private static bool IsAttributeLegal(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return array.Rank == 1 && IsAttributeScalar(array.ElementType);
        }

        return IsAttributeScalar(type);
    }

    private static bool IsAttributeScalar(ITypeSymbol type)
    {
        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
            case SpecialType.System_Char:
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
            case SpecialType.System_Single:
            case SpecialType.System_Double:
            case SpecialType.System_String:
                return true;
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return true;
        }

        return type is INamedTypeSymbol { Name: "Type" } named
            && named.ContainingNamespace.ToDisplayString() == "System";
    }

    /// <summary>
    /// The default value of an optional parameter as a C# expression, or null when the default of
    /// the type is the value.
    /// </summary>
    private static string? DefaultValueExpression(IParameterSymbol parameter)
    {
        if (!parameter.HasExplicitDefaultValue || parameter.ExplicitDefaultValue is not { } value)
        {
            return null;
        }

        var type = parameter.Type;

        if (
            type is INamedTypeSymbol
            {
                OriginalDefinition.SpecialType: SpecialType.System_Nullable_T
            } nullable
        )
        {
            type = nullable.TypeArguments[0];
        }

        var literal = Literal(value);

        if (type.TypeKind == TypeKind.Enum)
        {
            return $"({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({literal})";
        }

        return literal;
    }

    private static string Literal(object value) =>
        value switch
        {
            string s => SymbolDisplay.FormatLiteral(s, true),
            char c => SymbolDisplay.FormatLiteral(c, true),
            bool b => b ? "true" : "false",
            float f => FloatLiteral(f),
            double d => DoubleLiteral(d),
            decimal m => m.ToString(CultureInfo.InvariantCulture) + "M",
            long l => l.ToString(CultureInfo.InvariantCulture) + "L",
            ulong ul => ul.ToString(CultureInfo.InvariantCulture) + "UL",
            uint ui => ui.ToString(CultureInfo.InvariantCulture) + "U",
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };

    private static string FloatLiteral(float value)
    {
        if (float.IsNaN(value))
        {
            return "float.NaN";
        }

        if (float.IsInfinity(value))
        {
            return value > 0 ? "float.PositiveInfinity" : "float.NegativeInfinity";
        }

        return value.ToString("R", CultureInfo.InvariantCulture) + "F";
    }

    private static string DoubleLiteral(double value)
    {
        if (double.IsNaN(value))
        {
            return "double.NaN";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "double.PositiveInfinity" : "double.NegativeInfinity";
        }

        return value.ToString("R", CultureInfo.InvariantCulture) + "D";
    }
}
