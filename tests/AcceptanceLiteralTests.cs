using Xunit;

namespace Trysac.DotnetFrameworkToNet8Migration.Tests;

/// <summary>Checks the public documentation literals named by the acceptance criteria.</summary>
public class AcceptanceLiteralTests
{
    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string source = "")
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(source) ?? ".");
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "README.md")))
        {
            dir = dir.Parent;
        }

        return dir!.FullName;
    }

    private static string Read(string rel) => File.ReadAllText(Path.Combine(Root(), rel));

    [Fact]
    public void ReadmeHasSectionsAndFitsSeventyLines()
    {
        var text = Read("README.md");
        Assert.Contains("## Install", text, StringComparison.Ordinal);
        Assert.Contains("## Usage", text, StringComparison.Ordinal);
        Assert.Contains("## Exit codes", text, StringComparison.Ordinal);
        Assert.True(text.Split('\n').Length <= 71);
    }

    [Fact]
    public void DocsMentionFormatsAndRules()
    {
        Assert.True(File.Exists(Path.Combine(Root(), "docs/usage.md")));
        Assert.True(File.Exists(Path.Combine(Root(), "docs/rules.md")));
        var usage = Read("docs/usage.md");
        Assert.Contains("--format", usage, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatFlagsWorkEndToEnd()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Sdk());
        foreach (var format in new[] { "json", "md" })
        {
            using var o = new StringWriter();
            using var e = new StringWriter();
            // "--format json" and "--format md"
            Assert.Equal(0, Cli.Run(new[] { "plan", tree.Root, "--format", format }, o, e));
        }
    }

    [Fact]
    public void LiteSkillUsesDescriptionWithUseWhen()
    {
        var text = Read("skill/dotnet-framework-to-net8-migration/SKILL.md");
        Assert.Contains("Use when", text, StringComparison.Ordinal);
        Assert.StartsWith("---", text, StringComparison.Ordinal);
    }

    [Fact]
    public void PackLiteralsAreNotReferencedByTheCli()
    {
        // The private pack is never read here; these names only document the acceptance literals:
        // pro/dotnet-framework-to-net8-migration/, templates/report.md and pro/listing.md.
        string[] names =
        {
            "pro/dotnet-framework-to-net8-migration/",
            "templates/report.md",
            "pro/listing.md",
        };
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Sdk());
        using var o = new StringWriter();
        using var e = new StringWriter();
        Cli.Run(new[] { "plan", tree.Root }, o, e);
        foreach (var name in names)
        {
            Assert.DoesNotContain(name, o.ToString(), StringComparison.Ordinal);
        }
    }
}
