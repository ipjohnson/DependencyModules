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
        Verify(consumer.Steps.Select(step => step.Name).SequenceEqual(["first"]));
        Verify(consumer.StepsByName.Keys.SequenceEqual(["first"]));
        Verify(!provider.GetServices<IGlueStep>().Any());
    }

    [VerifyTest]
    [SecondarySutModule]
    public void ModulesOfTwoAssemblies_GiveOneCollection(GlueConsumer consumer)
    {
        Verify(consumer.Steps.Select(step => step.Name).SequenceEqual(["second", "first"]));
        Verify(consumer.StepsByName.Keys.SequenceEqual(["first", "second"]));
        Verify(consumer.StepsByName["first"].GetType() == typeof(FirstGlueStep));
    }

    [VerifyTest]
    [SutModule]
    public void AFunc_BuildsAnObjectFromItsArgumentAndTheProvider(
        GlueConsumer consumer,
        ISingletonService singletonService
    )
    {
        var job = consumer.CreateJob(12);

        Verify(job.Id == 12);
        Verify(ReferenceEquals(singletonService, job.SingletonService));
        Verify(!ReferenceEquals(job, consumer.CreateJob(12)));
    }
}
