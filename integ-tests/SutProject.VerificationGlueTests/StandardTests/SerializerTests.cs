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

        resolverList.Should().HaveCount(1);
        resolverList[0].Should().BeOfType<SerializerContext>();
    }

    [VerifyTest]
    [SerializerClasses]
    [Row("A")]
    [Row("B")]
    public void LoadKeyedASerializer(string key, IServiceProvider serviceProvider)
    {
        var resolverList = serviceProvider.GetKeyedServices<IJsonTypeInfoResolver>(key).ToList();

        resolverList.Should().HaveCount(1);
        resolverList[0].GetType().Name.Should().EndWith(key);
    }
}
