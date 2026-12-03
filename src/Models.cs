namespace Trysac.DotnetFrameworkToNet8Migration;

/// <summary>One migration finding.</summary>
/// <param name="Rule">Rule id, for example SK085-R01.</param>
/// <param name="File">Path of the file relative to the scanned root, with forward slashes.</param>
/// <param name="Line">One-based line number.</param>
/// <param name="Message">Human readable explanation.</param>
public sealed record Finding(string Rule, string File, int Line, string Message);

/// <summary>One project of the plan.</summary>
/// <param name="Order">One-based position in the leaf-to-root migration order.</param>
/// <param name="Name">Project name.</param>
/// <param name="File">Project file path relative to the scanned root.</param>
/// <param name="Style">Either legacy or sdk.</param>
/// <param name="TargetFramework">Target framework monikers joined by semicolons, or unknown.</param>
/// <param name="Strategy">none, retarget-netstandard2.0, multi-target or port-direct.</param>
/// <param name="DependsOn">Names of the projects it references.</param>
/// <param name="InCycle">True when the project is part of a reference cycle.</param>
public sealed record ProjectPlan(
    int Order,
    string Name,
    string File,
    string Style,
    string TargetFramework,
    string Strategy,
    IReadOnlyList<string> DependsOn,
    bool InCycle);

/// <summary>The result of a scan: ordered projects and findings.</summary>
/// <param name="Projects">Projects from leaf to root.</param>
/// <param name="Findings">Findings in a stable order.</param>
public sealed record PlanResult(IReadOnlyList<ProjectPlan> Projects, IReadOnlyList<Finding> Findings);
