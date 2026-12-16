using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace DotNetCodeQuality.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BlankLineAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DCQ0001";

    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Separate statement groups with a blank line",
        "{0}",
        "Formatting",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: false);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(c => AnalyzeStatements(c, ((BlockSyntax)c.Node).Statements), SyntaxKind.Block);
        context.RegisterSyntaxNodeAction(c => AnalyzeStatements(c, ((SwitchSectionSyntax)c.Node).Statements), SyntaxKind.SwitchSection);
        context.RegisterSyntaxNodeAction(AnalyzeGlobalStatement, SyntaxKind.GlobalStatement);
    }

    private static void AnalyzeStatements(SyntaxNodeAnalysisContext context, SyntaxList<StatementSyntax> statements)
    {
        var text = context.Node.SyntaxTree.GetText(context.CancellationToken);
        for (var i = 1; i < statements.Count; i++)
        {
            AnalyzePair(context, text, statements[i - 1], statements[i]);
        }
    }

    private static void AnalyzeGlobalStatement(SyntaxNodeAnalysisContext context)
    {
        var current = (GlobalStatementSyntax)context.Node;
        var members = ((CompilationUnitSyntax)current.Parent!).Members;
        var index = members.IndexOf(current);
        if (index > 0 && members[index - 1] is GlobalStatementSyntax previous)
        {
            AnalyzePair(context, context.Node.SyntaxTree.GetText(context.CancellationToken), previous.Statement, current.Statement);
        }
    }

    private static void AnalyzePair(SyntaxNodeAnalysisContext context, SourceText text, StatementSyntax previous, StatementSyntax current)
    {
        var previousLine = LineOf(text, previous.Span.End);
        if (LineOf(text, current.SpanStart) == previousLine || HasBlankLineBetween(text, previousLine, LineOf(text, ContentStart(current))))
        {
            return;
        }

        if (MissingSeparation(previous, current) is { } message)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, current.GetFirstToken().GetLocation(), message));
        }
    }

    private static int LineOf(SourceText text, int position) => text.Lines.GetLineFromPosition(position).LineNumber;

    private static int ContentStart(StatementSyntax statement)
    {
        var content = statement.GetLeadingTrivia().FirstOrDefault(trivia => !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia));
        return content == default ? statement.SpanStart : content.SpanStart;
    }

    private static bool HasBlankLineBetween(SourceText text, int previousLine, int currentLine) =>
        Enumerable.Range(previousLine + 1, currentLine - previousLine - 1)
            .Any(line => string.IsNullOrWhiteSpace(text.ToString(text.Lines[line].Span)));

    private static string? MissingSeparation(StatementSyntax previous, StatementSyntax current)
    {
        if (BlockStatementName(current) is { } currentName)
        {
            return $"Add a blank line before this {currentName}";
        }

        if (BlockStatementName(previous) is { } previousName)
        {
            return $"Add a blank line after the {previousName} above";
        }

        return IsDeclarationOrAssignment(previous) != IsDeclarationOrAssignment(current)
            ? "Add a blank line between declarations or assignments and other statements"
            : null;
    }

    private static string? BlockStatementName(StatementSyntax statement) => statement switch
    {
        IfStatementSyntax s => KeywordStatement(s.IfKeyword),
        ForStatementSyntax s => KeywordStatement(s.ForKeyword),
        CommonForEachStatementSyntax s => KeywordStatement(s.ForEachKeyword),
        WhileStatementSyntax s => KeywordStatement(s.WhileKeyword),
        DoStatementSyntax s => KeywordStatement(s.DoKeyword),
        SwitchStatementSyntax s => KeywordStatement(s.SwitchKeyword),
        TryStatementSyntax s => KeywordStatement(s.TryKeyword),
        UsingStatementSyntax s => KeywordStatement(s.UsingKeyword),
        LockStatementSyntax s => KeywordStatement(s.LockKeyword),
        LocalFunctionStatementSyntax => "local function",
        _ => null,
    };

    private static string KeywordStatement(SyntaxToken keyword) => $"'{keyword.Text}' statement";

    private static bool IsDeclarationOrAssignment(StatementSyntax statement) => statement switch
    {
        LocalDeclarationStatementSyntax => true,
        ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment } => !IsDiscard(assignment.Left),
        ExpressionStatementSyntax { Expression: var expression } => expression.IsKind(SyntaxKind.PreIncrementExpression)
            || expression.IsKind(SyntaxKind.PreDecrementExpression)
            || expression.IsKind(SyntaxKind.PostIncrementExpression)
            || expression.IsKind(SyntaxKind.PostDecrementExpression),
        _ => false,
    };

    private static bool IsDiscard(ExpressionSyntax target) => target is IdentifierNameSyntax { Identifier.ValueText: "_" };
}
