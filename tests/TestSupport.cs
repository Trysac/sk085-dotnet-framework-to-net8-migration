namespace Trysac.DotnetFrameworkToNet8Migration.Tests;

/// <summary>A temporary folder that holds inert sample projects (never built or executed).</summary>
internal sealed class TempTree : IDisposable
{
    public TempTree()
    {
        Root = Path.Combine(Path.GetTempPath(), "net8m-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public void Add(string rel, string content)
    {
        var full = Path.Combine(Root, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    public void Dispose()
    {
        Directory.Delete(Root, true);
    }
}

/// <summary>Builders of inert sample file contents.</summary>
internal static class Fx
{
    // The first item of Legacy is on line 7, the first item of Sdk on line 6.
    public static string Legacy(string items = "", string output = "Library") =>
        "<Project ToolsVersion=\"15.0\">\n  <PropertyGroup>\n    <OutputType>" + output + "</OutputType>\n    <TargetFrameworkVersion>v4.7.2</TargetFrameworkVersion>\n  </PropertyGroup>\n  <ItemGroup>\n" + items + "  </ItemGroup>\n</Project>\n";

    public static string Sdk(string tfm = "net8.0", string items = "") =>
        "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>" + tfm + "</TargetFramework>\n  </PropertyGroup>\n  <ItemGroup>\n" + items + "  </ItemGroup>\n</Project>\n";

    public static string Ref(string rel) => "    <ProjectReference Include=\"" + rel + "\" />\n";

    public static string Pkgs(params string[] ids) =>
        "<packages>\n" + string.Concat(ids.Select(i => "  <package id=\"" + i + "\" version=\"1.0.0\" targetFramework=\"net472\" />\n")) + "</packages>\n";
}
