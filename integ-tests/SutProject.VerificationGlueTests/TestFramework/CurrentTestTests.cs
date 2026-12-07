using DependencyModules.Testing.Attributes.Interfaces;
using DependencyModules.Testing.Impl;
using Microsoft.Extensions.DependencyInjection;

namespace SutProject.VerificationGlueTests.TestFramework;

[SutModule]
public partial class CurrentTestTests
{
    [VerifyTest]
    public void KeyIsTheTestContextOfTheRunningTest(TestContext context)
    {
        CurrentTest.Key.Should().BeSameAs(context);
    }

    [VerifyTest]
    public void DisplayNameIsTheDisplayNameOfTheTest(TestContext context)
    {
        CurrentTest.DisplayName.Should().Be(context.DisplayName);
    }

    [VerifyTest]
    public void AssemblyIsTheAssemblyOfTheTestClass()
    {
        CurrentTest.Assembly.Should().Be(typeof(CurrentTestTests).Assembly);
    }

    [VerifyTest]
    public void ALineIsWrittenToTheOutputOfTheTest()
    {
        CurrentTest.TryWriteLine("written through CurrentTest").Should().BeTrue();
    }

    [VerifyTest]
    [RecordCurrentTestAtStartup]
    public void AStartupAttributeSeesTheRunningTest(StartupRecord record, TestContext context)
    {
        record.Key.Should().BeSameAs(context);
        record.DisplayName.Should().Be(context.DisplayName);
    }
}

public sealed class StartupRecord
{
    public object? Key { get; set; }

    public string? DisplayName { get; set; }
}

// Under DependencyModules.xUnit the container is built before the test runs, so this attribute
// sees no test there. VerificationGlue builds the container inside the test.
[AttributeUsage(AttributeTargets.Method)]
public sealed class RecordCurrentTestAtStartupAttribute
    : Attribute,
        ITestServiceSetupAttribute,
        ITestStartupAttribute
{
    public void SetupServiceCollection(
        ITestMethodContext testMethod,
        IServiceCollection serviceCollection
    ) => serviceCollection.AddSingleton<StartupRecord>();

    public Task StartupAsync(ITestMethodContext testMethod, IServiceProvider serviceProvider)
    {
        var record = serviceProvider.GetRequiredService<StartupRecord>();

        record.Key = CurrentTest.Key;
        record.DisplayName = CurrentTest.DisplayName;

        return Task.CompletedTask;
    }
}
