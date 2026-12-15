using System.Reflection;
using DependencyModules.xUnit.Attributes;
using DependencyModules.xUnit.Impl;
using Xunit;
using Xunit.Sdk;
using Xunit.v3;
using TraitAttribute = Xunit.TraitAttribute;

namespace DependencyModules.Specs.xUnitTests;

/// <summary>
/// Drives <see cref="ModuleTestCase.CreateTests"/> directly, for the data-driven shapes.
///
/// The failure these cover is the one a test integration can least afford: four of the five row
/// sources below expanded to <em>zero</em> cases and the run reported <c>Passed!</c>. Moving a row
/// set from [InlineData] to [MemberData] therefore dropped the coverage silently. Asserting on the
/// count of tests produced is the only way that becomes visible, because every integration test
/// runs through [ModuleTest] and a case that is never created is a suite that is quietly smaller.
/// </summary>
public partial class ModuleTestCaseDataTests
{
    /// <summary>
    /// Regression test. [MemberData] resolves its member off <c>ITypeAwareDataAttribute.MemberType</c>,
    /// which xUnit back-fills in <c>ExtensibilityPointFactory.GetMethodDataAttributes</c> — a path
    /// this integration does not use, because it also sweeps assembly- and class-level attributes.
    /// Left null, <c>MemberDataAttributeBase.GetData</c> returns an empty collection rather than
    /// throwing, so the rows vanished without a diagnostic.
    /// </summary>
    [VerifyTest]
    public async Task MemberData_WithoutExplicitMemberType_ProducesOneTestPerRow()
    {
        var tests = await CreateTests(nameof(DataSample.FromTheoryData));

        tests.Should().HaveCount(2);
    }

    [VerifyTest]
    public async Task MemberData_ReturningObjectArrays_ProducesOneTestPerRow()
    {
        var tests = await CreateTests(nameof(DataSample.FromObjectArrays));

        tests.Should().HaveCount(2);
    }

    [VerifyTest]
    public async Task MemberData_ReturningTheoryDataRows_ProducesOneTestPerRow()
    {
        var tests = await CreateTests(nameof(DataSample.FromTheoryDataRows));

        tests.Should().HaveCount(2);
    }

    /// <summary>
    /// The control that made the bug invisible: an explicit MemberType needs no back-fill, so this
    /// shape worked throughout.
    /// </summary>
    [VerifyTest]
    public async Task MemberData_WithExplicitMemberType_ProducesOneTestPerRow()
    {
        var tests = await CreateTests(nameof(DataSample.FromExplicitMemberType));

        tests.Should().HaveCount(2);
    }

    [VerifyTest]
    public async Task ClassData_ProducesOneTestPerRow()
    {
        var tests = await CreateTests(nameof(DataSample.FromClassData));

        tests.Should().HaveCount(2);
    }

    /// <summary>
    /// The other control. [InlineData] carries its own literals and never needed the back-fill.
    /// </summary>
    [VerifyTest]
    public async Task InlineData_ProducesOneTestPerRow()
    {
        var tests = await CreateTests(nameof(DataSample.FromInlineData));

        tests.Should().HaveCount(2);
    }

    /// <summary>
    /// The shape the guide actually teaches, and the one the field report ran into: the row supplies
    /// the leading parameters and the container supplies the trailing one. Kept as its own set of
    /// cases because the row-count and the argument-resolution halves fail independently — the
    /// original report attributed the whole thing to the trailing parameter, which is not where it
    /// was.
    /// </summary>
    [VerifyTest]
    [Row(nameof(DataSample.TheoryDataWithContainerParameter))]
    [Row(nameof(DataSample.ObjectArraysWithContainerParameter))]
    [Row(nameof(DataSample.TheoryDataRowsWithContainerParameter))]
    [Row(nameof(DataSample.ClassDataWithContainerParameter))]
    [Row(nameof(DataSample.InlineDataWithContainerParameter))]
    public async Task RowSupplyingFewerArgumentsThanTheMethodTakes_ProducesOneTestPerRow(
        string methodName
    )
    {
        var tests = await CreateTests(methodName);

        tests.Should().HaveCount(2);
    }

    /// <summary>
    /// A row source that legitimately yields nothing must fail rather than pass, which is xUnit's
    /// own default for a theory without data. Returning zero tests silently is what turned the bug
    /// above into a green suite instead of a red one.
    /// </summary>
    [VerifyTest]
    public async Task DataAttributeYieldingNoRows_Fails()
    {
        Func<Task> create = async () => await CreateTests(nameof(DataSample.FromEmptySource));

        var thrown = await create.Should().ThrowAsync<Exception>();

        thrown.Which.Message.Should().Contain(nameof(DataSample.FromEmptySource));
    }

    /// <summary>
    /// A method with no data attribute at all is the ordinary case and still produces exactly one
    /// test — the guard above must not catch it.
    /// </summary>
    [VerifyTest]
    public async Task NoDataAttribute_ProducesOneTest()
    {
        var tests = await CreateTests(nameof(DataSample.NoRows));

        tests.Should().ContainSingle();
    }

    /// <summary>
    /// A row adds its own traits to the traits of the method and the class, as it does under
    /// [Theory]. A trait filter reads the test case, so it still selected these rows while the
    /// test of each row had no traits.
    /// </summary>
    [VerifyTest]
    public async Task ARowTest_HasTheTraitsOfTheClassTheMethodAndTheRow()
    {
        var tests = await CreateTests(typeof(TraitSample), nameof(TraitSample.Rows));

        var ordered = tests.OrderBy(test => test.TestDisplayName, StringComparer.Ordinal).ToArray();

        ordered.Should().HaveCount(2);

        var first = ordered[0];

        first.Traits.Keys.Order().ToArray().Should().Equal(["Area", "Category"]);
        first.Traits["Area"].Should().Equal(["Checkout"]);
        first.Traits["Category"].Should().Equal(["Fast"]);

        var second = ordered[1];

        second.Traits.Keys.Order().ToArray().Should().Equal(["Area", "Category", "Row"]);
        second.Traits["Row"].Should().Equal(["Second"]);
    }

    [VerifyTest]
    public async Task ATestWithoutRows_HasTheTraitsOfTheClassAndTheMethod()
    {
        var tests = await CreateTests(typeof(TraitSample), nameof(TraitSample.NoRows));

        var test = tests.Should().ContainSingle().Which;

        test.Traits.Keys.Order().ToArray().Should().Equal(["Area", "Category"]);
    }

#if XUNIT_V4
    /// <summary>
    /// 4.x gives a test the label of its row and the row's choice about parallel runs, as it does
    /// under [Theory]. The obsolete constructor sets neither, so a row marked
    /// DisableParallelization would run in parallel with the others.
    /// </summary>
    [VerifyTest]
    public async Task ARowTest_HasTheLabelAndTheParallelizationOfItsRow()
    {
        var tests = await CreateTests(
            typeof(ParallelizationSample),
            nameof(ParallelizationSample.Rows)
        );

        var ordered = tests.OrderBy(test => test.TestDisplayName, StringComparer.Ordinal).ToArray();

        ordered.Should().HaveCount(2);

        var labelled = ordered[0];

        labelled.TestLabel.Should().Be("serial");
        labelled.DisableParallelization.Should().BeTrue();

        var plain = ordered[1];

        plain.TestLabel.Should().BeNull();
        plain.DisableParallelization.Should().BeFalse();
    }
#endif

    private static Task<IReadOnlyCollection<IXunitTest>> CreateTests(string methodName) =>
        CreateTests(typeof(DataSample), methodName);

    private static async Task<IReadOnlyCollection<IXunitTest>> CreateTests(
        Type testClass,
        string methodName
    )
    {
        var testMethod = BuildTestMethod(testClass, methodName);

        var testCases = await new ModuleTestDiscoverer().Discover(
            new DiscoveryOptions(),
            testMethod,
            new ModuleTestAttribute()
        );

        var testCase = testCases.Should().ContainSingle().Which;

        return await testCase.CreateTests();
    }

    private static IXunitTestMethod BuildTestMethod(Type testClass, string methodName)
    {
#if XUNIT_V4
        // 4.x marks the one-argument constructor obsolete, and its replacement takes a
        // configFilePath that 3.x does not have.
        var assembly = new XunitTestAssembly(testClass.Assembly, configFilePath: null);
#else
        var assembly = new XunitTestAssembly(testClass.Assembly);
#endif
        var collection = new XunitTestCollection(assembly, null, false, "Test collection");
        var xunitClass = new XunitTestClass(testClass, collection);
        var method = testClass.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)!;

        return new XunitTestMethod(xunitClass, method, []);
    }

    private class DiscoveryOptions : ITestFrameworkDiscoveryOptions
    {
        private readonly Dictionary<string, object?> _values = new(
            StringComparer.OrdinalIgnoreCase
        );

        public TValue? GetValue<TValue>(string name) =>
            _values.TryGetValue(name, out var value) && value is TValue typed ? typed : default;

        public void SetValue<TValue>(string name, TValue value) => _values[name] = value;

        public string ToJson() => "{}";
    }

    /// <summary>
    /// Nested and un-attributed on purpose. The methods are reflection fixtures that the
    /// discoverer is pointed at by hand, and the discoverer is handed the attribute directly.
    /// </summary>
    /// <remarks>
    /// A row that supplies fewer arguments than the method takes is a mistake to xUnit. Under
    /// [ModuleTest] it is the documented feature: the container supplies the rest.
    /// </remarks>
    private class DataSample
    {
        public static TheoryData<string> Rows => new("first", "second");

        public static IEnumerable<object[]> ObjectArrayRows =>
            [
                ["first"],
                ["second"],
            ];

        public static IEnumerable<TheoryDataRow<string>> TheoryDataRows =>
            [new TheoryDataRow<string>("first"), new TheoryDataRow<string>("second")];

        public static TheoryData<string> NoRowsAtAll => new();

        [MemberData(nameof(Rows))]
        public void FromTheoryData(string value) { }

        [MemberData(nameof(ObjectArrayRows))]
        public void FromObjectArrays(string value) { }

        [MemberData(nameof(TheoryDataRows))]
        public void FromTheoryDataRows(string value) { }

        [MemberData(nameof(Rows), MemberType = typeof(DataSample))]
        public void FromExplicitMemberType(string value) { }

        [ClassData(typeof(SampleClassData))]
        public void FromClassData(string value) { }

        [InlineData("first")]
        [InlineData("second")]
        public void FromInlineData(string value) { }

        [MemberData(nameof(NoRowsAtAll))]
        public void FromEmptySource(string value) { }

        public void NoRows() { }

        // The trailing parameter comes from the container, not from the row.

        [MemberData(nameof(Rows))]
        public void TheoryDataWithContainerParameter(string value, ContainerSupplied supplied) { }

        [MemberData(nameof(ObjectArrayRows))]
        public void ObjectArraysWithContainerParameter(string value, ContainerSupplied supplied) { }

        [MemberData(nameof(TheoryDataRows))]
        public void TheoryDataRowsWithContainerParameter(
            string value,
            ContainerSupplied supplied
        ) { }

        [ClassData(typeof(SampleClassData))]
        public void ClassDataWithContainerParameter(string value, ContainerSupplied supplied) { }

        [InlineData("first")]
        [InlineData("second")]
        public void InlineDataWithContainerParameter(string value, ContainerSupplied supplied) { }
    }

    [Trait("Area", "Checkout")]
    private class TraitSample
    {
        [Trait("Category", "Fast")]
        [InlineData("first")]
        [InlineData("second", Traits = new[] { "Row", "Second" })]
        public void Rows(string value) { }

        [Trait("Category", "Fast")]
        public void NoRows() { }
    }

    /// <summary>
    /// Stands in for the service a real module would register. Concrete and parameterless so the
    /// resolver can supply it without any module being loaded.
    /// </summary>
    private class ContainerSupplied { }

#if XUNIT_V4
    private class ParallelizationSample
    {
        [InlineData("first", Label = "serial", DisableParallelization = true)]
        [InlineData("second")]
        public void Rows(string value) { }
    }
#endif

    private class SampleClassData : TheoryData<string>
    {
        public SampleClassData()
        {
            Add("first");
            Add("second");
        }
    }
}
