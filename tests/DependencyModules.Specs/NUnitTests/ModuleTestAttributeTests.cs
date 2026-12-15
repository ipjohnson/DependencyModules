using System.Reflection;
using DependencyModules.NUnit.Attributes;
using DependencyModules.NUnit.Impl;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Builders;
using NUnit.Framework.Internal.Commands;

namespace DependencyModules.Specs.NUnitTests;

/// <summary>
/// Drives the NUnit integration's test-case building directly, from VerificationGlue.Tests.
/// </summary>
/// <remarks>
/// A row that supplies more arguments than the method takes is reported as a non-runnable test,
/// which NUnit counts as a failing one — so a fixture covering it would turn the integration suite
/// red to prove it works. Calling <c>BuildFrom</c> asserts the same behaviour without that.
///
/// It also pins what is built and when: one case per row, placeholders rather than resolved
/// services, and the row kept aside so execution knows which leading arguments are real. Building a
/// container here instead would construct every mock in an assembly during discovery.
/// </remarks>
public partial class ModuleTestAttributeTests
{
    private interface IService;

    /// <summary>
    /// The methods under test, carrying real attributes — the same reflection <c>BuildFrom</c> reads
    /// from at discovery.
    /// </summary>
    private class Samples
    {
        public void NoParameters() { }

        public void OneServiceParameter(IService service) { }

        public void NumberThenService(int number, IService service) { }

        [ModuleTestCase(1)]
        [ModuleTestCase(2)]
        public void TwoRows(int number, IService service) { }

        [ModuleTestCase(7)]
        public void OneRowCoveringOneOfTwoParameters(int number, IService service) { }

        [ModuleTestCase(1, "text")]
        [ModuleTestCase(2, null)]
        public void RowsNeedingQuoting(int number, string? text) { }

        [ModuleTestCase(1, TestName = "the first one")]
        public void NamedRow(int number) { }

        [ModuleTestCase(1, 2, 3)]
        public void TooManyArguments(int first, int second) { }

        [ModuleTestCase(1, 2)]
        [ModuleTestCase(1, 2, 3)]
        public void OneGoodRowAndOneBad(int first, int second) { }

        [TenAndTwenty]
        [ModuleTestCase(99, TestName = "NinetyNine")]
        public void NamedRowAfterAnotherRowSource(int number) { }
    }

    [AttributeUsage(AttributeTargets.Method)]
    private class TenAndTwentyAttribute : Attribute, IModuleTestDataAttribute
    {
        public IEnumerable<object?[]> GetRows(MethodInfo method) =>
            [
                [10],
                [20],
            ];
    }

    [VerifyTest]
    public void BuildsOneCaseWhenThereAreNoRows()
    {
        var testMethod = Build(nameof(Samples.OneServiceParameter)).Should().ContainSingle().Which;

        testMethod.Name.Should().Be(nameof(Samples.OneServiceParameter));
        testMethod.RunState.Should().Be(RunState.Runnable);
    }

    /// <summary>
    /// The placeholder stands in for a service that does not exist yet. It has to be there, because
    /// NUnit checks the argument count against the method's parameters when the case is built.
    /// </summary>
    [VerifyTest]
    public void APlaceholderIsSuppliedForEveryParameter()
    {
        var testMethod = Build(nameof(Samples.NumberThenService)).Should().ContainSingle().Which;

        testMethod.Arguments.Should().HaveCount(2);
        testMethod.Arguments.Should().OnlyContain(argument => argument == null);
    }

    [VerifyTest]
    public void AMethodWithNoParametersBuildsWithNoArguments()
    {
        var testMethod = Build(nameof(Samples.NoParameters)).Should().ContainSingle().Which;

        testMethod.Arguments.Should().BeEmpty();
    }

    [VerifyTest]
    public void BuildsOneCasePerRow()
    {
        var built = Build(nameof(Samples.TwoRows));

        built.Should().HaveCount(2);
        built[0].Arguments[0].Should().Be(1);
        built[1].Arguments[0].Should().Be(2);
    }

    /// <summary>
    /// A row covers the leading parameters only; the rest stay null until the container fills them.
    /// </summary>
    [VerifyTest]
    public void ARowLeavesTheRemainingParametersToTheContainer()
    {
        var testMethod = Build(nameof(Samples.OneRowCoveringOneOfTwoParameters))
            .Should()
            .ContainSingle()
            .Which;

        testMethod.Arguments[0].Should().Be(7);
        testMethod.Arguments[1].Should().BeNull();
    }

    [VerifyTest]
    public void RowsAreNamedAfterTheirOwnArguments()
    {
        var testMethod = Build(nameof(Samples.OneRowCoveringOneOfTwoParameters))
            .Should()
            .ContainSingle()
            .Which;

        testMethod.Name.Should().Be("OneRowCoveringOneOfTwoParameters(7)");
    }

    /// <summary>
    /// Only the row's arguments appear. Naming a case after the trailing placeholders would produce
    /// "OneRowCoveringOneOfTwoParameters(7, null)", where the null is a service that will exist by
    /// the time the test runs.
    /// </summary>
    [VerifyTest]
    public void ARowsNameOmitsTheParametersTheContainerSupplies()
    {
        var testMethod = Build(nameof(Samples.OneRowCoveringOneOfTwoParameters))
            .Should()
            .ContainSingle()
            .Which;

        testMethod.Name.Should().NotContain("null");
    }

    [VerifyTest]
    public void StringsAreQuotedAndNullsSpelledOutInARowsName()
    {
        var built = Build(nameof(Samples.RowsNeedingQuoting));

        built[0].Name.Should().Be("RowsNeedingQuoting(1, \"text\")");
        built[1].Name.Should().Be("RowsNeedingQuoting(2, null)");
    }

    [VerifyTest]
    public void ARowCanNameItself()
    {
        var testMethod = Build(nameof(Samples.NamedRow)).Should().ContainSingle().Which;

        testMethod.Name.Should().Be("the first one");
    }

    /// <summary>
    /// The case a live fixture cannot cover, because a non-runnable test is a failing one.
    /// </summary>
    [VerifyTest]
    public void ARowWithTooManyArgumentsIsReportedRatherThanThrown()
    {
        var testMethod = Build(nameof(Samples.TooManyArguments)).Should().ContainSingle().Which;

        testMethod.RunState.Should().Be(RunState.NotRunnable);

        var reason = testMethod
            .Properties.Get(PropertyNames.SkipReason)
            .Should()
            .BeOfType<string>()
            .Which;

        reason.Should().Contain("supplied 3 arguments to a method taking 2");
    }

    /// <summary>
    /// One bad row must not take the rest of the fixture with it, which is what throwing during
    /// discovery would do.
    /// </summary>
    [VerifyTest]
    public void AGoodRowStillBuildsAlongsideABadOne()
    {
        var built = Build(nameof(Samples.OneGoodRowAndOneBad));

        built.Should().HaveCount(2);
        built[0].RunState.Should().Be(RunState.Runnable);
        built[1].RunState.Should().Be(RunState.NotRunnable);
    }

    /// <summary>
    /// A name goes to the row of its own <c>[ModuleTestCase]</c>. It must not go to the row at the
    /// same position in the rows of all the data attributes.
    /// </summary>
    [VerifyTest]
    public void ANameStaysWithTheRowOfItsOwnAttribute()
    {
        var names = Build(nameof(Samples.NamedRowAfterAnotherRowSource))
            .ToDictionary(test => (int)test.Arguments[0]!, test => test.Name);

        names[99].Should().Be("NinetyNine");
        names[10].Should().Be("NamedRowAfterAnotherRowSource(10)");
        names[20].Should().Be("NamedRowAfterAnotherRowSource(20)");
    }

    /// <summary>
    /// NUnit builds tests of its own from these attributes, and <c>[ModuleTest]</c> wraps them as it
    /// wraps its own. It cannot give their values to the method, so each one fails and says why.
    /// </summary>
    [VerifyTest]
    [Row(nameof(NUnitDataSamples.WithTestCase), "[TestCase]")]
    [Row(nameof(NUnitDataSamples.WithTestCaseSource), "[TestCaseSource]")]
    [Row(nameof(NUnitDataSamples.WithValues), "[Values]")]
    [Row(nameof(NUnitDataSamples.WithRange), "[Range]")]
    public void ATestThatNUnitBuildsFromItsOwnDataAttribute_FailsAndNamesTheAttribute(
        string methodName,
        string attributeName
    )
    {
        var tests = BuildAsNUnitDoes(methodName);

        var ownRow = tests
            .Where(test => Equals(test.Arguments[0], 1))
            .ToArray()
            .Should()
            .ContainSingle()
            .Which;

        ownRow.RunState.Should().Be(RunState.Runnable);

        var nunitTests = tests.Where(test => !Equals(test.Arguments[0], 1)).ToArray();

        nunitTests.Should().NotBeEmpty();

        foreach (var test in nunitTests)
        {
            var result = Execute(test);

            result.ResultState.Status.Should().Be(TestStatus.Failed);
            result.Message.Should().Contain(attributeName);
            result.Message.Should().Contain("[ModuleTestCase]");
        }
    }

    /// <summary>
    /// Without a row of its own, <c>[ModuleTest]</c> builds one test that takes every parameter from
    /// the container. A parameter meant for <c>[TestCase]</c> is not in the container.
    /// </summary>
    [VerifyTest]
    public void WithoutRows_TheTestOfModuleTestNamesTheDataAttributeToo()
    {
        var own = Build(nameof(NUnitDataSamples.OnlyTestCase), typeof(NUnitDataSamples))
            .Should()
            .ContainSingle()
            .Which;

        own.RunState.Should().Be(RunState.NotRunnable);

        var reason = own.Properties.Get(PropertyNames.SkipReason).Should().BeOfType<string>().Which;

        reason.Should().Contain("[TestCase]");
        reason.Should().Contain("[ModuleTestCase]");
    }

    private static TestMethod[] BuildAsNUnitDoes(string methodName)
    {
        var method = typeof(NUnitDataSamples).GetMethod(methodName)!;

        var suite = new DefaultTestCaseBuilder().BuildFrom(
            new MethodWrapper(typeof(NUnitDataSamples), method)
        );

        return suite.Tests.Cast<TestMethod>().ToArray();
    }

    /// <summary>
    /// Runs the command that <c>[ModuleTest]</c> puts around every test of its method.
    /// </summary>
    private static TestResult Execute(TestMethod testMethod)
    {
        var context = new TestExecutionContext
        {
            CurrentTest = testMethod,
            CurrentResult = testMethod.MakeTestResult(),
        };

        return new ModuleTestCommand(new TestMethodCommand(testMethod)).Execute(context);
    }

    private static TestMethod[] Build(string methodName, Type? samples = null)
    {
        samples ??= typeof(Samples);

        var method = samples.GetMethod(methodName)!;

        return new ModuleTestAttribute()
            .BuildFrom(new MethodWrapper(samples, method), suite: null)
            .ToArray();
    }
}
