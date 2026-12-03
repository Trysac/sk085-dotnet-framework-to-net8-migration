namespace Trysac.DotnetFrameworkToNet8Migration;

/// <summary>Command line front end of the planner: <c>net8-migrate plan &lt;path&gt; [--format json|md]</c>.</summary>
public static class Cli
{
    /// <summary>Exit code when there are no findings.</summary>
    public const int ExitOk = 0;

    /// <summary>Exit code when there are findings.</summary>
    public const int ExitFindings = 1;

    /// <summary>Exit code on a usage error or an unreadable input.</summary>
    public const int ExitUsage = 2;

    private const string UsageText =
        "usage: net8-migrate plan <path> [--format json|md]\n"
        + "  <path>    a folder, a .sln or a .csproj file\n"
        + "  --format  md (default) or json\n"
        + "exit codes: 0 no findings, 1 findings, 2 usage error\n";

    /// <summary>Runs the command line.</summary>
    /// <param name="args">Arguments without the program name.</param>
    /// <param name="stdout">Receives the report.</param>
    /// <param name="stderr">Receives usage and error messages.</param>
    /// <returns>The exit code: 0, 1 or 2.</returns>
    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);
        if (args.Length == 0)
        {
            return Usage(stderr, "missing command");
        }

        if (args[0] is "--help" or "-h")
        {
            stdout.Write(UsageText);
            return ExitOk;
        }

        if (args[0] != "plan")
        {
            return Usage(stderr, "unknown command");
        }

        string? path = null;
        var format = "md";
        for (var i = 1; i < args.Length; i++)
        {
            var a = args[i];
            if (a == "--format")
            {
                if (i + 1 >= args.Length)
                {
                    return Usage(stderr, "--format needs a value");
                }

                format = args[++i];
            }
            else if (a.StartsWith("--format=", StringComparison.Ordinal))
            {
                format = a["--format=".Length..];
            }
            else if (a.StartsWith('-'))
            {
                return Usage(stderr, "unknown option");
            }
            else if (path is null)
            {
                path = a;
            }
            else
            {
                return Usage(stderr, "unexpected argument");
            }
        }

        if (path is null)
        {
            return Usage(stderr, "missing path");
        }

        if (format != "json" && format != "md")
        {
            return Usage(stderr, "unsupported format, use json or md");
        }

        try
        {
            var result = Net8Planner.Plan(path);
            stdout.Write(format == "json" ? Report.ToJson(result) : Report.ToMarkdown(result));
            return result.Findings.Count == 0 ? ExitOk : ExitFindings;
        }
        catch (MigrationException ex)
        {
            stderr.WriteLine("error [" + ex.Code + "]: " + ex.Message);
            return ExitUsage;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            stderr.WriteLine("error [io_error]: cannot read the input");
            return ExitUsage;
        }
    }

    private static int Usage(TextWriter stderr, string message)
    {
        stderr.WriteLine("usage error: " + message);
        stderr.Write(UsageText);
        return ExitUsage;
    }
}
