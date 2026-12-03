# Plan the migration with text heuristics and a testable CLI entry point

Status: accepted (generated, pending human review)

## Context

The tool must plan a .NET Framework to .NET 8 migration deterministically, without network, without compiling or running the analysed code. Fixture files with .csproj or .sln types cannot be committed by the generator, and no console project can be added to the build.

## Decision

Read .sln, .csproj, packages.config, Global.asax and .cs files as text with time-limited generated regular expressions, build the project graph, order it leaf to root with a deterministic Kahn pass (ties by project path) and find cycles by reachability. Rules R01 to R06 are separate checks that emit findings sorted by file, line and rule. The CLI is the pure function Cli.Run(args, stdout, stderr), so it is testable without a process. Tests write inert sample projects to temporary folders. Size, depth and count limits raise the coded MigrationException.

## Consequences

Output is byte-identical across runs and needs no tooling beyond the .NET SDK. Detection is heuristic: comments are only skipped when a line starts with //, multi-line elements are not read, and the package table is small local data. A console host project must be added by a human to expose the command as an executable.
