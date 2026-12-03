using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Trysac.DotnetFrameworkToNet8Migration.Tests;

/// <summary>Rule, ordering and limit tests of the planner; samples are inert data written to temporary folders.</summary>
public class PlannerTests
{
    private static Finding[] Of(PlanResult result, string rule) => result.Findings.Where(f => f.Rule == rule).ToArray();

    [Theory]
    [InlineData("System.Web", 1)]
    [InlineData("System.Web.Mvc, Version=5.2.7.0, Culture=neutral", 1)]
    [InlineData("System.Webhook", 0)]
    [InlineData("System.Data", 0)]
    public void SystemWebReference(string include, int want)
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy("    <Reference Include=\"" + include + "\" />\n"));
        var result = Net8Planner.Plan(tree.Root);
        var found = Of(result, "SK085-R01");
        Assert.Equal(want, found.Length);
        if (want == 1)
        {
            Assert.Equal("App/App.csproj", found[0].File);
            Assert.Equal(7, found[0].Line);
        }
    }

    [Fact]
    public void SystemWebUsingInSourceIsReportedOncePerFile()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy());
        tree.Add("App/A.cs", "using System;\nusing System.Web.Mvc;\nusing System.Web;\n");
        var found = Of(Net8Planner.Plan(tree.Root), "SK085-R01");
        var one = Assert.Single(found);
        Assert.Equal("App/A.cs", one.File);
        Assert.Equal(2, one.Line);
    }

    [Fact]
    public void NeighbourNamespaceIsNotSystemWeb()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy());
        tree.Add("App/A.cs", "using System.Webhooks;\n// using System.Web;\n");
        Assert.Empty(Net8Planner.Plan(tree.Root).Findings);
    }

    [Fact]
    public void GlobalAsaxIsReported()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy());
        tree.Add("App/Global.asax", "<%@ Application Language=\"C#\" %>\n");
        var one = Assert.Single(Net8Planner.Plan(tree.Root).Findings);
        Assert.Equal("SK085-R01", one.Rule);
        Assert.Equal("App/Global.asax", one.File);
        Assert.Equal(1, one.Line);
    }

    [Theory]
    [InlineData("[ServiceContract]\npublic interface IFoo { }\n", 1)]
    [InlineData("[ServiceContractAttribute]\npublic interface IFoo { }\n", 1)]
    [InlineData("var host = new ServiceHost(typeof(Foo));\n", 1)]
    [InlineData("// ServiceHost is only mentioned in a comment\npublic class IServiceContractor { }\n", 0)]
    public void WcfServer(string source, int want)
    {
        using var tree = new TempTree();
        tree.Add("Svc/Svc.csproj", Fx.Legacy());
        tree.Add("Svc/Foo.cs", source);
        Assert.Equal(want, Of(Net8Planner.Plan(tree.Root), "SK085-R02").Length);
    }

    [Theory]
    [InlineData("Contoso.Legacy.Widgets", 1)]
    [InlineData("WebGrease", 1)]
    [InlineData("Newtonsoft.Json", 0)]
    [InlineData("newtonsoft.JSON", 0)]
    public void PackagesWithoutEquivalent(string id, int want)
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy());
        tree.Add("App/packages.config", Fx.Pkgs(id));
        var found = Of(Net8Planner.Plan(tree.Root), "SK085-R03");
        Assert.Equal(want, found.Length);
        if (want == 1)
        {
            Assert.Equal("App/packages.config", found[0].File);
            Assert.Equal(2, found[0].Line);
            Assert.Contains(id, found[0].Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Ef6WithoutDecisionIsReported()
    {
        using var tree = new TempTree();
        tree.Add("Data/Data.csproj", Fx.Legacy());
        tree.Add("Data/packages.config", Fx.Pkgs("EntityFramework"));
        var one = Assert.Single(Net8Planner.Plan(tree.Root).Findings);
        Assert.Equal("SK085-R04", one.Rule);
        Assert.Equal("Data/packages.config", one.File);
    }

    [Fact]
    public void Ef6UsingAndPackageReferenceAreEvidence()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy());
        tree.Add("A/Ctx.cs", "using System.Data.Entity;\n");
        tree.Add("B/B.csproj", Fx.Sdk("net48", "    <PackageReference Include=\"EntityFramework\" Version=\"6.4.4\" />\n"));
        var found = Of(Net8Planner.Plan(tree.Root), "SK085-R04");
        Assert.Equal(2, found.Length);
        Assert.Equal("A/Ctx.cs", found[0].File);
        Assert.Equal("B/B.csproj", found[1].File);
        Assert.Equal(6, found[1].Line);
    }

    [Fact]
    public void Ef6DecisionMarkersSilenceTheRule()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy("    <!-- net8-migrate: ef-decision -->\n"));
        tree.Add("A/packages.config", Fx.Pkgs("EntityFramework"));
        tree.Add("B/B.csproj", Fx.Legacy());
        tree.Add("B/Ctx.cs", "// net8-migrate: ef-decision\nusing System.Data.Entity;\n");
        tree.Add("C/C.csproj", Fx.Legacy());
        tree.Add("C/packages.config", Fx.Pkgs("EntityFramework", "Microsoft.EntityFrameworkCore"));
        tree.Add("D/D.csproj", Fx.Sdk("net48", "    <PackageReference Include=\"EntityFramework\" Version=\"6.4.4\" />\n    <PackageReference Include=\"Microsoft.EntityFrameworkCore\" Version=\"8.0.0\" />\n"));
        Assert.Empty(Net8Planner.Plan(tree.Root).Findings);
    }

    [Fact]
    public void ComGacAndNativeDependenciesAreReported()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy("    <COMReference Include=\"Excel\" />\n"));
        tree.Add("B/B.csproj", Fx.Legacy("    <Reference Include=\"Foo\"><HintPath>C:\\Windows\\Microsoft.NET\\assembly\\GAC_MSIL\\Foo.dll</HintPath></Reference>\n"));
        tree.Add("C/C.csproj", Fx.Legacy());
        tree.Add("C/N.cs", "class N\n{\n    [DllImport(\"user32.dll\")] static extern int F();\n}\n");
        tree.Add("D/D.csproj", Fx.Legacy());
        tree.Add("D/I.cs", "[ComImport]\ninterface I { }\n");
        var found = Of(Net8Planner.Plan(tree.Root), "SK085-R05");
        Assert.Equal(["A/A.csproj", "B/B.csproj", "C/N.cs", "D/I.cs"], found.Select(f => f.File).ToArray());
        Assert.Equal(3, found[2].Line);
    }

    [Fact]
    public void PackagesFolderReferenceIsNotGac()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy("    <Reference Include=\"Foo\"><HintPath>..\\packages\\Foo.1.0\\lib\\Foo.dll</HintPath></Reference>\n"));
        Assert.Empty(Net8Planner.Plan(tree.Root).Findings);
    }

    [Fact]
    public void CycleBetweenTwoProjectsIsReportedOnce()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy(Fx.Ref("..\\B\\B.csproj")));
        tree.Add("B/B.csproj", Fx.Legacy(Fx.Ref("..\\A\\A.csproj")));
        tree.Add("C/C.csproj", Fx.Legacy(Fx.Ref("..\\A\\A.csproj")));
        var result = Net8Planner.Plan(tree.Root);
        var one = Assert.Single(result.Findings);
        Assert.Equal("SK085-R06", one.Rule);
        Assert.Equal("A/A.csproj", one.File);
        Assert.Equal(7, one.Line);
        Assert.Contains("A, B", one.Message, StringComparison.Ordinal);
        Assert.Equal([true, true, false], result.Projects.Select(p => p.InCycle).ToArray());
        Assert.Equal(["A", "B", "C"], result.Projects.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void SelfReferenceIsACycleAndAChainIsNot()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy(Fx.Ref("A.csproj")));
        var self = Net8Planner.Plan(tree.Root);
        Assert.Single(Of(self, "SK085-R06"));

        using var chain = new TempTree();
        chain.Add("A/A.csproj", Fx.Legacy(Fx.Ref("..\\B\\B.csproj")));
        chain.Add("B/B.csproj", Fx.Legacy());
        Assert.Empty(Net8Planner.Plan(chain.Root).Findings);
    }

    [Fact]
    public void SolutionAlreadyOnNet8HasNoFindings()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Sdk());
        tree.Add("App/A.cs", "using System.Web;\n[ServiceContract]\ninterface I { }\n");
        tree.Add("App/Global.asax", "x\n");
        tree.Add("App/packages.config", Fx.Pkgs("Contoso.Legacy.Widgets"));
        tree.Add("Lib/Lib.csproj", Fx.Sdk("netstandard2.0"));
        var result = Net8Planner.Plan(tree.Root);
        Assert.Empty(result.Findings);
        Assert.All(result.Projects, p => Assert.Equal("none", p.Strategy));
    }

    [Fact]
    public void Net6ProjectIsStillAMigrationTarget()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Sdk("net6.0"));
        tree.Add("App/A.cs", "using System.Web;\n");
        var result = Net8Planner.Plan(tree.Root);
        Assert.Single(Of(result, "SK085-R01"));
        Assert.NotEqual("none", result.Projects[0].Strategy);
    }

    [Theory]
    [InlineData("/* using System.Web; */\nclass A { }\n", 0)]
    [InlineData("class A { string s = \"System.Web\"; string v = @\"[ServiceContract]\"; }\n", 0)]
    [InlineData("class A { object o = System.Web.HttpContext.Current; }\n", 1)]
    [InlineData("class A { System.ServiceModel.ServiceHost h; }\n", 1)]
    [InlineData("using System.ServiceModel;\n", 1)]
    [InlineData("/*\n[DllImport(\"x\")]\n*/\nclass A { }\n", 0)]
    public void CommentsAndStringsAreNotCode(string source, int want)
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy());
        tree.Add("App/A.cs", source);
        Assert.Equal(want, Net8Planner.Plan(tree.Root).Findings.Count);
    }

    [Fact]
    public void MultiTargetWithFrameworkMonikerIsStillScanned()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFrameworks>net48;net8.0</TargetFrameworks>\n  </PropertyGroup>\n</Project>\n");
        tree.Add("App/A.cs", "using System.Web;\n");
        var result = Net8Planner.Plan(tree.Root);
        Assert.Single(Of(result, "SK085-R01"));
        Assert.Equal("net48;net8.0", result.Projects[0].TargetFramework);
    }

    [Fact]
    public void ThreeProjectsAreOrderedLeafToRootFromSolutionAndFolder()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy(Fx.Ref("..\\Lib\\Lib.csproj")));
        tree.Add("Lib/Lib.csproj", Fx.Legacy(Fx.Ref("..\\Core\\Core.csproj")));
        tree.Add("Core/Core.csproj", Fx.Legacy());
        var guid = "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = ";
        tree.Add(
            "All.sln",
            "Microsoft Visual Studio Solution File, Format Version 12.00\n"
            + guid + "\"App\", \"App\\App.csproj\", \"{11111111-1111-1111-1111-111111111111}\"\nEndProject\n"
            + guid + "\"Items\", \"Items\", \"{22222222-2222-2222-2222-222222222222}\"\nEndProject\n"
            + guid + "\"Gone\", \"Gone\\Gone.csproj\", \"{33333333-3333-3333-3333-333333333333}\"\nEndProject\n"
            + guid + "\"Lib\", \"Lib\\Lib.csproj\", \"{44444444-4444-4444-4444-444444444444}\"\nEndProject\n"
            + guid + "\"Core\", \"Core\\Core.csproj\", \"{55555555-5555-5555-5555-555555555555}\"\nEndProject\n");
        foreach (var target in new[] { tree.Root, Path.Combine(tree.Root, "All.sln") })
        {
            var result = Net8Planner.Plan(target);
            Assert.Equal(["Core", "Lib", "App"], result.Projects.Select(p => p.Name).ToArray());
            Assert.Equal([1, 2, 3], result.Projects.Select(p => p.Order).ToArray());
            Assert.Equal(["Lib"], result.Projects[2].DependsOn.ToArray());
            Assert.Empty(result.Findings);
        }
    }

    [Fact]
    public void SingleProjectFileIsAccepted()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", Fx.Legacy());
        var result = Net8Planner.Plan(Path.Combine(tree.Root, "App", "App.csproj"));
        var one = Assert.Single(result.Projects);
        Assert.Equal("net472", one.TargetFramework);
        Assert.Equal("legacy", one.Style);
    }

    [Fact]
    public void StrategiesFollowTheBlockers()
    {
        using var tree = new TempTree();
        tree.Add("Host/Host.csproj", Fx.Legacy(string.Empty, "Exe"));
        tree.Add("Web/Web.csproj", Fx.Legacy());
        tree.Add("Web/Global.asax", "x\n");
        tree.Add("Blocked/Blocked.csproj", Fx.Legacy("    <Reference Include=\"System.Web\" />\n"));
        tree.Add("Plain/Plain.csproj", Fx.Legacy());
        tree.Add("Done/Done.csproj", Fx.Sdk());
        var map = Net8Planner.Plan(tree.Root).Projects.ToDictionary(p => p.Name, p => p);
        Assert.Equal("port-direct", map["Host"].Strategy);
        Assert.Equal("port-direct", map["Web"].Strategy);
        Assert.Equal("multi-target", map["Blocked"].Strategy);
        Assert.Equal("retarget-netstandard2.0", map["Plain"].Strategy);
        Assert.Equal("none", map["Done"].Strategy);
        Assert.Equal("sdk", map["Done"].Style);
        Assert.Equal("net8.0", map["Done"].TargetFramework);
    }

    [Fact]
    public void ProjectWithoutFrameworkIsUnknownAndLegacy()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", "<Project />\n");
        var one = Assert.Single(Net8Planner.Plan(tree.Root).Projects);
        Assert.Equal("unknown", one.TargetFramework);
        Assert.Equal("retarget-netstandard2.0", one.Strategy);
    }

    [Fact]
    public void BuildOutputFoldersAreSkippedAndNestedProjectsOwnTheirFiles()
    {
        using var tree = new TempTree();
        tree.Add("Outer/Outer.csproj", Fx.Legacy());
        tree.Add("Outer/obj/Gen.cs", "using System.Web;\n");
        tree.Add("Outer/Inner/Inner.csproj", Fx.Legacy());
        tree.Add("Outer/Inner/a.cs", "using System.Web;\n");
        var result = Net8Planner.Plan(tree.Root);
        var one = Assert.Single(result.Findings);
        Assert.Equal("Outer/Inner/a.cs", one.File);
        var map = result.Projects.ToDictionary(p => p.Name, p => p.Strategy);
        Assert.Equal("retarget-netstandard2.0", map["Outer"]);
        Assert.Equal("multi-target", map["Inner"]);
    }

    [Fact]
    public void EmptyFolderHasNoProjects()
    {
        using var tree = new TempTree();
        var result = Net8Planner.Plan(tree.Root);
        Assert.Empty(result.Projects);
        Assert.Contains("No projects found.", Report.ToMarkdown(result), StringComparison.Ordinal);
    }

    [Fact]
    public void OutputIsByteIdenticalAcrossRuns()
    {
        using var tree = new TempTree();
        tree.Add("A/A.csproj", Fx.Legacy(Fx.Ref("..\\B\\B.csproj") + "    <Reference Include=\"System.Web\" />\n"));
        tree.Add("B/B.csproj", Fx.Legacy(Fx.Ref("..\\A\\A.csproj")));
        tree.Add("B/packages.config", Fx.Pkgs("Contoso.Legacy.Widgets", "EntityFramework"));
        var first = Net8Planner.Plan(tree.Root);
        var second = Net8Planner.Plan(tree.Root);
        Assert.Equal(Report.ToJson(first), Report.ToJson(second));
        Assert.Equal(Report.ToMarkdown(first), Report.ToMarkdown(second));
    }

    [Fact]
    public void JsonAndMarkdownCarryTheDocumentedFields()
    {
        using var tree = new TempTree();
        tree.Add("Core/Core.csproj", Fx.Legacy());
        tree.Add("Web/Web.csproj", Fx.Legacy(Fx.Ref("..\\Core\\Core.csproj") + "    <Reference Include=\"System.Web\" />\n"));
        var result = Net8Planner.Plan(tree.Root);
        using var doc = JsonDocument.Parse(Report.ToJson(result));
        var root = doc.RootElement;
        Assert.Equal("net8-migrate", root.GetProperty("tool").GetString());
        var projects = root.GetProperty("projects");
        Assert.Equal("Core", projects[0].GetProperty("name").GetString());
        Assert.Equal("Core", projects[1].GetProperty("dependsOn")[0].GetString());
        var finding = root.GetProperty("findings")[0];
        Assert.Equal("SK085-R01", finding.GetProperty("rule").GetString());
        Assert.Equal(8, finding.GetProperty("line").GetInt32());
        var md = Report.ToMarkdown(result);
        Assert.Contains("| 1 | Core | legacy | net472 | retarget-netstandard2.0 | - |", md, StringComparison.Ordinal);
        Assert.Contains("- `SK085-R01` `Web/Web.csproj:8` System.Web reference has no replacement plan", md, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkdownEscapesPipesInCells()
    {
        var plan = new ProjectPlan(1, "A|B", "a.csproj", "legacy", "net472", "none", [], false);
        var md = Report.ToMarkdown(new PlanResult([plan], []));
        Assert.Contains("A\\|B", md, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportsRejectNull()
    {
        Assert.Throws<ArgumentNullException>(() => Report.ToJson(null!));
        Assert.Throws<ArgumentNullException>(() => Report.ToMarkdown(null!));
        Assert.Throws<ArgumentNullException>(() => Net8Planner.Plan(null!));
    }

    [Fact]
    public void MissingAndUnsupportedPathsAreRejected()
    {
        using var tree = new TempTree();
        tree.Add("notes.txt", "x");
        var missing = Assert.Throws<MigrationException>(() => Net8Planner.Plan(Path.Combine(tree.Root, "nope")));
        Assert.Equal("path_not_found", missing.Code);
        var unsupported = Assert.Throws<MigrationException>(() => Net8Planner.Plan(Path.Combine(tree.Root, "notes.txt")));
        Assert.Equal("unsupported_path", unsupported.Code);
    }

    [Fact]
    public void OversizedFilesAreRejected()
    {
        using var tree = new TempTree();
        tree.Add("App/App.csproj", new string(' ', 2_000_001));
        var error = Assert.Throws<MigrationException>(() => Net8Planner.Plan(tree.Root));
        Assert.Equal("file_too_large", error.Code);
    }

    [Fact]
    public void DeepNestingIsRejected()
    {
        using var tree = new TempTree();
        tree.Add(string.Join('/', Enumerable.Repeat("d", 34)) + "/x.cs", "class X { }\n");
        var error = Assert.Throws<MigrationException>(() => Net8Planner.Plan(tree.Root));
        Assert.Equal("too_deep", error.Code);
    }

    [Fact]
    public void TooManyProjectsAreRejected()
    {
        using var tree = new TempTree();
        for (var i = 0; i <= Net8Planner.MaxProjects; i++)
        {
            tree.Add("P" + i.ToString(CultureInfo.InvariantCulture) + ".csproj", "<Project />");
        }

        var error = Assert.Throws<MigrationException>(() => Net8Planner.Plan(tree.Root));
        Assert.Equal("too_many_projects", error.Code);
    }

    [Fact]
    public void ExceptionKeepsCodeCauseAndCapsTheMessage()
    {
        var cause = new InvalidOperationException("cause");
        Assert.Equal(MigrationException.DefaultCode, new MigrationException().Code);
        Assert.Equal("m", new MigrationException("m").Message);
        Assert.Equal("c", new MigrationException("c", "m").Code);
        Assert.Same(cause, new MigrationException("m", cause).InnerException);
        Assert.Equal(200, new MigrationException("c", new string('x', 500)).Message.Length);
    }
}
