using DotNetCodeQuality.Analyzers;
using DotNetCodeQuality.CodeFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace DotNetCodeQuality.Tests;

public sealed class BlankLineAnalyzerTests
{
    private const string GroupReason = "Add a blank line between declarations or assignments and other statements";

    [Fact]
    public async Task DeclarationThenIf_ReportsBeforeIf()
    {
        await VerifyAsync(
            InMethod("""
                        var x = 1;
                        {|#0:if|} (x > 0)
                        {
                            Call();
                        }
                """),
            InMethod("""
                        var x = 1;

                        if (x > 0)
                        {
                            Call();
                        }
                """),
            Expected(0, Before("if")));
    }

    [Fact]
    public async Task CallThenForeach_ReportsBeforeForeach()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        {|#0:foreach|} (var item in items)
                        {
                            Call();
                        }
                """),
            InMethod("""
                        Call();

                        foreach (var item in items)
                        {
                            Call();
                        }
                """),
            Expected(0, Before("foreach")));
    }

    [Fact]
    public async Task ForThenCall_ReportsAfterFor()
    {
        await VerifyAsync(
            InMethod("""
                        for (var i = 0; i < 3; i++)
                        {
                            Call();
                        }
                        {|#0:Call|}();
                """),
            InMethod("""
                        for (var i = 0; i < 3; i++)
                        {
                            Call();
                        }

                        Call();
                """),
            Expected(0, After("for")));
    }

    [Fact]
    public async Task IfThenIf_ReportsBeforeSecondIf()
    {
        await VerifyAsync(
            InMethod("""
                        if (flag)
                        {
                            Call();
                        }
                        {|#0:if|} (!flag)
                        {
                            Call();
                        }
                """),
            InMethod("""
                        if (flag)
                        {
                            Call();
                        }

                        if (!flag)
                        {
                            Call();
                        }
                """),
            Expected(0, Before("if")));
    }

    [Fact]
    public async Task CallThenDeclaration_ReportsGroup()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        {|#0:var|} a = 1;
                """),
            InMethod("""
                        Call();

                        var a = 1;
                """),
            Expected(0, GroupReason));
    }

    [Fact]
    public async Task DeclarationThenCall_ReportsGroup()
    {
        await VerifyAsync(
            InMethod("""
                        var b = 2;
                        {|#0:Call|}();
                """),
            InMethod("""
                        var b = 2;

                        Call();
                """),
            Expected(0, GroupReason));
    }

    [Fact]
    public async Task DeclarationsAssignmentsAndIncrements_AreOneGroup()
    {
        await VerifyAsync(InMethod("""
                    var y = 2;
                    y += 1;
                    y++;
                    --y;
                    flag = y > 2;
            """));
    }

    [Fact]
    public async Task DeclarationThenDiscard_ReportsGroup()
    {
        await VerifyAsync(
            InMethod("""
                        var a = 1;
                        {|#0:_|} = Task.CompletedTask;
                """),
            InMethod("""
                        var a = 1;

                        _ = Task.CompletedTask;
                """),
            Expected(0, GroupReason));
    }

    [Fact]
    public async Task CallThenDiscard_IsOneGroup()
    {
        await VerifyAsync(InMethod("""
                    Call();
                    _ = Task.CompletedTask;
            """));
    }

    [Fact]
    public async Task StatementsOnOneLine_AreIgnored()
    {
        await VerifyAsync(InMethod("""
                    Call(); var a = 1; if (a > 0) { Call(); }
            """));
    }

    [Fact]
    public async Task IfElseThenCall_ReportsAfterIf()
    {
        await VerifyAsync(
            InMethod("""
                        if (flag)
                        {
                            Call();
                        }
                        else
                        {
                            Call();
                        }
                        {|#0:Call|}();
                """),
            InMethod("""
                        if (flag)
                        {
                            Call();
                        }
                        else
                        {
                            Call();
                        }

                        Call();
                """),
            Expected(0, After("if")));
    }

    [Fact]
    public async Task FirstStatementInBlock_NeedsNoBlankLine()
    {
        await VerifyAsync(InMethod("""
                    if (flag)
                    {
                        Call();
                    }
            """));
    }

    [Fact]
    public async Task ElseIf_NeedsNoBlankLine()
    {
        await VerifyAsync(InMethod("""
                    if (flag)
                    {
                        Call();
                    }
                    else if (items.Length > 0)
                    {
                        Call();
                    }
            """));
    }

    [Fact]
    public async Task CommentAboveIf_FixPutsBlankLineAboveComment()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        // check the flag
                        {|#0:if|} (flag)
                        {
                            Call();
                        }
                """),
            InMethod("""
                        Call();

                        // check the flag
                        if (flag)
                        {
                            Call();
                        }
                """),
            Expected(0, Before("if")));
    }

    [Fact]
    public async Task BlankLineOnlyBelowComment_IsReported()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        // check the flag

                        {|#0:if|} (flag)
                        {
                            Call();
                        }
                """),
            InMethod("""
                        Call();

                        // check the flag

                        if (flag)
                        {
                            Call();
                        }
                """),
            Expected(0, Before("if")));
    }

    [Fact]
    public async Task BlankLineInsideDisabledCode_DoesNotCount()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                #if NEVER

                #endif
                        {|#0:var|} a = 1;
                """),
            InMethod("""
                        Call();

                #if NEVER

                #endif
                        var a = 1;
                """),
            Expected(0, GroupReason));
    }

    [Fact]
    public async Task CrlfLineEndings_ArePreserved()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        {|#0:var|} a = 1;
                """).ReplaceLineEndings("\r\n"),
            InMethod("""
                        Call();

                        var a = 1;
                """).ReplaceLineEndings("\r\n"),
            Expected(0, GroupReason));
    }

    [Fact]
    public async Task LocalFunction_NeedsBlankLineBeforeAndAfter()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        {|#0:int|} Twice(int value) => value * 2;
                        {|#1:Call|}();
                """),
            InMethod("""
                        Call();

                        int Twice(int value) => value * 2;

                        Call();
                """),
            Expected(0, "Add a blank line before this local function"),
            Expected(1, "Add a blank line after the local function above"));
    }

    [Fact]
    public async Task BlankLinePresent_NoDiagnostic()
    {
        await VerifyAsync(InMethod("""
                    Call();

                    var a = 1;

                    if (a > 0)
                    {
                        Call();
                    }

                    Call();
            """));
    }

    [Fact]
    public async Task SwitchSection_IsChecked()
    {
        await VerifyAsync(
            InMethod("""
                        switch (items.Length)
                        {
                            case 0:
                                Call();
                                {|#0:flag|} = true;

                                break;
                        }
                """),
            InMethod("""
                        switch (items.Length)
                        {
                            case 0:
                                Call();

                                flag = true;

                                break;
                        }
                """),
            Expected(0, GroupReason));
    }

    [Fact]
    public async Task TopLevelStatements_AreChecked()
    {
        const string source = """
            System.Console.WriteLine();
            {|#0:if|} (args.Length > 0)
            {
                System.Console.WriteLine();
            }

            """;
        const string fixedSource = """
            System.Console.WriteLine();

            if (args.Length > 0)
            {
                System.Console.WriteLine();
            }

            """;

        await VerifyAsync(source, fixedSource, OutputKind.ConsoleApplication, Expected(0, Before("if")));
    }

    [Fact]
    public async Task FixAll_InsertsEveryMissingBlankLine()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        {|#0:var|} a = 1;
                        {|#1:if|} (a > 0)
                        {
                            Call();
                        }
                        {|#2:Call|}();
                """),
            InMethod("""
                        Call();

                        var a = 1;

                        if (a > 0)
                        {
                            Call();
                        }

                        Call();
                """),
            Expected(0, GroupReason),
            Expected(1, Before("if")),
            Expected(2, After("if")));
    }

    [Theory]
    [InlineData("while", " (flag) { Call(); }", "while")]
    [InlineData("do", " { Call(); } while (flag);", "do")]
    [InlineData("switch", " (items.Length) { default: break; }", "switch")]
    [InlineData("try", " { Call(); } finally { Call(); }", "try")]
    [InlineData("using", " (Open()) { Call(); }", "using")]
    [InlineData("await", " using (resource) { Call(); }", "using")]
    [InlineData("lock", " (items) { Call(); }", "lock")]
    [InlineData("await", " foreach (var value in values) { Call(); }", "foreach")]
    [InlineData("foreach", " (var (left, right) in pairs) { Call(); }", "foreach")]
    public async Task BlockStatement_NeedsBlankLineBeforeAndAfter(string firstToken, string rest, string keyword)
    {
        await VerifyAsync(
            InMethod("        Call();\n        {|#0:" + firstToken + "|}" + rest + "\n        {|#1:Call|}();"),
            InMethod("        Call();\n\n        " + firstToken + rest + "\n\n        Call();"),
            Expected(0, Before(keyword)),
            Expected(1, After(keyword)));
    }

    [Fact]
    public async Task UsingDeclaration_BelongsToAssignmentGroup()
    {
        await VerifyAsync(
            InMethod("""
                        Call();
                        {|#0:using|} var stream = Open();
                """),
            InMethod("""
                        Call();

                        using var stream = Open();
                """),
            Expected(0, GroupReason));
    }

    private static string Before(string keyword) => $"Add a blank line before this '{keyword}' statement";

    private static string After(string keyword) => $"Add a blank line after the '{keyword}' statement above";

    private static DiagnosticResult Expected(int markup, string reason) =>
        new DiagnosticResult(BlankLineAnalyzer.Rule).WithLocation(markup).WithArguments(reason);

    private static string InMethod(string body) => $$"""
        using System;
        using System.Collections.Generic;
        using System.IO;
        using System.Threading.Tasks;

        class C
        {
            async Task M(int[] items, bool flag, IAsyncDisposable resource, IAsyncEnumerable<int> values, (int, int)[] pairs)
            {
        {{body}}
            }

            void Call() { }

            Stream Open() => Stream.Null;
        }

        """;

    private static Task VerifyAsync(string source, string? fixedSource = null, params DiagnosticResult[] expected) =>
        VerifyAsync(source, fixedSource, OutputKind.DynamicallyLinkedLibrary, expected);

    private static async Task VerifyAsync(string source, string? fixedSource, OutputKind outputKind, params DiagnosticResult[] expected)
    {
        var test = new CSharpCodeFixTest<BlankLineAnalyzer, BlankLineCodeFixProvider, DefaultVerifier>
        {
            TestCode = source,
            FixedCode = fixedSource ?? source,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net80,
        };
        test.TestState.OutputKind = outputKind;
        test.ExpectedDiagnostics.AddRange(expected);

        await test.RunAsync(TestContext.Current.CancellationToken);
    }
}
