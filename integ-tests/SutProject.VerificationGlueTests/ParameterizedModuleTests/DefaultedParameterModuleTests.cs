namespace SutProject.VerificationGlueTests.ParameterizedModuleTests;

public partial class DefaultedParameterModuleTests
{
    /// <summary>
    /// A composition that names no parameters leaves the module's own initialiser in place.
    /// </summary>
    [VerifyTest]
    [DefaultedParameterComposer]
    public void AnUnnamedReferenceParameter_KeepsItsDefault(DefaultedParameterValues values)
    {
        values.Label.Should().Be("default-label");
    }

    /// <summary>
    /// The documented limit, pinned so it is a decision rather than a surprise: an attribute
    /// property of a value type cannot tell "not supplied" from the type's default, so a value-typed
    /// module parameter's initialiser does not survive composition by attribute.
    /// </summary>
    [VerifyTest]
    [DefaultedParameterComposer]
    public void AnUnnamedValueParameter_DoesNotKeepItsDefault(DefaultedParameterValues values)
    {
        values.Size.Should().Be(0);
    }

    [VerifyTest]
    [NamedParameterComposer]
    public void NamedParameters_AreCarriedAcross(DefaultedParameterValues values)
    {
        values.Label.Should().Be("named-label");
        values.Size.Should().Be(7);
    }
}
