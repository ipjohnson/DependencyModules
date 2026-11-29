using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using CSharpAuthor;
using DependencyModules.SourceGenerator.Impl.Models;
using DependencyModules.SourceGenerator.Impl.Utilities;
using Microsoft.CodeAnalysis;
using static CSharpAuthor.SyntaxHelpers;

namespace DependencyModules.SourceGenerator.Impl;

public class DependencyModuleWriter
{
    private readonly bool _generateAttribute;

    public DependencyModuleWriter(bool generateAttribute)
    {
        _generateAttribute = generateAttribute;
    }

    /// <summary>
    /// Registers the module writer and the diagnostics about a module's declaration.
    /// </summary>
    /// <remarks>
    /// Together, because they are two halves of one thing and only the second can see the
    /// compilation. Emission stays on the models alone so it is not re-run per keystroke;
    /// the diagnostics combine the compilation, which they need in order to report against a syntax
    /// tree rather than a bare file path — without one, neither <c>.editorconfig</c> nor
    /// <c>#pragma warning disable</c> can silence them.
    /// </remarks>
    public static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValueProvider<
            ImmutableArray<(ModuleEntryPointModel Left, DependencyModuleConfigurationModel Right)>
        > valuesProvider,
        bool generateAttribute
    )
    {
        context.RegisterSourceOutput(
            valuesProvider,
            new DependencyModuleWriter(generateAttribute).GenerateSource
        );

        context.RegisterSourceOutput(
            valuesProvider.Combine(context.CompilationProvider),
            (productionContext, input) =>
            {
                if (input.Left.Length > 0)
                {
                    FileLogger.Wrap(
                        "ModuleEntryPointDiagnostics",
                        input.Left[0].Right,
                        productionContext,
                        _ => ModuleEntryPointDiagnostics.Report(productionContext, input)
                    );
                }
            }
        );
    }

    public void GenerateSource(
        SourceProductionContext context,
        ImmutableArray<(
            ModuleEntryPointModel Left,
            DependencyModuleConfigurationModel Right
        )> allEntryPoints
    )
    {
        if (allEntryPoints.Length == 0)
        {
            return;
        }

        FileLogger.Wrap(
            "DependencyModuleWriter",
            allEntryPoints[0].Right,
            context,
            logger => GenerateModules(context, allEntryPoints, logger)
        );
    }

    private void GenerateModules(
        SourceProductionContext context,
        ImmutableArray<(
            ModuleEntryPointModel Left,
            DependencyModuleConfigurationModel Right
        )> allEntryPoints,
        FileLogger logger
    )
    {
        var (entryPointList, configurationModel) = EntryModelUtil.ConsolidateEntryPointModels(
            allEntryPoints
        );

        foreach (var entryPointModel in entryPointList)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            // A failure stops only its own module. A module with no generated part does not
            // implement IDependencyModule, so every AddModule call that names it fails with CS0311.
            try
            {
                ProcessEntryPoint(
                    context,
                    WithDelegateTarget(entryPointModel, entryPointList),
                    configurationModel
                );
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.Error(
                    $"{entryPointModel.EntryPointType.Name}: {exception.Message}\n{exception.StackTrace}"
                );

                context.ReportDiagnostic(
                    DependencyModuleDiagnostics.GeneratorFailureFrom(exception)
                );
            }
        }
    }

    /// <summary>
    /// Points an auto-generated module at the declared one carrying the registrations it would
    /// otherwise have emitted for itself.
    /// </summary>
    /// <remarks>
    /// The target joins <c>AdditionalModules</c>, so it comes out of <c>InternalGetModules</c> and
    /// the runtime loads it exactly as it loads a module named by an attribute. Nothing else about
    /// the emitted module changes, and a module with nothing to defer to is returned untouched.
    /// </remarks>
    private static ModuleEntryPointModel WithDelegateTarget(
        ModuleEntryPointModel entryPointModel,
        IList<ModuleEntryPointModel> entryPointList
    )
    {
        var target = EntryModelUtil.DelegateTargetFor(entryPointModel, entryPointList);

        if (target == null)
        {
            return entryPointModel;
        }

        var modules = new List<ITypeDefinition>(entryPointModel.AdditionalModules);

        if (!modules.Contains(target))
        {
            modules.Add(target);
        }

        return entryPointModel with
        {
            AdditionalModules = modules,
        };
    }

    private void ProcessEntryPoint(
        SourceProductionContext context,
        ModuleEntryPointModel entryPointModel,
        DependencyModuleConfigurationModel configurationModel
    )
    {
        // Both of these are reported by ModuleEntryPointDiagnostics, which owns the conditions.
        // Generating anyway is what makes them worth stopping for: a non-partial module produces
        // CS0260 against the developer's own declaration, and a nested one emits a same-named type
        // at namespace level that compiles and registers nothing. Either way the actionable message
        // would arrive buried under errors describing the symptom.
        if (
            ModuleEntryPointDiagnostics.IsNotPartial(entryPointModel)
            || ModuleEntryPointDiagnostics.IsNestedInType(entryPointModel)
        )
        {
            return;
        }

        entryPointModel = EntryModelUtil.EnsureNamespace(entryPointModel, configurationModel);

        var csharpFile = new CSharpFileDefinition(entryPointModel.EntryPointType.Namespace);

        GenerateModuleClass(entryPointModel, csharpFile);

        GenerateUseMethod(entryPointModel, configurationModel, csharpFile);

        GenerateAttribute(entryPointModel, csharpFile);

        GeneratedCodeCoverage.ExcludeMembers(csharpFile, configurationModel);

        var outputContext = new OutputContext(
            new OutputContextOptions
            {
                TypeOutputMode = TypeOutputMode.Global,
                BraceStyle = configurationModel.GeneratedCodeStyle,
            }
        );

        csharpFile.WriteOutput(outputContext);

        var source = outputContext.Output();

        source = EntryModelUtil.ApplyRecordDeclaration(source, entryPointModel);

        context.AddSource(
            entryPointModel.EntryPointType.GetFileNameHint(
                configurationModel.RootNamespace,
                "Module"
            ),
            source
        );
    }

    private void GenerateAttribute(
        ModuleEntryPointModel moduleEntryPoint,
        CSharpFileDefinition csharpFile
    )
    {
        var model = moduleEntryPoint;
        if (_generateAttribute && model.GenerateAttribute != false)
        {
            var attributeGenerator = new ModuleAttributeWriter();

            attributeGenerator.CreateAttributeClass(csharpFile, model);
        }
    }

    private void GenerateUseMethod(
        ModuleEntryPointModel entryPointModel,
        DependencyModuleConfigurationModel configurationModel,
        CSharpFileDefinition csharpFile
    )
    {
        if (string.IsNullOrEmpty(entryPointModel.UseMethod))
        {
            return;
        }
        var extensionMethod = csharpFile.AddClass(
            $"{entryPointModel.EntryPointType.Name}Extensions"
        );

        extensionMethod.Modifiers =
            ComponentModifier.Public | ComponentModifier.Static | ComponentModifier.Partial;

        var method = extensionMethod.AddMethod(entryPointModel.UseMethod!);

        method.Modifiers = ComponentModifier.Public | ComponentModifier.Static;
        method.SetReturnType(KnownTypes.Microsoft.DependencyInjection.IServiceCollection);

        var serviceProvider = method.AddParameter(
            KnownTypes.Microsoft.DependencyInjection.IServiceCollection,
            "serviceCollection"
        );
        serviceProvider.This = true;

        var parameters = new List<object>();

        foreach (var parameterInfoModel in entryPointModel.Parameters)
        {
            var param = method.AddParameter(
                parameterInfoModel.ParameterType,
                parameterInfoModel.ParameterName
            );

            parameters.Add(param);
        }

        var newStatement = New(entryPointModel.EntryPointType, parameters.ToArray());

        method.Return(serviceProvider.Invoke("AddModules", newStatement));
        method.AddUsingNamespace("DependencyModules.Runtime");
    }

    private void GenerateModuleClass(ModuleEntryPointModel model, CSharpFileDefinition csharpFile)
    {
        var classDefinition = csharpFile.AddClass(model.EntryPointType.Name);

        classDefinition.EnableNullable();
        classDefinition.Modifiers |= ComponentModifier.Partial;

        SetupStaticConstructor(classDefinition);

        ImportedMembers(classDefinition, model);

        PopulateServiceCollectionMethod(classDefinition, model);

        InternalApplyServicesMethod(classDefinition, model);

        InternalGetModulesMethod(classDefinition, model);

        InternalGetDecoratorsMethod(classDefinition, model);

        FeatureMethod(classDefinition, model);

        if (model.ModuleFeatures.HasFlag(ModuleEntryPointFeatures.ShouldImplementEquals))
        {
            EqualMethod(classDefinition, model);

            if (model.ModuleFeatures.HasFlag(ModuleEntryPointFeatures.ShouldImplementGetHashCode))
            {
                HashMethod(classDefinition, model);
            }
        }
    }

    /// <summary>
    /// The properties that carry the parameters of imported methods, and the constructor that sets
    /// the required ones.
    /// </summary>
    private static void ImportedMembers(
        ClassDefinition classDefinition,
        ModuleEntryPointModel model
    )
    {
        foreach (var member in model.ImportedMembers)
        {
            var property = classDefinition.AddProperty(member.PropertyType, member.PropertyName);

            if (member.DefaultValue != null)
            {
                property.DefaultValue = new CodeOutputComponent(member.DefaultValue)
                {
                    Indented = false,
                };
            }
        }

        var constructorMembers = model
            .ImportedMembers.Where(m => m.IsConstructorParameter)
            .ToList();

        if (constructorMembers.Count == 0)
        {
            return;
        }

        var constructor = classDefinition.AddConstructor();

        foreach (var member in constructorMembers)
        {
            var parameter = constructor.AddParameter(member.PropertyType, member.ParameterName);

            constructor.Assign(parameter).To(member.PropertyName);
        }
    }

    private void FeatureMethod(ClassDefinition classDefinition, ModuleEntryPointModel model)
    {
        if (model.Features.Count == 0)
        {
            return;
        }

        classDefinition.AddBaseType(
            KnownTypes.DependencyModules.Features.IDependencyModuleApplicatorProvider
        );

        var method = classDefinition.AddMethod("FeatureApplicators");
        method.SetReturnType(
            new GenericTypeDefinition(
                typeof(IEnumerable<>),
                new[] { KnownTypes.DependencyModules.Features.IFeatureApplicator }
            )
        );

        method.Modifiers |= ComponentModifier.Virtual | ComponentModifier.Public;

        HideFromIntelliSense(method);

        method.InterfaceImplementation = KnownTypes
            .DependencyModules
            .Features
            .IDependencyModuleApplicatorProvider;

        foreach (var typeDefinition in model.Features)
        {
            method.AddIndentedStatement(
                YieldReturn(
                    New(
                        new GenericTypeDefinition(
                            TypeDefinitionEnum.ClassDefinition,
                            KnownTypes.DependencyModules.Features.FeatureApplicator.Namespace,
                            KnownTypes.DependencyModules.Features.FeatureApplicator.Name,
                            new[] { typeDefinition }
                        ),
                        "this"
                    )
                )
            );
        }
    }

    private void HashMethod(ClassDefinition classDefinition, ModuleEntryPointModel model)
    {
        var hashMethod = classDefinition.AddMethod("GetHashCode");

        hashMethod.Modifiers |= ComponentModifier.Override;
        hashMethod.SetReturnType(typeof(int));

        var fullTypeName = string.IsNullOrEmpty(model.EntryPointType.Namespace)
            ? model.EntryPointType.Name
            : $"{model.EntryPointType.Namespace}.{model.EntryPointType.Name}";
        var stableHash = GetStableHashCode(fullTypeName);

        if (
            model.ImportedMembers.Count == 0
            || model.ModuleFeatures.HasFlag(ModuleEntryPointFeatures.DeclaresTypedEquals)
        )
        {
            hashMethod.Return(stableHash.ToString());
            return;
        }

        var hash = stableHash.ToString();

        foreach (var member in model.ImportedMembers)
        {
            var memberHash = member switch
            {
                { IsDelegate: true } =>
                    $"global::System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode({member.PropertyName})",
                { IsValueType: true } => $"{member.PropertyName}.GetHashCode()",
                _ => $"({member.PropertyName}?.GetHashCode() ?? 0)",
            };

            hash = $"({hash}) * 31 + {memberHash}";
        }

        hashMethod.Return($"unchecked({hash})");
    }

    private static int GetStableHashCode(string str)
    {
        unchecked
        {
            var hash1 = 5381;
            var hash2 = hash1;

            for (var i = 0; i < str.Length && str[i] != '\0'; i += 2)
            {
                hash1 = ((hash1 << 5) + hash1) ^ str[i];
                if (i == str.Length - 1)
                {
                    break;
                }

                hash2 = ((hash2 << 5) + hash2) ^ str[i + 1];
            }

            return hash1 + (hash2 * 1566083941);
        }
    }

    private void EqualMethod(ClassDefinition classDefinition, ModuleEntryPointModel model)
    {
        var equalMethod = classDefinition.AddMethod("Equals");

        equalMethod.Modifiers |= ComponentModifier.Override;
        equalMethod.SetReturnType(typeof(bool));

        equalMethod.AddParameter(TypeDefinition.Get(typeof(object)).MakeNullable(), "obj");

        if (model.ModuleFeatures.HasFlag(ModuleEntryPointFeatures.DeclaresTypedEquals))
        {
            equalMethod.Return($"obj is {model.EntryPointType.Name} other && Equals(other)");
        }
        else if (model.ImportedMembers.Count > 0)
        {
            var comparisons = model.ImportedMembers.Select(m =>
                m.IsDelegate
                    ? $"ReferenceEquals({m.PropertyName}, other.{m.PropertyName})"
                    : $"Equals({m.PropertyName}, other.{m.PropertyName})"
            );

            equalMethod.Return(
                $"obj is {model.EntryPointType.Name} other && " + string.Join(" && ", comparisons)
            );
        }
        else
        {
            equalMethod.Return($"obj is {model.EntryPointType.Name}");
        }
    }

    /// <summary>
    /// Hands the module's decorators to the runtime rather than applying them, so decorators from
    /// every module can be sorted together. Emitted unconditionally: a module may gain decorators
    /// from a source the registrations file never saw, and returning an empty list costs nothing.
    /// </summary>
    private void InternalGetDecoratorsMethod(
        ClassDefinition classDefinition,
        ModuleEntryPointModel model
    )
    {
        var method = classDefinition.AddMethod("InternalGetDecorators");

        HideFromIntelliSense(method);

        method.InterfaceImplementation = KnownTypes.DependencyModules.Interfaces.IDependencyModule;
        method.SetReturnType(
            new GenericTypeDefinition(
                typeof(IEnumerable<>),
                new[] { KnownTypes.DependencyModules.Helpers.DecoratorRegistration }
            )
        );

        var closedType = new GenericTypeDefinition(
            TypeDefinitionEnum.ClassDefinition,
            KnownTypes.DependencyModules.Helpers.Namespace,
            "DependencyRegistry",
            new[] { model.EntryPointType }
        );

        method.Return(
            new StaticInvokeStatement(closedType, "GetDecorators", new List<IOutputComponent>())
            {
                Indented = false,
            }
        );
    }

    private void InternalGetModulesMethod(
        ClassDefinition classDefinition,
        ModuleEntryPointModel model
    )
    {
        var attributeModels = FilterAttributes(model.AttributeModels);

        var getModulesMethod = classDefinition.AddMethod("InternalGetModules");

        HideFromIntelliSense(getModulesMethod);

        getModulesMethod.InterfaceImplementation = KnownTypes
            .DependencyModules
            .Interfaces
            .IDependencyModule;
        getModulesMethod.SetReturnType(TypeDefinition.Get(typeof(IEnumerable<object>)));

        var parametersList = new List<IOutputComponent>();

        foreach (var additionalModule in model.AdditionalModules)
        {
            if (additionalModule != null)
            {
                var newStatement = New(additionalModule);

                parametersList.Add(newStatement);
            }
        }

        foreach (var modelAttributeModel in attributeModels)
        {
            var newStatement = New(
                modelAttributeModel.TypeDefinition,
                modelAttributeModel.GetArguments().Select(o => (object)o).ToArray()
            );

            foreach (var propertyValue in modelAttributeModel.PropertyValues())
            {
                newStatement.AddInitValue(propertyValue);
            }

            parametersList.Add(newStatement);
        }

        foreach (var import in model.ImportedServices)
        {
            parametersList.Add(ImportedServicesStatement(import));
        }

        var closedType = new GenericTypeDefinition(
            TypeDefinitionEnum.ClassDefinition,
            KnownTypes.DependencyModules.Helpers.Namespace,
            "DependencyRegistry",
            new[] { model.EntryPointType }
        );

        getModulesMethod.Return(
            new StaticInvokeStatement(closedType, "GetModules", parametersList.ToArray())
            {
                Indented = false,
            }
        );
    }

    /// <summary>
    /// One <c>ImportedServicesModule</c>. The load operation dedupes it by declaring type and
    /// method name, so the method runs one time however many modules import it.
    /// </summary>
    private static IOutputComponent ImportedServicesStatement(ImportedServicesModel import)
    {
        var declaringType = new StringBuilder();
        import.DeclaringType.WriteTypeName(declaringType, TypeOutputMode.Global);

        var arguments = new[] { "services" }.Concat(import.Arguments);

        var call =
            $"services => {declaringType}.{import.MethodName}({string.Join(", ", arguments)})";

        return New(
            TypeDefinition.Get(
                KnownTypes.DependencyModules.Helpers.Namespace,
                "ImportedServicesModule"
            ),
            TypeOf(import.DeclaringType),
            CodeOutputComponent.Get(QuoteString(import.MethodName)),
            CodeOutputComponent.Get(
                import.Environment == null ? "null" : QuoteString(import.Environment)
            ),
            CodeOutputComponent.Get(call)
        );
    }

    private List<AttributeModel> FilterAttributes(
        IReadOnlyList<AttributeModel> modelAttributeModels
    )
    {
        var attributeModels = new List<AttributeModel>();

        foreach (var modelAttributeModel in modelAttributeModels)
        {
            // ImportServicesAttribute is read by the generator and is not a module.
            if (
                modelAttributeModel.TypeDefinition.Name
                is "DependencyModuleAttribute"
                    or "ImportServicesAttribute"
            )
            {
                continue;
            }

            attributeModels.Add(modelAttributeModel);
        }

        return attributeModels;
    }

    /// <summary>
    /// Emits both overloads of <c>InternalApplyServices</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The runtime calls the environment-taking overload, and that is the one that has to exist:
    /// this module's registrations may include conditional ones, and routing them through the
    /// collection-only overload would evaluate them against the process environment rather than the
    /// one the caller passed to <c>AddModules</c>.
    /// </para>
    /// <para>
    /// The collection-only overload is emitted as well rather than left to the interface default,
    /// which does nothing. The generator package declares no dependency on the runtime package, so
    /// a consumer can pair a new generator with an older runtime that only knows to call the
    /// one-argument form — and would then register nothing at all.
    /// </para>
    /// </remarks>
    private void InternalApplyServicesMethod(
        ClassDefinition classDefinition,
        ModuleEntryPointModel model
    )
    {
        var closedType = new GenericTypeDefinition(
            TypeDefinitionEnum.ClassDefinition,
            KnownTypes.DependencyModules.Helpers.Namespace,
            "DependencyRegistry",
            new[] { model.EntryPointType }
        );

        ApplyServicesOverload(classDefinition, closedType, withEnvironment: false);
        ApplyServicesOverload(classDefinition, closedType, withEnvironment: true);
    }

    private static void ApplyServicesOverload(
        ClassDefinition classDefinition,
        ITypeDefinition closedType,
        bool withEnvironment
    )
    {
        var loadDependenciesMethod = classDefinition.AddMethod("InternalApplyServices");

        HideFromIntelliSense(loadDependenciesMethod);

        loadDependenciesMethod.InterfaceImplementation = KnownTypes
            .DependencyModules
            .Interfaces
            .IDependencyModule;

        var arguments = new List<IOutputComponent>
        {
            loadDependenciesMethod.AddParameter(
                KnownTypes.Microsoft.DependencyInjection.IServiceCollection,
                "services"
            ),
        };

        if (withEnvironment)
        {
            arguments.Add(
                loadDependenciesMethod.AddParameter(
                    KnownTypes.DependencyModules.Interfaces.IModuleEnvironment,
                    "environment"
                )
            );
        }

        loadDependenciesMethod.AddIndentedStatement(
            new StaticInvokeStatement(closedType, "ApplyServices", arguments) { Indented = false }
        );
    }

    private void PopulateServiceCollectionMethod(
        ClassDefinition classDefinition,
        ModuleEntryPointModel model
    )
    {
        classDefinition.AddBaseType(KnownTypes.DependencyModules.Interfaces.IDependencyModule);

        var loadDependenciesMethod = classDefinition.AddMethod("PopulateServiceCollection");

        var parameter = loadDependenciesMethod.AddParameter(
            KnownTypes.Microsoft.DependencyInjection.IServiceCollection,
            "services"
        );

        var closedType = new GenericTypeDefinition(
            TypeDefinitionEnum.ClassDefinition,
            KnownTypes.DependencyModules.Helpers.Namespace,
            "DependencyRegistry",
            new[] { model.EntryPointType }
        );

        loadDependenciesMethod.AddIndentedStatement(
            new StaticInvokeStatement(
                closedType,
                "LoadModules",
                new IOutputComponent[]
                {
                    parameter,
                    new CodeOutputComponent("this") { Indented = false },
                }
            )
            {
                Indented = false,
            }
        );
    }

    private void SetupStaticConstructor(ClassDefinition classDefinition)
    {
        classDefinition.AddConstructor().Modifiers = ComponentModifier.Static;
    }

    /// <remarks>
    /// Only <c>EditorBrowsable</c> hides a member from IntelliSense. <c>Browsable</c> is read by the
    /// Properties window of a designer.
    /// </remarks>
    private static void HideFromIntelliSense(MethodDefinition method) =>
        method.AddAttribute(
            TypeDefinition.Get("System.ComponentModel", "EditorBrowsable"),
            "global::System.ComponentModel.EditorBrowsableState.Never"
        );
}
