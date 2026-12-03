using System.Text.RegularExpressions;

namespace Trysac.DotnetFrameworkToNet8Migration;

/// <summary>Compiled patterns, all with a match timeout.</summary>
internal static partial class Patterns
{
    private const RegexOptions Opts = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    [GeneratedRegex(@"<ProjectReference\s+[^>]*Include\s*=\s*\x22([^\x22]+)\x22", Opts, 1000)]
    internal static partial Regex ProjectReference();

    [GeneratedRegex(@"<Reference\s+[^>]*Include\s*=\s*\x22([^\x22]+)\x22", Opts, 1000)]
    internal static partial Regex ReferenceInclude();

    [GeneratedRegex(@"^System\.Web(\.|,|\s|$)", Opts, 1000)]
    internal static partial Regex SystemWebName();

    [GeneratedRegex(@"<COMReference\b", Opts, 1000)]
    internal static partial Regex ComReference();

    [GeneratedRegex(@"<HintPath>[^<]*(GAC_|[\\/]GAC[\\/]|Microsoft\.NET[\\/]assembly)", Opts, 1000)]
    internal static partial Regex GacHint();

    [GeneratedRegex(@"<TargetFramework>\s*([^<\s]+)\s*</TargetFramework>", Opts, 1000)]
    internal static partial Regex TargetFramework();

    [GeneratedRegex(@"<TargetFrameworks>\s*([^<]+)</TargetFrameworks>", Opts, 1000)]
    internal static partial Regex TargetFrameworks();

    [GeneratedRegex(@"<TargetFrameworkVersion>\s*v?([0-9.]+)\s*</TargetFrameworkVersion>", Opts, 1000)]
    internal static partial Regex LegacyVersion();

    [GeneratedRegex(@"<PackageReference\s+[^>]*Include\s*=\s*\x22([^\x22]+)\x22", Opts, 1000)]
    internal static partial Regex PackageReference();

    [GeneratedRegex(@"<OutputType>\s*(\w+)\s*</OutputType>", Opts, 1000)]
    internal static partial Regex OutputType();

    [GeneratedRegex(@"<Project\s+[^>]*Sdk\s*=", Opts, 1000)]
    internal static partial Regex SdkProject();

    [GeneratedRegex(@"<package\s+[^>]*\bid\s*=\s*\x22([^\x22]+)\x22", Opts, 1000)]
    internal static partial Regex PackageId();

    [GeneratedRegex(@"^\s*Project\(\x22\{[^}]+\}\x22\)\s*=\s*\x22[^\x22]*\x22\s*,\s*\x22([^\x22]+)\x22", Opts, 1000)]
    internal static partial Regex SlnProject();

    [GeneratedRegex(@"(?<![\w.])System\.Web\b", Opts, 1000)]
    internal static partial Regex WebUsing();

    [GeneratedRegex(@"\b(ServiceHost|ServiceContract(Attribute)?)\b|(?<![\w.])System\.ServiceModel\b", Opts, 1000)]
    internal static partial Regex WcfServer();

    [GeneratedRegex(@"\b(DllImport|ComImport)\b", Opts, 1000)]
    internal static partial Regex NativeInterop();

    [GeneratedRegex(@"^\s*using\s+System\.Data\.Entity\b", Opts, 1000)]
    internal static partial Regex Ef6Using();

    [GeneratedRegex(@"net8-migrate:\s*ef-decision", Opts, 1000)]
    internal static partial Regex EfDecision();

    [GeneratedRegex(@"^(netstandard2\.[01]|net(8|9|[1-9][0-9])\.[0-9]+(-[a-z0-9.]+)?)$", Opts, 1000)]
    internal static partial Regex ModernTfm();
}
