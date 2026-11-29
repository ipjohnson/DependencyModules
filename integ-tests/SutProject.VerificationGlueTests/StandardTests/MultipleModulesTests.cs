using DependencyModules.Runtime.Attributes;
using DependencyModules.Runtime.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.StandardTests;

public class StringWrapper(string value)
{
    public string Value { get; } = value;
}

[DependencyModule]
public partial class UniqueModule : IServiceCollectionConfiguration
{
    private readonly string _value;

    public UniqueModule(string value)
    {
        _value = value;
    }

    public override bool Equals(object? obj)
    {
        if (obj is UniqueModule other)
        {
            return _value == other._value;
        }
        return false;
    }

    public override int GetHashCode()
    {
        return _value.GetHashCode();
    }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient(_ => new StringWrapper(_value));
    }
}

public partial class MultipleModulesTests
{
    [VerifyTest]
    [UniqueModule("test-value")]
    [UniqueModule("test-value-2")]
    public void MultipleModuleTest(IEnumerable<StringWrapper> wrappers)
    {
        var wrapperList = wrappers.ToList();
        Verify(wrapperList.Count == 2);
        Verify(wrapperList.Any(wrapper => wrapper.Value == "test-value"));
        Verify(wrapperList.Any(wrapper => wrapper.Value == "test-value-2"));
    }

    [VerifyTest]
    [UniqueModule("test-value")]
    [UniqueModule("test-value")]
    public void SameMultipleModuleTest(IEnumerable<StringWrapper> wrappers)
    {
        var wrapperList = wrappers.ToList();
        Verify(wrapperList.Count == 1);
        Verify(wrapperList.Any(wrapper => wrapper.Value == "test-value"));
    }
}
