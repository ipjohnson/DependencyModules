using System.ComponentModel;
using DependencyModules.Runtime.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace DependencyModules.Runtime.Helpers;

/// <summary>
/// One registration method that a module imports with <c>[ImportServices]</c>.
/// </summary>
/// <remarks>
/// Generated modules return it from <see cref="IDependencyModule.InternalGetModules"/>. It is equal
/// to every other instance for the same declaring type and method name, so the load operation
/// keeps the first one it reaches and runs the method one time. The arguments and the environment
/// of that first instance are the ones used.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ImportedServicesModule : IDependencyModule
{
    private readonly Action<IServiceCollection> _apply;

    /// <summary>
    /// Creates the module for one imported method.
    /// </summary>
    /// <param name="declaringType">The type that declares the method.</param>
    /// <param name="methodName">The name of the method.</param>
    /// <param name="environment">The environment the method runs in, or null for all of them.</param>
    /// <param name="apply">Calls the method with the module's arguments.</param>
    public ImportedServicesModule(
        Type declaringType,
        string methodName,
        string? environment,
        Action<IServiceCollection> apply
    )
    {
        DeclaringType = declaringType;
        MethodName = methodName;
        Environment = environment;
        _apply = apply;
    }

    /// <summary>
    /// The type that declares the method.
    /// </summary>
    public Type DeclaringType { get; }

    /// <summary>
    /// The name of the method.
    /// </summary>
    public string MethodName { get; }

    /// <summary>
    /// The environment the method runs in, or null for all of them.
    /// </summary>
    public string? Environment { get; }

    /// <inheritdoc />
    public void PopulateServiceCollection(IServiceCollection serviceCollection)
    {
        DependencyRegistry<object>.LoadModules(serviceCollection, this);
    }

    /// <inheritdoc />
    void IDependencyModule.InternalApplyServices(IServiceCollection serviceCollection)
    {
        ((IDependencyModule)this).InternalApplyServices(
            serviceCollection,
            ModuleEnvironment.CreateDefault()
        );
    }

    /// <inheritdoc />
    void IDependencyModule.InternalApplyServices(
        IServiceCollection serviceCollection,
        IModuleEnvironment environment
    )
    {
        if (Environment == null || EnvironmentConditions.NameIs(environment, Environment))
        {
            _apply(serviceCollection);
        }
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) =>
        obj is ImportedServicesModule other
        && other.DeclaringType == DeclaringType
        && string.Equals(other.MethodName, MethodName, StringComparison.Ordinal);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return DeclaringType.GetHashCode() * 31
                + StringComparer.Ordinal.GetHashCode(MethodName);
        }
    }
}
