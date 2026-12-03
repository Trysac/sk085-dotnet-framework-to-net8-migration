using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Trysac.DotnetFrameworkToNet8Migration;

/// <summary>Renders a <see cref="PlanResult"/> as JSON or Markdown, byte-identical for equal input.</summary>
public static class Report
{
    /// <summary>Renders the plan as indented JSON with LF line endings.</summary>
    /// <param name="result">The plan.</param>
    /// <returns>The JSON text ending with a newline.</returns>
    public static string ToJson(PlanResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            w.WriteStartObject();
            w.WriteString("tool", "net8-migrate");
            w.WriteStartArray("projects");
            foreach (var p in result.Projects)
            {
                w.WriteStartObject();
                w.WriteNumber("order", p.Order);
                w.WriteString("name", p.Name);
                w.WriteString("file", p.File);
                w.WriteString("style", p.Style);
                w.WriteString("targetFramework", p.TargetFramework);
                w.WriteString("strategy", p.Strategy);
                w.WriteStartArray("dependsOn");
                foreach (var d in p.DependsOn)
                {
                    w.WriteStringValue(d);
                }

                w.WriteEndArray();
                w.WriteBoolean("inCycle", p.InCycle);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteStartArray("findings");
            foreach (var f in result.Findings)
            {
                w.WriteStartObject();
                w.WriteString("rule", f.Rule);
                w.WriteString("file", f.File);
                w.WriteNumber("line", f.Line);
                w.WriteString("message", f.Message);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    /// <summary>Renders the plan as Markdown with LF line endings.</summary>
    /// <param name="result">The plan.</param>
    /// <returns>The Markdown text.</returns>
    public static string ToMarkdown(PlanResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var sb = new StringBuilder();
        sb.Append("# .NET Framework to .NET 8 migration plan\n\n## Project order (leaf to root)\n\n");
        if (result.Projects.Count == 0)
        {
            sb.Append("No projects found.\n");
        }
        else
        {
            sb.Append("| # | Project | Style | Target | Strategy | Depends on |\n|---|---|---|---|---|---|\n");
            foreach (var p in result.Projects)
            {
                var deps = p.DependsOn.Count == 0 ? "-" : string.Join(", ", p.DependsOn);
                sb.Append("| ").Append(p.Order.ToString(CultureInfo.InvariantCulture))
                    .Append(" | ").Append(Cell(p.Name))
                    .Append(" | ").Append(p.Style)
                    .Append(" | ").Append(Cell(p.TargetFramework))
                    .Append(" | ").Append(p.Strategy)
                    .Append(" | ").Append(Cell(deps))
                    .Append(" |\n");
            }
        }

        sb.Append("\n## Findings\n\n");
        if (result.Findings.Count == 0)
        {
            sb.Append("No findings.\n");
        }
        else
        {
            foreach (var f in result.Findings)
            {
                sb.Append("- `").Append(f.Rule).Append("` `").Append(f.File).Append(':')
                    .Append(f.Line.ToString(CultureInfo.InvariantCulture)).Append("` ").Append(f.Message).Append('\n');
            }
        }

        return sb.ToString();
    }

    private static string Cell(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);
}
