# DotNetCodeQuality

[![NuGet](https://img.shields.io/nuget/v/DotNetCodeQuality?logo=nuget&label=NuGet)](https://www.nuget.org/packages/DotNetCodeQuality) [![CI](https://github.com/mhrinin/DotNetCodeQuality/actions/workflows/ci.yml/badge.svg)](https://github.com/mhrinin/DotNetCodeQuality/actions/workflows/ci.yml) [![.NET SDK 6, 8, 9, 10, 11](https://img.shields.io/badge/.NET%20SDK-6%20%7C%208%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download) [![License: MIT](https://img.shields.io/github/license/mhrinin/DotNetCodeQuality)](https://github.com/mhrinin/DotNetCodeQuality/blob/main/LICENSE)

**Agentic Code Quality for .NET.** One NuGet package that makes `dotnet build` reject low-quality C#, whether an AI coding agent or a person wrote it.

A default .NET project builds this method without a single warning. With DotNetCodeQuality, the build fails with the errors noted in the comments:

```csharp
public string Load(int id)
{
    // S1481: unused local variable
    // RS0030: use DateTime.UtcNow or TimeProvider.GetUtcNow()
    var requestedAt = DateTime.Now;
    try
    {
        // RS0030: await the task instead of blocking on Result
        return client.GetStringAsync(new Uri($"orders/{id}", UriKind.Relative)).Result;
    }
    // S108: empty block
    catch (HttpRequestException)
    {
    }

    return "";
}
```

## Purpose

DotNetCodeQuality turns coding standards into build errors.

Standards written in documentation or in agent instructions (`AGENTS.md`, `CLAUDE.md`) are followed only as far as the reader applies them. A developer can miss a rule, and an agent can break one that is in its context. Either way, the violation goes unnoticed until someone reviews the code.

Analyzers run during compilation. Every violation they detect is reported with its file, line and rule ID, and the build fails until the code is fixed or the rule is explicitly suppressed, which is visible in the diff.

**Good fit**

- Repositories where AI coding agents write or change code
- New .NET solutions that start with strict rules
- Teams that want one versioned rule set across repositories instead of copied `.editorconfig` files

**Out of scope**

- Architecture and layering rules, which belong in architecture tests
- F# and Visual Basic

## Install

Requires .NET SDK 6.0.100 or later. The package is a build-time dependency and adds nothing to the compiled output. One reference covers the whole repository.

Without central package management:

```xml
<!-- Directory.Build.props at the repository root -->
<Project>
  <ItemGroup>
    <PackageReference Include="DotNetCodeQuality" Version="1.4.1" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

With central package management, where a version in `Directory.Build.props` fails with NU1008:

```xml
<!-- Directory.Packages.props at the repository root -->
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <GlobalPackageReference Include="DotNetCodeQuality" Version="1.4.1" />
  </ItemGroup>
</Project>
```

**Check that it works.** Put `_ = System.DateTime.Now;` in any method and run `dotnet build`. The build must fail with RS0030. Remove the line again.

**Existing codebase.** Start with `<DotNetCodeQualityStrict>false</DotNetCodeQualityStrict>` in `Directory.Build.props`, which reports violations as warnings. Fix them or switch off single rules in `.editorconfig`, then remove the property.

**Instructions for agents.** A snippet for the repository's `AGENTS.md` or `CLAUDE.md`:

```markdown
This repository uses the DotNetCodeQuality package. Run `dotnet build` before finishing a task and fix every error it reports. Fix the code; do not suppress, disable or weaken a rule. If a rule is wrong for a case, say so and ask.
```

## What it adds

| Area | Content |
| --- | --- |
| Compiler defaults | `Nullable`, `ImplicitUsings`, `AnalysisLevel=latest`, `AnalysisMode=Recommended`, `EnforceCodeStyleInBuild`, documentation file (CS1591 silenced, CS1573 a warning that never fails the build), deterministic builds on CI |
| Strict build | `TreatWarningsAsErrors`, NuGet vulnerability audit (NU1901-NU1904) as errors |
| Style | braces, expression-bodied members, switch and collection expressions, primary constructors, file-scoped namespaces, `var` when apparent, naming conventions, using hygiene, unused members and parameters |
| Analysis tuning | rules that fight real codebases are off: CA1716, CA1720, CA1816, CA1826, CA1848, CA1873 |
| Sonar | 37 SonarAnalyzer.CSharp rules, every other default rule off: size limits (complexity, method and file length, parameters, coupling, inheritance, nesting), dead code, structure, declarations, exceptions, async, logging and a few bug detectors |
| Duplicate code | DCQ0002: blocks of 100 or more matching tokens over at least 10 lines, reported with the location of the first copy. Off by default, never applied to test projects. [Examples](https://github.com/mhrinin/DotNetCodeQuality/blob/main/docs/duplicate-code.md) |
| Banned APIs | `DateTime.Now`, `DateTimeOffset.Now`, `Task.Result`, `Task.Wait()`, `Thread.Sleep` |
| Profiles | `App` (default), `Test` (detected from Microsoft.NET.Test.Sdk, xunit, NUnit or MSTest; relaxes naming, constant arrays and parameter count), `Library` (adds `ConfigureAwait(false)`; opt in per project) |

## Properties

Set any of these in a `.csproj` or `Directory.Build.props`.

| Property | Default | Meaning |
| --- | --- | --- |
| `DotNetCodeQualityStrict` | `true` | warnings and audit findings as errors |
| `DotNetCodeQualityProfile` | `App`, or `Test` when detected | `App`, `Library` or `Test` |
| `DotNetCodeQualitySonar` | `true` | `false` removes the Sonar analyzer |
| `DotNetCodeQualitySonarLintXml` | generated | path to a custom `SonarLint.xml`; replaces the threshold properties below |
| `DotNetCodeQualityMaxMethodLines` | `100` | S138, lines per method |
| `DotNetCodeQualityMaxParameters` | `10` | S107, parameters per method |
| `DotNetCodeQualityMaxCognitiveComplexity` | `15` | S3776, cognitive complexity per method |
| `DotNetCodeQualityMaxClassCoupling` | `20` | S1200, distinct types a class depends on |
| `DotNetCodeQualityMaxInheritanceDepth` | `5` | S110, depth of the class inheritance tree |
| `DotNetCodeQualityMaxFileLines` | `1000` | S104, lines of code per file |
| `DotNetCodeQualityMaxNestingDepth` | `3` | S134, nesting of control flow statements |
| `DotNetCodeQualityBannedSymbols` | `true` | include the starter `BannedSymbols.txt`; the project's own files are additive |
| `DotNetCodeQualityStyle` | `true` | include the style rules |
| `DotNetCodeQualityBlankLines` | `false` | DCQ0001: blank lines around block statements, local functions and groups of declarations and assignments |
| `DotNetCodeQualityDuplication` | `false` | DCQ0002: blocks of code duplicated within a project |
| `DotNetCodeQualityMinDuplicateTokens` | `100` | DCQ0002, shortest duplicated block in tokens |

Every standard MSBuild property the package sets is guarded, so a value set in the project wins. The exception is `TreatWarningsAsErrors`; control it through `DotNetCodeQualityStrict`. Audit settings take effect from the second restore onwards.

## Overriding rules

The rules ship as `.globalconfig` files: `Analysis`, `Style` and `Sonar` at `global_level = 100`, the profile file at `101` so its keys win over the base files. All of them sit above the SDK defaults and below the repository's `.editorconfig`, so any rule can be adjusted per repository or per folder. A custom `.globalconfig` needs a `global_level` above 101.

```ini
[src/Data/Migrations/*.cs]
generated_code = true

[src/Web/Features/Seeding/*.cs]
dotnet_diagnostic.S3776.severity = none
```

## Duplicate code across projects

DCQ0002 runs inside the compiler, so it compares the files of one project. To find copies across projects, run [jscpd](https://github.com/kucherenko/jscpd) in CI:

```bash
npx jscpd@4 src --format csharp --min-tokens 100 --min-lines 10 --ignore "**/bin/**,**/obj/**" --exitCode 1
```

## License

MIT
