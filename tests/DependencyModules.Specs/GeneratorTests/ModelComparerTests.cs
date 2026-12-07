using CSharpAuthor;
using DependencyModules.SourceGenerator.Impl.Models;
using DependencyModules.Tests.Infrastructure;

namespace DependencyModules.Specs.GeneratorTests;

/// <summary>
/// These comparers are what Roslyn consults to decide whether a pipeline step's output changed.
/// Every field that affects generated code must make two models compare unequal, or an edit to
/// that field will serve stale output.
/// </summary>
public partial class ModelComparerTests
{
    private readonly ModuleEntryPointModelComparer _entryPointComparer = new();
    private readonly DependencyModuleConfigurationModelComparer _configurationComparer = new();

    [VerifyTest]
    public void EntryPoints_BuiltFromTheSameValues_AreEqual()
    {
        _entryPointComparer
            .Equals(ModelFactory.EntryPoint(), ModelFactory.EntryPoint())
            .Should()
            .BeTrue();
    }

    [VerifyTest]
    public void EqualEntryPoints_ShareAHashCode()
    {
        _entryPointComparer
            .GetHashCode(ModelFactory.EntryPoint())
            .Should()
            .Be(_entryPointComparer.GetHashCode(ModelFactory.EntryPoint()));
    }

    [VerifyTest]
    public void EntryPoints_BothNull_AreEqual()
    {
        _entryPointComparer.Equals(null, null).Should().BeTrue();
    }

    [VerifyTest]
    public void EntryPoints_OneNull_AreNotEqual()
    {
        _entryPointComparer.Equals(ModelFactory.EntryPoint(), null).Should().BeFalse();
        _entryPointComparer.Equals(null, ModelFactory.EntryPoint()).Should().BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByFileLocation_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(fileLocation: "/project/A.cs"),
                ModelFactory.EntryPoint(fileLocation: "/project/B.cs")
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByType_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(entryPointType: TypeDefinition.Get("Ns", "One")),
                ModelFactory.EntryPoint(entryPointType: TypeDefinition.Get("Ns", "Two"))
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByFeatures_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(features: ModuleEntryPointFeatures.None),
                ModelFactory.EntryPoint(features: ModuleEntryPointFeatures.OnlyRealm)
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByUseMethod_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(useMethod: "UseOne"),
                ModelFactory.EntryPoint(useMethod: "UseTwo")
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByRegistrationType_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(registrationType: RegistrationType.Add),
                ModelFactory.EntryPoint(registrationType: RegistrationType.Try)
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByGenerateAttribute_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(generateAttribute: true),
                ModelFactory.EntryPoint(generateAttribute: false)
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByJsonSerializerRegistration_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(registerJsonSerializers: true),
                ModelFactory.EntryPoint(registerJsonSerializers: false)
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByFactoryGeneration_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(generateFactories: true),
                ModelFactory.EntryPoint(generateFactories: false)
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByParameters_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(parameters: [Parameter("one")]),
                ModelFactory.EntryPoint(parameters: [Parameter("two")])
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_WithSeparateButEqualParameters_AreEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(parameters: [Parameter("same")]),
                ModelFactory.EntryPoint(parameters: [Parameter("same")])
            )
            .Should()
            .BeTrue();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByProperties_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(properties: [Property("One")]),
                ModelFactory.EntryPoint(properties: [Property("Two")])
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByAttributes_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(attributes: [Attribute("One")]),
                ModelFactory.EntryPoint(attributes: [Attribute("Two")])
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_WithSeparateButEqualAttributes_AreEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(attributes: [Attribute("Same")]),
                ModelFactory.EntryPoint(attributes: [Attribute("Same")])
            )
            .Should()
            .BeTrue();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByFeatureTypes_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(featureTypes: [TypeDefinition.Get("Ns", "IOne")]),
                ModelFactory.EntryPoint(featureTypes: [TypeDefinition.Get("Ns", "ITwo")])
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void EntryPoints_DifferingByAdditionalModules_AreNotEqual()
    {
        _entryPointComparer
            .Equals(
                ModelFactory.EntryPoint(additionalModules: [TypeDefinition.Get("Ns", "One")]),
                ModelFactory.EntryPoint(additionalModules: [TypeDefinition.Get("Ns", "Two")])
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void Configurations_BuiltFromTheSameValues_AreEqual()
    {
        _configurationComparer
            .Equals(ModelFactory.Configuration(), ModelFactory.Configuration())
            .Should()
            .BeTrue();
    }

    [VerifyTest]
    public void SameConfigurationInstance_IsEqualToItself()
    {
        var configuration = ModelFactory.Configuration();

        _configurationComparer.Equals(configuration, configuration).Should().BeTrue();
    }

    [VerifyTest]
    public void Configurations_OneNull_AreNotEqual()
    {
        _configurationComparer.Equals(ModelFactory.Configuration(), null).Should().BeFalse();
        _configurationComparer.Equals(null, ModelFactory.Configuration()).Should().BeFalse();
    }

    [VerifyTest]
    public void EqualConfigurations_ShareAHashCode()
    {
        _configurationComparer
            .GetHashCode(ModelFactory.Configuration())
            .Should()
            .Be(_configurationComparer.GetHashCode(ModelFactory.Configuration()));
    }

    [VerifyTest]
    [RowSource(nameof(DifferingConfigurations), DeterministicReplay = true)]
    public void Configurations_DifferingByAnyField_AreNotEqual(
        string field,
        DependencyModuleConfigurationModel other
    )
    {
        _configurationComparer
            .Equals(ModelFactory.Configuration(), other)
            .Should()
            .BeFalse(
                $"Configurations differing by {field} compared equal, so a change to it would serve stale output."
            );
    }

    public static IEnumerable<(
        string Field,
        DependencyModuleConfigurationModel Other
    )> DifferingConfigurations() =>
        [
            (
                nameof(DependencyModuleConfigurationModel.RegistrationType),
                ModelFactory.Configuration(registrationType: RegistrationType.Try)
            ),
            (
                nameof(DependencyModuleConfigurationModel.RegisterSourceGenerator),
                ModelFactory.Configuration(registerSourceGenerator: true)
            ),
            (
                nameof(DependencyModuleConfigurationModel.RootNamespace),
                ModelFactory.Configuration(rootNamespace: "Other")
            ),
            (
                nameof(DependencyModuleConfigurationModel.ProjectDir),
                ModelFactory.Configuration(projectDir: "/other/")
            ),
            (
                nameof(DependencyModuleConfigurationModel.AutoGenerateEntry),
                ModelFactory.Configuration(autoGenerateEntry: false)
            ),
            (
                nameof(DependencyModuleConfigurationModel.LogOutputFolder),
                ModelFactory.Configuration(logOutputFolder: "/logs")
            ),
            (
                nameof(DependencyModuleConfigurationModel.LogOutputLevel),
                ModelFactory.Configuration(logOutputLevel: LogOutputLevel.Error)
            ),
            (
                nameof(DependencyModuleConfigurationModel.GenerateFactories),
                ModelFactory.Configuration(generateFactories: true)
            ),
            (
                nameof(DependencyModuleConfigurationModel.ExcludeGeneratedCodeFromCoverage),
                ModelFactory.Configuration(excludeGeneratedCodeFromCoverage: false)
            ),
            (
                nameof(DependencyModuleConfigurationModel.GeneratedCodeStyle),
                ModelFactory.Configuration(generatedCodeStyle: BraceStyle.KAndR)
            ),
        ];

    private readonly InterceptorModelComparer _interceptorComparer = new();

    /// <summary>
    /// Realm decides which module emits an interception's applicator, and it was the one field this
    /// comparer left out — so changing only `Realm = typeof(X)` served the previous run's output and
    /// the interception stayed on whichever module had it before. Both sibling comparers already
    /// compared theirs.
    /// </summary>
    [VerifyTest]
    public void Interceptors_DifferingByRealm_AreNotEqual()
    {
        _interceptorComparer
            .Equals(
                Interceptor(realm: TypeDefinition.Get("Ns", "OneRealm")),
                Interceptor(realm: TypeDefinition.Get("Ns", "OtherRealm"))
            )
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void Interceptors_GainingARealm_AreNotEqual()
    {
        _interceptorComparer
            .Equals(Interceptor(), Interceptor(realm: TypeDefinition.Get("Ns", "OneRealm")))
            .Should()
            .BeFalse();
    }

    [VerifyTest]
    public void Interceptors_BuiltFromTheSameValues_AreEqual()
    {
        _interceptorComparer.Equals(Interceptor(), Interceptor()).Should().BeTrue();
    }

    [VerifyTest]
    public void EqualInterceptors_ShareAHashCode()
    {
        _interceptorComparer
            .GetHashCode(Interceptor())
            .Should()
            .Be(_interceptorComparer.GetHashCode(Interceptor()));
    }

    [VerifyTest]
    public void Interceptors_DifferingByRealm_DoNotShareAHashCode()
    {
        _interceptorComparer
            .GetHashCode(Interceptor())
            .Should()
            .NotBe(
                _interceptorComparer.GetHashCode(
                    Interceptor(realm: TypeDefinition.Get("Ns", "OneRealm"))
                )
            );
    }

    [VerifyTest]
    public void Interceptors_DifferingByOrder_AreNotEqual()
    {
        _interceptorComparer
            .Equals(Interceptor(order: 1), Interceptor(order: 2))
            .Should()
            .BeFalse();
    }

    private static InterceptorModel Interceptor(ITypeDefinition? realm = null, int order = 0) =>
        new(
            TypeDefinition.Get("Ns", "IService"),
            TypeDefinition.Get("Ns", "Service"),
            [],
            [],
            [],
            order,
            Realm: realm
        );

    private static ParameterInfoModel Parameter(string name) =>
        new(name, TypeDefinition.Get("Ns", "SomeType"), null, []);

    private static PropertyInfoModel Property(string name) =>
        new(TypeDefinition.Get("Ns", "SomeType"), name, false, false, true);

    private static AttributeModel Attribute(string name) =>
        new(TypeDefinition.Get("Ns", name), [], [], []);
}
