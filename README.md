# DotNetCodeQuality

**Agentic Code Quality for .NET.**

One `PackageReference` that makes the build enforce code quality: analyzer defaults, style rules, a curated Sonar rule set with thresholds, banned APIs, dependency audit and project-type profiles. Warnings are errors by default.

## Why

Coding agents do not read your standards document. They run `dotnet build` and read the output. The only rules that reliably shape generated code are the ones that turn the build red, and the same rules keep human contributions consistent.

## Install

```xml
<!-- Directory.Build.props at the repository root -->
<Project>
  <ItemGroup>
    <PackageReference Include="DotNetCodeQuality" Version="1.0.0" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

Build. Fix what fails. For a large existing codebase, start with `<DotNetCodeQualityStrict>false</DotNetCodeQualityStrict>` to see the volume before enforcing.

## What you get

| Area | Content |
| --- | --- |
| Compiler defaults | `Nullable`, `ImplicitUsings`, `AnalysisLevel=latest`, `AnalysisMode=Recommended`, `EnforceCodeStyleInBuild`, documentation file (CS1591 silenced), deterministic builds on CI |
| Strict build | `TreatWarningsAsErrors`, NuGet vulnerability audit (NU1901-NU1904) as errors |
| Style | braces, expression-bodied members, switch and collection expressions, primary constructors, file-scoped namespaces, `var` when apparent, naming conventions, using hygiene, unused members and parameters |
| Analysis tuning | rules that fight real codebases are off: CA1716, CA1720, CA1816, CA1826, CA1848, CA1873 |
| Sonar | 37 SonarAnalyzer.CSharp rules, every other default rule off: size limits (complexity, method and file length, parameters, coupling, inheritance, nesting), dead code, structure, declarations, exceptions, async, logging and a few bug detectors |
| Banned APIs | `DateTime.Now`, `DateTimeOffset.Now`, `Task.Result`, `Task.Wait()`, `Thread.Sleep` |
| Profiles | `App` (default), `Test` (detected from Microsoft.NET.Test.Sdk, xunit, NUnit or MSTest; relaxes naming, constant arrays and parameter count), `Library` (adds `ConfigureAwait(false)`; opt in per project) |

## Properties

Set any of these in a `.csproj` or `Directory.Build.props`.

| Property | Default | Meaning |
| --- | --- | --- |
| `DotNetCodeQualityStrict` | `true` | warnings and audit findings as errors |
| `DotNetCodeQualityProfile` | `App`, or `Test` when detected | `App`, `Library` or `Test` |
| `DotNetCodeQualitySonar` | `true` | `false` removes the Sonar analyzer |
| `DotNetCodeQualitySonarLintXml` | generated | path to your own `SonarLint.xml`; replaces the threshold properties below |
| `DotNetCodeQualityMaxMethodLines` | `100` | S138, lines per method |
| `DotNetCodeQualityMaxParameters` | `10` | S107, parameters per method |
| `DotNetCodeQualityMaxCognitiveComplexity` | `15` | S3776, cognitive complexity per method |
| `DotNetCodeQualityMaxClassCoupling` | `20` | S1200, distinct types a class depends on |
| `DotNetCodeQualityMaxInheritanceDepth` | `5` | S110, depth of the class inheritance tree |
| `DotNetCodeQualityMaxFileLines` | `1000` | S104, lines of code per file |
| `DotNetCodeQualityMaxNestingDepth` | `3` | S134, nesting of control flow statements |
| `DotNetCodeQualityBannedSymbols` | `true` | include the starter `BannedSymbols.txt`; your own files are additive |
| `DotNetCodeQualityStyle` | `true` | include the style rules |
| `DotNetCodeQualityBlankLines` | `false` | DCQ0001: blank lines around block statements, local functions and groups of declarations and assignments |

Every standard MSBuild property the package sets is guarded, so a value in your project wins. The exception is `TreatWarningsAsErrors`; control it through `DotNetCodeQualityStrict`. Audit settings take effect from the second restore onwards.

## Overriding rules

The rules ship as `.globalconfig` files: `Analysis`, `Style` and `Sonar` at `global_level = 100`, the profile file at `101` so its keys win over the base files. All of them sit above the SDK defaults and below your `.editorconfig`, so any rule can be adjusted per repository or per folder. Your own `.globalconfig` needs a `global_level` above 101.

```ini
[src/Data/Migrations/*.cs]
generated_code = true

[src/Web/Features/Seeding/*.cs]
dotnet_diagnostic.S3776.severity = none
```

## License

MIT
