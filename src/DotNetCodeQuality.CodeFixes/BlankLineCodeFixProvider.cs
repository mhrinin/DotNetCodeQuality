using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DotNetCodeQuality.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;

namespace DotNetCodeQuality.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(BlankLineCodeFixProvider))]
[Shared]
public sealed class BlankLineCodeFixProvider : CodeFixProvider
{
    private const string Title = "Add blank line";

    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(BlankLineAnalyzer.DiagnosticId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            context.RegisterCodeFix(
                CodeAction.Create(Title, cancellationToken => AddBlankLineAsync(context.Document, diagnostic, cancellationToken), Title),
                diagnostic);
        }

        return Task.CompletedTask;
    }

    private static async Task<Document> AddBlankLineAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var token = root.FindToken(diagnostic.Location.SourceSpan.Start);
        var endOfLine = token.GetPreviousToken().TrailingTrivia.LastOrDefault(trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
        if (endOfLine == default)
        {
            endOfLine = SyntaxFactory.LineFeed;
        }

        var fixedToken = token.WithLeadingTrivia(token.LeadingTrivia.Insert(0, endOfLine));
        return document.WithSyntaxRoot(root.ReplaceToken(token, fixedToken));
    }
}
