namespace Trysac.DotnetFrameworkToNet8Migration;

/// <summary>Local package table (data only, never executed): package id to the .NET 8 path.</summary>
internal static class PackageTable
{
    private const string NoEquivalent = "none";

    private static readonly Dictionary<string, string> Entries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Newtonsoft.Json"] = "keep (netstandard2.0)",
        ["log4net"] = "keep (netstandard2.0)",
        ["NLog"] = "keep (netstandard2.0)",
        ["Serilog"] = "keep (netstandard2.0)",
        ["Dapper"] = "keep (netstandard2.0)",
        ["AutoMapper"] = "keep (netstandard2.0)",
        ["Autofac"] = "keep (netstandard2.0)",
        ["Castle.Core"] = "keep (netstandard2.0)",
        ["Moq"] = "keep (netstandard2.0)",
        ["NUnit"] = "keep (netstandard2.0)",
        ["xunit"] = "keep (netstandard2.0)",
        ["RestSharp"] = "keep (netstandard2.0)",
        ["CsvHelper"] = "keep (netstandard2.0)",
        ["Polly"] = "keep (netstandard2.0)",
        ["Ninject"] = "keep (netstandard2.0)",
        ["Microsoft.Owin"] = "ASP.NET Core middleware",
        ["Microsoft.Owin.Host.SystemWeb"] = "ASP.NET Core hosting",
        ["System.Data.SQLite"] = "Microsoft.Data.Sqlite",
        ["System.Data.SQLite.Core"] = "Microsoft.Data.Sqlite",
        ["EPPlus"] = "keep (netstandard2.0, check license)",
        ["Swashbuckle"] = "Swashbuckle.AspNetCore",
        ["Unity"] = "Microsoft.Extensions.DependencyInjection",
        ["EntityFramework"] = "Microsoft.EntityFrameworkCore",
        ["Microsoft.EntityFrameworkCore"] = "keep (net8.0)",
        ["Microsoft.AspNet.Mvc"] = "ASP.NET Core MVC",
        ["Microsoft.AspNet.WebApi.Core"] = "ASP.NET Core controllers",
        ["Microsoft.AspNet.WebApi.Client"] = "System.Net.Http.Json",
        ["Microsoft.AspNet.Razor"] = "ASP.NET Core Razor",
        ["System.ValueTuple"] = "built in",
        ["Microsoft.Net.Http"] = "built in",
        ["Microsoft.Bcl.Async"] = "built in",
        ["Microsoft.Bcl.Build"] = "built in",
        ["Microsoft.Web.Infrastructure"] = NoEquivalent,
        ["Microsoft.AspNet.Web.Optimization"] = NoEquivalent,
        ["Microsoft.AspNet.FriendlyUrls"] = NoEquivalent,
        ["Microsoft.AspNet.ScriptManager.MSAjax"] = NoEquivalent,
        ["WebGrease"] = NoEquivalent,
        ["Antlr"] = NoEquivalent,
    };

    /// <summary>True when the id is in the table with a real replacement or a keep decision.</summary>
    internal static bool HasEquivalent(string id) =>
        Entries.TryGetValue(id, out var replacement)
        && !string.Equals(replacement, NoEquivalent, StringComparison.Ordinal);
}
