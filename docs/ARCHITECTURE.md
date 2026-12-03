# Architecture

## Purpose

`Trysac.DotnetFrameworkToNet8Migration` is a small .NET library with no dependencies beyond the base class library. It plans a .NET Framework 4.x to .NET 8 migration project by project: dependency order, package compatibility, API blockers and test gates. It reads csproj, packages.config and sources.

## Shape

```text
caller code --> namespace Trysac.DotnetFrameworkToNet8Migration (src/)
                    |
                    +-- Net8Planner.Plan(path): reads files under the path, builds the plan
                    +-- Report: pure rendering to JSON or Markdown
                    +-- Cli.Run(args, stdout, stderr): command front end, exit codes 0/1/2
                    +-- Text, models (Finding, ProjectPlan, PlanResult)
                    +-- internal: Patterns (compiled regexes), PackageTable (local data), Proj
```

- **Public API**: every `public` type and member of the assembly. `internal` types may change without notice.
- **I/O**: `Net8Planner.Plan` reads the file system (directories, `.sln`, `.csproj`, `packages.config` and `.cs` files as text). It does not execute, compile or fetch anything, and it reads no environment variables. `Cli.Run` writes only to the `TextWriter` instances it receives.
- **Errors**: invalid input throws `MigrationException` (with a stable `Code`), `BlankInputException` or `ArgumentNullException`. The library never exits the process.
- **Ordering**: projects are ordered leaf to root with a deterministic topological pass. Projects in a cycle are placed last and reported as R06.

## Decisions

No architecture decision records are present in this repository.
