using Microsoft.Extensions.DependencyInjection;
using SecondarySutProject;
using SutProject.Glue;

namespace SutProject.VerificationGlueTests.GlueTests;

public partial class GlueTests
{
    [VerifyTest]
    [SutModule]
    public void OneModule_GivesItsItems(GlueConsumer consumer, IServiceProvider provider)
    {
        consumer.Steps.Select(step => step.Name).Should().Equal(["first"]);
        consumer.StepsByName.Keys.Should().Equal(["first"]);
        provider.GetServices<IGlueStep>().Should().BeEmpty();
    }

    [VerifyTest]
    [SecondarySutModule]
    public void ModulesOfTwoAssemblies_GiveOneCollection(GlueConsumer consumer)
    {
        consumer.Steps.Select(step => step.Name).Should().Equal(["second", "first"]);
        consumer.StepsByName.Keys.Should().Equal(["first", "second"]);
        consumer.StepsByName["first"].GetType().Should().Be(typeof(FirstGlueStep));
    }

    [VerifyTest]
    [SutModule]
    public void AFunc_BuildsAnObjectFromItsArgumentAndTheProvider(
        GlueConsumer consumer,
        ISingletonService singletonService
    )
    {
        var job = consumer.CreateJob(12);

        job.Id.Should().Be(12);
        job.SingletonService.Should().BeSameAs(singletonService);
        consumer.CreateJob(12).Should().NotBeSameAs(job);
    }
}
