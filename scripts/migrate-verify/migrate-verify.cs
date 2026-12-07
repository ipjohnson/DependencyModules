// Usage: dotnet run scripts/migrate-verify/migrate-verify.cs -- <file.cs> [<file.cs> ...]
//
// Rewrites each Verify(condition) and Verify(condition, message) call in the given files to a
// VerificationGlue 0.9 fluent check, and writes the files in place. The message becomes the
// check's because argument. The rules are syntactic: a check that needs a type the subject does
// not have, such as Contain on a string with a char argument, fails the build and is fixed by hand.
// The tool prints each call it leaves unchanged, with its line and the reason. CI checks the
// formatting, so run `dotnet csharpier format` on the files afterwards.
//
//   a == b, a != b            a.Should().Be(b), a.Should().NotBe(b)
//   x == null, x is null      x.Should().BeNull()
//   x != null, x is not null  x.Should().NotBeNull()
//   x is T                    x.Should().BeAssignableTo<T>()
//   x is T t                  var t = Is<T>(x);
//   a > b, a >= b, a < b, a <= b
//                             a.Should().BeGreaterThan(b) and the other relations
//   s.Contains(x), !s.Contains(x), s.StartsWith(x), s.EndsWith(x)
//                             s.Should().Contain(x), NotContain(x), StartWith(x), EndWith(x)
//   !x                        x.Should().BeFalse()
//   anything else             x.Should().BeTrue(), with parentheses when x needs them
//
// In ==, != and the relations, a literal, typeof, nameof, default, an interpolated string, a
// member of a type such as ServiceLifetime.Singleton or string.Empty, or a name that starts with
// "expected" is the expected value, so 3 == x becomes x.Should().Be(3).

#:package Microsoft.CodeAnalysis.CSharp@4.14.0
#:property IsPackable=false

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (args.Length == 0)
{
    Console.Error.WriteLine(
        "Usage: dotnet run scripts/migrate-verify/migrate-verify.cs -- <file.cs> [<file.cs> ...]"
    );
    return 2;
}

var rewrittenTotal = 0;
var skippedTotal = 0;

foreach (var path in args)
{
    if (!File.Exists(path))
    {
        Console.Error.WriteLine($"{path}: no such file");
        return 2;
    }

    var bytes = File.ReadAllBytes(path);
    var hasBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
    var text = Encoding.UTF8.GetString(bytes, hasBom ? 3 : 0, bytes.Length - (hasBom ? 3 : 0));
    var endOfLine = text.Contains("\r\n") ? "\r\n" : "\n";

    var tree = CSharpSyntaxTree.ParseText(
        text,
        CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview),
        path
    );

    var rewriter = new VerifyRewriter(endOfLine);
    var root = rewriter.Visit(tree.GetRoot());

    if (rewriter.Rewritten > 0)
    {
        File.WriteAllText(path, root.ToFullString(), new UTF8Encoding(hasBom));
    }

    foreach (var (line, reason) in rewriter.Skipped)
    {
        Console.Error.WriteLine($"{path}({line}): left unchanged, {reason}");
    }

    Console.WriteLine(
        $"{path}: {rewriter.Rewritten} rewritten, {rewriter.Skipped.Count} left unchanged"
    );
    rewrittenTotal += rewriter.Rewritten;
    skippedTotal += rewriter.Skipped.Count;
}

Console.WriteLine($"{rewrittenTotal} rewritten, {skippedTotal} left unchanged");
return 0;

sealed class VerifyRewriter(string endOfLine) : CSharpSyntaxRewriter
{
    const int MaxLineLength = 120;

    public int Rewritten { get; private set; }

    public List<(int Line, string Reason)> Skipped { get; } = [];

    public override SyntaxNode? VisitExpressionStatement(ExpressionStatementSyntax node)
    {
        if (
            node.Expression is InvocationExpressionSyntax invocation
            && Match(invocation) is (var condition, var message)
            && Strip(condition)
                is IsPatternExpressionSyntax
                {
                    Pattern: DeclarationPatternSyntax
                    {
                        Designation: SingleVariableDesignationSyntax variable
                    } pattern
                } isPattern
        )
        {
            if (message is not null)
            {
                Skip(node, "the condition declares a variable and Is<T> takes no message");
                return node;
            }

            Rewritten++;
            var statement =
                $"var {variable.Identifier.Text} = Is<{pattern.Type}>({isPattern.Expression});";
            return SyntaxFactory.ParseStatement(statement).WithTriviaFrom(node);
        }

        return base.VisitExpressionStatement(node);
    }

    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        if (Match(node) is null)
        {
            return base.VisitInvocationExpression(node);
        }

        if (HasCommentOutsideArguments(node))
        {
            Skip(node, "a comment sits between its arguments");
            return base.VisitInvocationExpression(node);
        }

        var start = node.GetLocation().GetLineSpan().StartLinePosition.Character;
        var messageOnOwnLine =
            node.ArgumentList.Arguments.SeparatorCount == 1
            && node.ArgumentList.Arguments.GetSeparator(0)
                .TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);
        var messageIndent =
            node.ArgumentList.Arguments.Count == 2
                ? node.ArgumentList.Arguments[1].GetLeadingTrivia().ToFullString()
                : "";

        var visited = (InvocationExpressionSyntax)base.VisitInvocationExpression(node)!;
        var (condition, message) = Match(visited)!.Value;

        if (DeclaresVariable(condition))
        {
            Skip(
                node,
                "the condition declares a variable, which a fluent check would leave unassigned"
            );
            return visited;
        }

        var check = Translate(condition);
        var subject = NeedsParentheses(check.Subject)
            ? $"({check.Subject})"
            : check.Subject.ToString();
        var head = $"{subject}.Should().{check.Method}(";
        var arguments = check.Arguments.Select(a => a.ToString()).ToList();

        string text;
        if (message is null)
        {
            text = head + string.Join(", ", arguments) + ")";
        }
        else
        {
            var oneLine = head + string.Join(", ", arguments.Append(message.ToString())) + ")";
            text =
                messageOnOwnLine
                && (oneLine.Contains('\n') || start + oneLine.Length > MaxLineLength)
                    ? head
                        + string.Join(", ", arguments)
                        + (arguments.Count > 0 ? "," : "")
                        + endOfLine
                        + messageIndent
                        + message
                        + ")"
                    : oneLine;
        }

        Rewritten++;
        return SyntaxFactory.ParseExpression(text).WithTriviaFrom(node);
    }

    static (ExpressionSyntax Condition, ExpressionSyntax? Message)? Match(
        InvocationExpressionSyntax invocation
    )
    {
        if (invocation.Expression is not IdentifierNameSyntax { Identifier.Text: "Verify" })
        {
            return null;
        }

        var arguments = invocation.ArgumentList.Arguments;
        if (
            arguments.Count is < 1 or > 2
            || !IsPlain(arguments[0], "condition")
            || (arguments.Count == 2 && !IsPlain(arguments[1], "message"))
        )
        {
            return null;
        }

        return (arguments[0].Expression, arguments.Count == 2 ? arguments[1].Expression : null);
    }

    static bool IsPlain(ArgumentSyntax argument, string name) =>
        argument.RefKindKeyword.IsKind(SyntaxKind.None)
        && (argument.NameColon is null || argument.NameColon.Name.Identifier.Text == name);

    static Check Translate(ExpressionSyntax condition)
    {
        var stripped = Strip(condition);

        switch (stripped)
        {
            case BinaryExpressionSyntax binary
                when binary.IsKind(SyntaxKind.EqualsExpression)
                    || binary.IsKind(SyntaxKind.NotEqualsExpression):
            {
                var equals = binary.IsKind(SyntaxKind.EqualsExpression);
                if (IsNull(binary.Right))
                {
                    return new(binary.Left, equals ? "BeNull" : "NotBeNull", []);
                }

                if (IsNull(binary.Left))
                {
                    return new(binary.Right, equals ? "BeNull" : "NotBeNull", []);
                }

                var swap = IsExpectedValue(binary.Left) && !IsExpectedValue(binary.Right);
                return new(
                    swap ? binary.Right : binary.Left,
                    equals ? "Be" : "NotBe",
                    [swap ? binary.Left : binary.Right]
                );
            }

            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.IsExpression):
                return new(binary.Left, $"BeAssignableTo<{binary.Right}>", []);

            case BinaryExpressionSyntax binary when Relation(binary.Kind()) is { } relation:
            {
                var swap = IsExpectedValue(binary.Left) && !IsExpectedValue(binary.Right);
                return swap
                    ? new(binary.Right, relation.Flipped, [binary.Left])
                    : new(binary.Left, relation.Method, [binary.Right]);
            }

            case IsPatternExpressionSyntax isPattern:
                switch (isPattern.Pattern)
                {
                    case ConstantPatternSyntax constant when IsNull(constant.Expression):
                        return new(isPattern.Expression, "BeNull", []);
                    case UnaryPatternSyntax { Pattern: ConstantPatternSyntax constant } negated
                        when negated.OperatorToken.IsKind(SyntaxKind.NotKeyword)
                            && IsNull(constant.Expression):
                        return new(isPattern.Expression, "NotBeNull", []);
                    case TypePatternSyntax type:
                        return new(isPattern.Expression, $"BeAssignableTo<{type.Type}>", []);
                    case DeclarationPatternSyntax
                    {
                        Designation: DiscardDesignationSyntax
                    } declaration:
                        return new(isPattern.Expression, $"BeAssignableTo<{declaration.Type}>", []);
                }

                break;

            case PrefixUnaryExpressionSyntax negation
                when negation.IsKind(SyntaxKind.LogicalNotExpression):
                if (StringCall(Strip(negation.Operand)) is ("Contains", var contained, var item))
                {
                    return new(contained, "NotContain", [item]);
                }

                return new(negation.Operand, "BeFalse", []);

            case InvocationExpressionSyntax invocation
                when StringCall(invocation) is (var name, var target, var argument):
                return new(
                    target,
                    name switch
                    {
                        "Contains" => "Contain",
                        "StartsWith" => "StartWith",
                        _ => "EndWith",
                    },
                    [argument]
                );
        }

        return new(condition, "BeTrue", []);
    }

    static (string Method, string Flipped)? Relation(SyntaxKind kind) =>
        kind switch
        {
            SyntaxKind.GreaterThanExpression => ("BeGreaterThan", "BeLessThan"),
            SyntaxKind.GreaterThanOrEqualExpression => (
                "BeGreaterThanOrEqualTo",
                "BeLessThanOrEqualTo"
            ),
            SyntaxKind.LessThanExpression => ("BeLessThan", "BeGreaterThan"),
            SyntaxKind.LessThanOrEqualExpression => (
                "BeLessThanOrEqualTo",
                "BeGreaterThanOrEqualTo"
            ),
            _ => null,
        };

    // s.Contains(x), s.StartsWith(x) and s.EndsWith(x) with one positional argument.
    static (string Name, ExpressionSyntax Target, ExpressionSyntax Argument)? StringCall(
        ExpressionSyntax expression
    )
    {
        if (
            expression
                is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax
                    {
                        Name: IdentifierNameSyntax
                        {
                            Identifier.Text: "Contains" or "StartsWith" or "EndsWith"
                        } name
                    } access,
                    ArgumentList.Arguments: [{ NameColon: null } argument],
                }
            && access.IsKind(SyntaxKind.SimpleMemberAccessExpression)
            && argument.RefKindKeyword.IsKind(SyntaxKind.None)
        )
        {
            return (name.Identifier.Text, access.Expression, argument.Expression);
        }

        return null;
    }

    static ExpressionSyntax Strip(ExpressionSyntax expression) =>
        expression is ParenthesizedExpressionSyntax parenthesized
            ? Strip(parenthesized.Expression)
            : expression;

    static bool IsNull(ExpressionSyntax expression) =>
        Strip(expression).IsKind(SyntaxKind.NullLiteralExpression);

    static bool IsExpectedValue(ExpressionSyntax expression) =>
        Strip(expression) switch
        {
            LiteralExpressionSyntax => true,
            PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax } prefix =>
                prefix.IsKind(SyntaxKind.UnaryMinusExpression)
                    || prefix.IsKind(SyntaxKind.UnaryPlusExpression),
            TypeOfExpressionSyntax or DefaultExpressionSyntax or SizeOfExpressionSyntax => true,
            InterpolatedStringExpressionSyntax => true,
            InvocationExpressionSyntax
            {
                Expression: IdentifierNameSyntax { Identifier.Text: "nameof" }
            } => true,
            MemberAccessExpressionSyntax { Expression: PredefinedTypeSyntax } => true,
            MemberAccessExpressionSyntax access => IsTypeMember(access),
            IdentifierNameSyntax name => name.Identifier.Text.StartsWith(
                "expected",
                StringComparison.OrdinalIgnoreCase
            ),
            _ => false,
        };

    // A chain of names that each start with an upper-case letter, such as ServiceLifetime.Singleton.
    static bool IsTypeMember(ExpressionSyntax expression) =>
        expression switch
        {
            IdentifierNameSyntax name => char.IsUpper(name.Identifier.Text[0]),
            MemberAccessExpressionSyntax access
                when access.IsKind(SyntaxKind.SimpleMemberAccessExpression) => access.Name
                is IdentifierNameSyntax name
                && char.IsUpper(name.Identifier.Text[0])
                && IsTypeMember(access.Expression),
            _ => false,
        };

    // Whether `subject.Should()` would bind differently without parentheses around the subject.
    static bool NeedsParentheses(ExpressionSyntax subject) =>
        subject switch
        {
            IdentifierNameSyntax
            or GenericNameSyntax
            or ThisExpressionSyntax
            or BaseExpressionSyntax => false,
            MemberAccessExpressionSyntax access => !access.IsKind(
                SyntaxKind.SimpleMemberAccessExpression
            ),
            InvocationExpressionSyntax or ElementAccessExpressionSyntax => false,
            ParenthesizedExpressionSyntax or TupleExpressionSyntax => false,
            LiteralExpressionSyntax or InterpolatedStringExpressionSyntax => false,
            TypeOfExpressionSyntax
            or DefaultExpressionSyntax
            or SizeOfExpressionSyntax
            or CheckedExpressionSyntax => false,
            ObjectCreationExpressionSyntax
            or ArrayCreationExpressionSyntax
            or ImplicitArrayCreationExpressionSyntax => false,
            PostfixUnaryExpressionSyntax postfix => !postfix.IsKind(
                SyntaxKind.SuppressNullableWarningExpression
            ),
            _ => true,
        };

    static bool DeclaresVariable(ExpressionSyntax condition) =>
        condition
            .DescendantNodesAndSelf()
            .Any(n =>
                n switch
                {
                    DeclarationExpressionSyntax => true,
                    SingleVariableDesignationSyntax => true,
                    _ => false,
                }
            );

    static bool HasCommentOutsideArguments(InvocationExpressionSyntax invocation)
    {
        // Span leaves out the node's leading and trailing trivia, which the rewrite drops.
        static int Comments(SyntaxNode node) =>
            node.DescendantTrivia()
                .Count(t =>
                    node.Span.Contains(t.Span)
                    && (
                        t.IsKind(SyntaxKind.SingleLineCommentTrivia)
                        || t.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    )
                );

        var inArguments = invocation.ArgumentList.Arguments.Sum(a => Comments(a.Expression));
        return Comments(invocation.ArgumentList) != inArguments;
    }

    void Skip(SyntaxNode node, string reason) =>
        Skipped.Add((node.GetLocation().GetLineSpan().StartLinePosition.Line + 1, reason));

    sealed record Check(
        ExpressionSyntax Subject,
        string Method,
        IReadOnlyList<ExpressionSyntax> Arguments
    );
}
