using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.StandardTests;

public partial class SerializerTests
{
    [VerifyTest]
    [SerializerClasses]
    public void LoadSerializer(IEnumerable<IJsonTypeInfoResolver> resolvers)
    {
        var resolverList = resolvers.ToList();

        Verify(resolverList.Count == 1);
        Verify(resolverList[0].GetType() == typeof(SerializerContext));
    }

    [VerifyTest]
    [SerializerClasses]
    [Row("A")]
    [Row("B")]
    public void LoadKeyedASerializer(string key, IServiceProvider serviceProvider)
    {
        var resolverList = serviceProvider.GetKeyedServices<IJsonTypeInfoResolver>(key).ToList();

        Verify(resolverList.Count == 1);
        Verify(resolverList[0].GetType().Name.EndsWith(key));
    }
}
