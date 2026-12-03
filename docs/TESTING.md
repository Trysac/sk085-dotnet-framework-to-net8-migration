# Testing

## Running

```sh
dotnet test tests/Library.Tests.csproj
```

The test project references `src/Library.csproj`. No CI workflow is part of this repository; the tests are run locally.

## Policy

- Tests exercise the public API: `Net8Planner.Plan`, `Cli.Run` and the report output. They assert return values, exit codes, emitted rules, lines and messages.
- Samples are inert data. The tests write small sample projects and source files to temporary folders at run time. They never execute them.
- Output determinism is tested: two runs over the same input must produce identical JSON.
- No network access and no wall-clock dependence are required by the tests.
- No coverage threshold is enforced by a script in this repository. coverlet collects coverage when the tests run.

## Tiers

A single tier. All tests run locally with `dotnet test`.

## Layout

Tests live in `tests/` in the namespace `Trysac.DotnetFrameworkToNet8Migration.Tests`:

- `tests/PlannerTests.cs`: rule tests for SK085-R01, R02, R03 and R04, including `System.Web` references and usings, `Global.asax`, WCF server markers, packages without an equivalent, EF6 evidence and EF6 decision markers. Each test uses temporary sample folders.
- `tests/CliTests.cs`: exit codes 0, 1 and 2; `--format json`, `--format=md` and the default format; usage errors; missing path; `--help`; null argument checks; repeated-run determinism.
- `tests/AcceptanceLiteralTests.cs`: checks that README contains the sections `## Install`, `## Usage` and `## Exit codes` within 71 lines, and that `docs/usage.md` and `docs/rules.md` exist and mention `--format`.

`tests/Library.Tests.csproj` copies `fixtures/**` next to the test assembly. The helper types `TempTree` and `Fx` create the sample inputs.