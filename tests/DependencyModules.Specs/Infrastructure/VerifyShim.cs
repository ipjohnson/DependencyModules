using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DependencyModules.Tests.Infrastructure;

/// <summary>
/// Temporary. VerificationGlue 0.9 removed <c>Verify(bool)</c>, and this class keeps the calls that
/// are not yet migrated to the fluent checks building. Delete it when no Verify call is left.
/// scripts/migrate-verify rewrites the calls.
/// </summary>
public static class VerifyShim
{
    public static void Verify(
        [DoesNotReturnIf(false)] bool condition,
        string? message = null,
        [CallerArgumentExpression(nameof(condition))] string? expression = null,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    )
    {
        condition
            .Should(subjectText: $"({expression})", file: file, line: line)
            .BeTrue(message ?? "");
    }
}
