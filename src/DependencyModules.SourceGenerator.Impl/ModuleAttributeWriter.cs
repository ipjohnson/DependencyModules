using System.Text;
using CSharpAuthor;
using DependencyModules.SourceGenerator.Impl;
using DependencyModules.SourceGenerator.Impl.Models;
using DependencyModules.SourceGenerator.Impl.Utilities;
using static CSharpAuthor.SyntaxHelpers;

namespace DependencyModules.SourceGenerator.Impl;

public class ModuleAttributeWriter : BaseAttributeWriter<ModuleEntryPointModel>
{
    /// <summary>
    /// The module's own settable properties, then the properties the generator added for imported
    /// parameters whose type an attribute can hold.
    /// </summary>
    /// <remarks>
    /// An added property starts with the parameter's default value. The copy onto the module does
    /// not skip a value type, so starting it at <c>default</c> would replace the default.
    /// </remarks>
    protected override void CreateProperties(
        IConstructContainer container,
        ClassDefinition attributeClass,
        ModuleEntryPointModel model
    )
    {
        base.CreateProperties(container, attributeClass, model);

        foreach (var member in AttributeMembers(model))
        {
            var propertyType = member.PropertyType;

            if (propertyType.IsNullable && !member.IsValueType)
            {
                propertyType = TypeDefinition.Get(
                    propertyType.TypeDefinitionEnum,
                    propertyType.Namespace,
                    propertyType.Name,
                    propertyType.IsArray
                );
            }

            var property = attributeClass.AddProperty(propertyType, member.PropertyName);

            if (member.DefaultValue != null)
            {
                property.DefaultValue = new CodeOutputComponent(member.DefaultValue)
                {
                    Indented = false,
                };
            }
            else
            {
                var typeName = new StringBuilder();
                propertyType.WriteTypeName(typeName, TypeOutputMode.Global);

                property.DefaultValue = new WrapStatement(
                    CodeOutputComponent.Get(typeName.ToString()),
                    "default(",
                    ")!"
                );
            }
        }
    }

    private static IEnumerable<ImportedMemberModel> AttributeMembers(ModuleEntryPointModel model) =>
        model.ImportedMembers.Where(m => m.IsAttributeLegal && !m.IsConstructorParameter);

    protected override void CustomImplementation(
        IConstructContainer container,
        ClassDefinition attributeClass,
        ModuleEntryPointModel model
    )
    {
        var method = attributeClass.AddMethod("GetModule");

        method.SetReturnType(KnownTypes.DependencyModules.Interfaces.IDependencyModule);

        var newModule = method
            .Assign(
                New(
                    model.EntryPointType,
                    attributeClass.Fields.Select(f => f.Instance).OfType<object>().ToArray()
                )
            )
            .ToVar("newModule");

        foreach (var propertyInfoModel in model.PropertyInfoModels)
        {
            if (!propertyInfoModel.IsModuleParameter)
            {
                continue;
            }

            // Guarded whatever the declared nullability. An attribute property is null until
            // somebody assigns it, and `?` is an annotation rather than a runtime fact — so gating
            // the guard on it meant `public string Label { get; set; } = "default";` had its
            // initialiser overwritten with null by a composition that never mentioned Label, while
            // the same property written `string?` survived.
            //
            // A value-typed property compares as always-true here and is assigned unconditionally,
            // which is the existing behaviour: `int` is 0 until assigned and 0 is a legitimate
            // value, so null cannot express "unset" for one either way. CS0472 says as much, and
            // BaseAttributeWriter already wraps the class in a pragma for it.
            var block = method.If(NotEquals(propertyInfoModel.PropertyName, Null()));

            block
                .Assign(propertyInfoModel.PropertyName)
                .To(newModule.Property(propertyInfoModel.PropertyName));
        }

        foreach (var member in AttributeMembers(model))
        {
            method
                .If(NotEquals(member.PropertyName, Null()))
                .Assign(member.PropertyName)
                .To(newModule.Property(member.PropertyName));
        }

        method.Return(newModule);
    }
}
