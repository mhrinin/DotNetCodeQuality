using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace DotNetCodeQuality.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DuplicateCodeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "DCQ0002";

    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Do not duplicate blocks of code",
        "{0} lines duplicated from {1}:{2}; move the shared code to one place",
        "Maintainability",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: false,
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    private const int DefaultMinimumTokens = 100;
    private const int MinimumLines = 10;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var files = new ConcurrentBag<FileTokens>();
            var identifierCodes = new IdentifierCodes();
            start.RegisterSyntaxTreeAction(c => files.Add(ReadTokens(c.Tree, identifierCodes, c.CancellationToken)));
            start.RegisterCompilationEndAction(c => ReportDuplicates(c, files));
        });
    }

    private static FileTokens ReadTokens(SyntaxTree tree, IdentifierCodes identifierCodes, CancellationToken cancellationToken)
    {
        var tokens = tree.GetRoot(cancellationToken)
            .DescendantTokens(node => node is not UsingDirectiveSyntax)
            .Where(token => !token.IsKind(SyntaxKind.EndOfFileToken))
            .ToList();
        var codes = tokens.Select(token => CodeOf(token, identifierCodes)).ToArray();
        return new FileTokens(tree, codes, tokens.Select(token => token.Span).ToArray());
    }

    private static int CodeOf(SyntaxToken token, IdentifierCodes identifierCodes) =>
        token.IsKind(SyntaxKind.IdentifierToken) ? identifierCodes.CodeOf(token.ValueText) : token.RawKind;

    private static void ReportDuplicates(CompilationAnalysisContext context, IEnumerable<FileTokens> files)
    {
        var options = context.Options.AnalyzerConfigOptionsProvider.GlobalOptions;
        var ordered = files.OrderBy(file => file.Tree.FilePath, StringComparer.Ordinal).ToList();
        foreach (var duplicate in DuplicateFinder.Find(ordered.ConvertAll(file => file.Codes), MinimumTokens(options)))
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            var copy = LocationOf(ordered, duplicate.Copy, duplicate.Length);
            var copyLines = copy.GetLineSpan();
            var lines = copyLines.EndLinePosition.Line - copyLines.StartLinePosition.Line + 1;
            if (lines < MinimumLines)
            {
                continue;
            }

            var original = LocationOf(ordered, duplicate.Original, duplicate.Length);
            var originalLine = original.GetLineSpan().StartLinePosition.Line + 1;
            context.ReportDiagnostic(Diagnostic.Create(Rule, copy, new[] { original }, lines, DisplayPath(original.SourceTree!.FilePath, options), originalLine));
        }
    }

    private static int MinimumTokens(AnalyzerConfigOptions options) =>
        options.TryGetValue("build_property.DotNetCodeQualityMinDuplicateTokens", out var value) && int.TryParse(value, out var tokens) && tokens > 0
            ? tokens
            : DefaultMinimumTokens;

    private static Location LocationOf(List<FileTokens> files, DuplicateFinder.Position position, int length)
    {
        var file = files[position.Sequence];
        var span = TextSpan.FromBounds(file.Spans[position.Start].Start, file.Spans[position.Start + length - 1].End);
        return file.Tree.GetLocation(span);
    }

    private static string DisplayPath(string path, AnalyzerConfigOptions options) =>
        options.TryGetValue("build_property.ProjectDir", out var projectDirectory)
            && projectDirectory.Length > 0
            && path.StartsWith(projectDirectory, StringComparison.OrdinalIgnoreCase)
            ? path.Substring(projectDirectory.Length).Replace('\\', '/')
            : Path.GetFileName(path);

    private sealed class IdentifierCodes
    {
        private readonly ConcurrentDictionary<string, int> _codes = new(StringComparer.Ordinal);
        private int _lastCode = ushort.MaxValue;

        public int CodeOf(string identifier) => _codes.GetOrAdd(identifier, _ => Interlocked.Increment(ref _lastCode));
    }

    private sealed class FileTokens(SyntaxTree tree, int[] codes, TextSpan[] spans)
    {
        public SyntaxTree Tree { get; } = tree;

        public int[] Codes { get; } = codes;

        public TextSpan[] Spans { get; } = spans;
    }
}
