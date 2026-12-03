# Usage

## Command

```
net8-migrate plan <path> [--format json|md]
```

- `<path>`: a folder (every `.csproj` below it), a `.sln` file (the projects it lists) or one `.csproj`.
- `--format json|md` (also `--format=json`): output format, `md` by default.
- `--help`: prints the usage and exits with 0.

The command line is implemented by `Cli.Run(string[] args, TextWriter stdout, TextWriter stderr)` and
returns the exit code, so a console host only forwards `args` and `Console.Out`/`Console.Error`.

## Output

Projects are listed from leaf to root (dependencies first, ties by project path). Projects that are in or
behind a reference cycle come last. Each project has a style (`legacy` or `sdk`), its target framework
and a strategy:

| Strategy | Meaning |
|---|---|
| `none` | already on netstandard2.x or net5.0 and later |
| `retarget-netstandard2.0` | library without blockers |
| `multi-target` | library with R01, R02 or R05 blockers: keep net48 and add net8.0 behind abstractions |
| `port-direct` | executable or web host (Exe, WinExe or Global.asax) |

Findings are sorted by file, line, rule and message. Projects already on a modern target are not scanned
for R01 to R05. Output is byte-identical for the same input.

## Limits

One file is at most 2,000,000 bytes, folders nest at most 32 levels, at most 2000 projects and 50000
relevant files. A limit raises `MigrationException` with a stable code and the CLI exits with 2.

## Exit codes

- `0` no findings
- `1` findings
- `2` usage error, missing path or a limit hit
