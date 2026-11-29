namespace DependencyModules.Runtime.Attributes;

/// <summary>
/// Imports the registrations of a static <c>AddXyz(this IServiceCollection ...)</c> method into the
/// module.
/// </summary>
/// <remarks>
/// <para>
/// The generator selects a public static method of <see cref="Type"/> whose first parameter is
/// <c>IServiceCollection</c>. With no method name, it selects the one method whose name is
/// <c>Add</c> followed by an uppercase letter. The method runs one time per load operation, also
/// when more than one module imports it.
/// </para>
/// <para>
/// Each parameter after the <c>IServiceCollection</c> becomes a member of the module. The
/// generator passes a module property or a stored constructor parameter with the same name and
/// type. Otherwise it adds a settable property.
/// </para>
/// <example>
/// <code>
/// [DependencyModule]
/// [ImportServices(typeof(SplashTheMusical.Services))]
/// public partial class SomeModule;
/// </code>
/// </example>
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public class ImportServicesAttribute : Attribute
{
    /// <summary>
    /// Imports the one <c>Add</c> method of <paramref name="type"/>.
    /// </summary>
    /// <param name="type">The type that declares the registration method.</param>
    public ImportServicesAttribute(Type type)
    {
        Type = type;
    }

    /// <summary>
    /// Imports the method <paramref name="method"/> of <paramref name="type"/>.
    /// </summary>
    /// <param name="type">The type that declares the registration method.</param>
    /// <param name="method">The name of the registration method.</param>
    public ImportServicesAttribute(Type type, string method)
    {
        Type = type;
        Method = method;
    }

    /// <summary>
    /// The type that declares the registration method.
    /// </summary>
    public Type Type { get; }

    /// <summary>
    /// The name of the registration method, or null to select the one <c>Add</c> method.
    /// </summary>
    public string? Method { get; }

    /// <summary>
    /// The method runs only in this environment. Names are compared the same way as
    /// <see cref="IfEnvironmentAttribute"/> compares them.
    /// </summary>
    public string? Environment { get; set; }
}
