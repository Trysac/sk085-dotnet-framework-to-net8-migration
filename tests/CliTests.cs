using Xunit;

namespace Trysac.DotnetFrameworkToNet8Migration.Tests;

/// <summary>End-to-end tests of the command line front end on inert sample folders.</summary>
public class CliTests
{
    private static (int Code, string Out, string Err) Run(params string[] args)
    {
        using var o = new StringWriter();
        using var e = new StringWriter();
        var code = Cli.Run(args, o, e);
        return (code, o.ToString(), e.ToString());
    }

    [Fact]
    public void FindingsGiveExitOneInJsonAndMarkdown()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy("    <Reference Include=\"System.Web\" />\n"));
        var json = Run("plan", tree.Root, "--format", "json");
        Assert.Equal(1, json.Code);
        Assert.Contains("\"rule\": \"SK085-R01\"", json.Out, StringComparison.Ordinal);
        var md = Run("plan", tree.Root, "--format=md");
        Assert.Equal(1, md.Code);
        Assert.Contains("## Findings", md.Out, StringComparison.Ordinal);
        var byDefault = Run("plan", tree.Root);
        Assert.Equal(md.Out, byDefault.Out);
    }

    [Fact]
    public void CleanSolutionGivesExitZero()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Sdk());
        var result = Run("plan", tree.Root, "--format", "md");
        Assert.Equal(0, result.Code);
        Assert.Contains("No findings.", result.Out, StringComparison.Ordinal);
        Assert.Equal(string.Empty, result.Err);
    }

    [Fact]
    public void EveryRuleHasAPositiveAndANegativeEndToEndCase()
    {
        using var dirty = new TempTree();
        dirty.Add("A/A.csproj", Fx.Legacy(Fx.Ref("..\\B\\B.csproj") + "    <Reference Include=\"System.Web\" />\n    <COMReference Include=\"Excel\" />\n"));
        dirty.Add("A/S.cs", "[ServiceContract]\ninterface I { }\n");
        dirty.Add("A/packages.config", Fx.Pkgs("Contoso.Legacy.Widgets", "EntityFramework"));
        dirty.Add("B/B.csproj", Fx.Legacy(Fx.Ref("..\\A\\A.csproj")));
        var found = Run("plan", dirty.Root, "--format", "json");
        Assert.Equal(1, found.Code);
        foreach (var rule in new[] { "R01", "R02", "R03", "R04", "R05", "R06" })
        {
            Assert.Contains("SK085-" + rule, found.Out, StringComparison.Ordinal);
        }

        using var clean = new TempTree();
        clean.Add("A/A.csproj", Fx.Legacy());
        clean.Add("A/packages.config", Fx.Pkgs("Newtonsoft.Json"));
        var none = Run("plan", clean.Root, "--format", "json");
        Assert.Equal(0, none.Code);
        Assert.DoesNotContain("SK085-", none.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void OutputIsIdenticalAcrossTwoRuns()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy("    <Reference Include=\"System.Web\" />\n"));
        Assert.Equal(Run("plan", tree.Root, "--format", "json"), Run("plan", tree.Root, "--format", "json"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("scan x")]
    [InlineData("plan")]
    [InlineData("plan x --format yaml")]
    [InlineData("plan x --format")]
    [InlineData("plan x --bogus")]
    [InlineData("plan x y")]
    public void UsageErrorsGiveExitTwo(string line)
    {
        var args = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var result = Run(args);
        Assert.Equal(2, result.Code);
        Assert.StartsWith("usage error:", result.Err, StringComparison.Ordinal);
        Assert.Equal(string.Empty, result.Out);
    }

    [Fact]
    public void MissingPathGivesExitTwoWithCode()
    {
        using var tree = new TempTree();
        var result = Run("plan", Path.Combine(tree.Root, "nope"));
        Assert.Equal(2, result.Code);
        Assert.Contains("[path_not_found]", result.Err, StringComparison.Ordinal);
    }

    [Fact]
    public void HelpPrintsUsageAndExitsZero()
    {
        var result = Run("--help");
        Assert.Equal(0, result.Code);
        Assert.Contains("usage: net8-migrate plan", result.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => Cli.Run(null!, TextWriter.Null, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], null!, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], TextWriter.Null, null!));
    }
}
