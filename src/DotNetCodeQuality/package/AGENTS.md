# DotNetCodeQuality: notes for coding agents

This package adds analyzer rules to every C# project that references it. Warnings are errors by default, so a rule violation fails `dotnet build`. It adds nothing to the compiled output.

## Working in a repository that uses it

1. Run `dotnet build` after each change. The output names the rule, the file, the line and usually the fix.
2. Fix the code. Split a long method, remove the duplicate, await the task.
3. If a rule is wrong for a file, tell the user and propose an `.editorconfig` entry for that file. Do not weaken the rule for the whole repository.

## Common failures

| Rule | Meaning | Fix |
| --- | --- | --- |
| S3776, S138, S134 | method too complex, too long or too deeply nested | extract methods, return early |
| S107, S1200 | too many parameters or dependencies | group related values, split the class |
| S104 | file too long | split it by responsibility |
| S1144, S1481, S1172, IDE0051, IDE0059, IDE0060 | unused code | delete it |
| S4144, S1871, DCQ0002 | duplicated code | move it to one shared place |
| RS0030 | banned API | use the replacement named in the message |
| IDE0005, IDE0011, IDE0161 | style | `dotnet format` fixes most style rules |
| DCQ0001 | missing blank line | `dotnet format analyzers --diagnostics DCQ0001 --severity warn` |
| NU1901-NU1904 | vulnerable package | update the package |

## Settings

Set these MSBuild properties in a `.csproj` or `Directory.Build.props`:

| Property | Default | Meaning |
| --- | --- | --- |
| `DotNetCodeQualityStrict` | `true` | `false` reports violations as warnings |
| `DotNetCodeQualityProfile` | detected | `App`, `Library` or `Test` |
| `DotNetCodeQualityDuplication` | `false` | `true` turns on DCQ0002, duplicated blocks |
| `DotNetCodeQualityBlankLines` | `false` | `true` turns on DCQ0001, blank lines between statement groups |

The README in this package lists every property, including the size limits. Severity for one rule and folder goes in `.editorconfig`:

```ini
[src/Data/Migrations/*.cs]
dotnet_diagnostic.S138.severity = none
```
