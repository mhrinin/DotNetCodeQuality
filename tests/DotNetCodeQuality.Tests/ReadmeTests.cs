using System.Text.RegularExpressions;
using DotNetCodeQuality.Tests.Harness;

namespace DotNetCodeQuality.Tests;

[Collection(nameof(PackageCollection))]
public sealed class ReadmeTests(PackageFixture fixture)
{
    private const string ViolatingProgram = """
        namespace Sample;

        public static class Program
        {
            public static void Main() => System.Console.WriteLine(System.DateTime.Now);
        }
        """;

    [Theory]
    [InlineData("Directory.Build.props")]
    [InlineData("Directory.Packages.props")]
    public async Task InstallSnippet_EnforcesTheRules(string fileName)
    {
        var result = await new ProjectBuilder(fixture)
            .WithPackageInstalledBy(fileName, InstallSnippet(fileName))
            .WithSource("Program.cs", ViolatingProgram)
            .BuildAsync();

        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal(["RS0030"], result.Diagnostics.Select(d => d.Id));
    }

    private string InstallSnippet(string fileName)
    {
        var readme = File.ReadAllText(Path.Combine(fixture.RepositoryRoot, "README.md"));
        var snippet = Regex.Match(readme, $"```xml\\s+<!-- {Regex.Escape(fileName)}[^\n]*-->\\s+(.*?)```", RegexOptions.Singleline);
        Assert.True(snippet.Success, $"README.md has no install snippet for {fileName}");
        return Regex.Replace(snippet.Groups[1].Value, "Version=\"[^\"]+\"", $"Version=\"{PackageFixture.PackageVersion}\"");
    }
}
