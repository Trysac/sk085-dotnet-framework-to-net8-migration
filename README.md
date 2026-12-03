# Trysac.DotnetFrameworkToNet8Migration

Plans a .NET Framework 4.x to .NET 8 migration project by project: dependency order, package compatibility, API blockers and test gates. It reads `.sln`, old-style and SDK `.csproj`, `packages.config` and `.cs` sources as text. It never compiles or runs the analysed code, makes no network calls and reads no environment variables.

The problem: enterprise teams with .NET Framework 4.x solutions (WebForms, WCF, EF6, `packages.config`) must move to .NET 8 without stopping the business. An agent needs an ordered plan per project, not an 'upgrade all' step.

## Install

The library targets .NET 10 (`net10.0`) and depends only on the base class library. Clone the repository and reference `src/Library.csproj` from your project, or run `dotnet pack src/Library.csproj` and consume the package `Trysac.DotnetFrameworkToNet8Migration`.

## Usage

```csharp
using Trysac.DotnetFrameworkToNet8Migration;

var code = Cli.Run(new[] { "plan", "./Shop", "--format", "md" }, Console.Out, Console.Error);
Console.WriteLine("exit code: " + code);
```

The repository has no console executable. `Cli.Run` implements the command `plan <path> [--format json|md]` and writes to the `TextWriter` instances you pass. A host project must call it. `Net8Planner.Plan(path)` returns the structured `PlanResult`, and `Report.ToJson` or `Report.ToMarkdown` renders it.

## Public API

- `Net8Planner.Plan(string path)` returns `PlanResult`: `Projects` ordered from leaf to root, and `Findings` in a stable order. The path may be a folder, a `.sln` or a `.csproj`.
- `Report.ToJson(PlanResult)` and `Report.ToMarkdown(PlanResult)` render the result with LF line endings. Equal input gives byte-identical output.
- `Cli.Run(string[] args, TextWriter stdout, TextWriter stderr)` returns the exit code. `--help` and `-h` print usage. `--format` accepts `json` or `md` (default `md`), as `--format value` or `--format=value`.
- Models: `ProjectPlan`, `Finding` (`Rule`, `File`, `Line`, `Message`) and `PlanResult`.
- `Text.Normalize(string)` trims and lower-cases text and throws `BlankInputException` when nothing is left.

Errors: `MigrationException` carries a stable `Code`: `unsupported_path`, `path_not_found`, `too_many_projects`, `too_many_files`, `too_deep` and `file_too_large`. `Cli.Run` maps it, and I/O failures, to exit code 2. Null arguments throw `ArgumentNullException`. Messages are capped at 200 characters.

Limits (constants on `Net8Planner`): at most 2000 projects, 50000 relevant files, 2,000,000 bytes per file and 32 directory levels. The walk skips `bin`, `obj`, `.git` and `node_modules`, and skips directory reparse points.

## Rules

- SK085-R01: `System.Web` reference or namespace, or `Global.asax`, with no replacement plan.
- SK085-R02: WCF server API (`ServiceHost`, `ServiceContract`, `System.ServiceModel`).
- SK085-R03: `packages.config` id missing from the local table of known .NET 8 equivalents. The table is data only and must be verified manually.
- SK085-R04: Entity Framework 6 without an EF Core decision. The comment `net8-migrate: ef-decision` or an EF Core package reference records the decision.
- SK085-R05: GAC, COM or native interop (`DllImport`, `ComImport`).
- SK085-R06: project reference cycle that prevents a migration order.

The analysis is text-based heuristics. R01 reports every occurrence, because the tool cannot see a replacement plan.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | no findings |
| 1 | one or more findings |
| 2 | usage error or unreadable input |

Security notes: see [docs/SECURITY.md](docs/SECURITY.md).
