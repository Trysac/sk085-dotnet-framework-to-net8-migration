---
name: dotnet-framework-to-net8-migration
description: "Plan a .NET Framework 4.x to .NET 8 migration project by project: dependency order, package compatibility, API blockers and test gates. Reads csproj, packages.config and sources. Use when planning a .NET Framework 4.x solution's move to .NET 8."
metadata:
  version: "1.0.0"
---

# .NET Framework to .NET 8 migration plan (Lite)

## When to use

- "Migrate this solution to .NET 8", "which project do I migrate first?".
- `.csproj` files with `<TargetFrameworkVersion>v4.` or a `packages.config`.
- Code that uses `System.Web`, `Global.asax`, `ServiceModel` or `app.config`.

Use it on your own code only. It reads text and never compiles or runs the solution.

## When NOT to use

- Code already on modern .NET: use dotnet-modern.
- EF6 to EF Core migration files after the port: use ef-core-migrations-review.
- Known vulnerabilities in NuGet packages: use jvm-dotnet-deps-review and a vulnerability scanner.
- Rewriting a large application incrementally behind facades: use strangler-refactor-plan.
- Performing the port: the skill plans order, blockers and gates; it does not convert projects.

## Agent flow

1. Run `sh scripts/order-projects.sh <solution-dir>`: it prints the leaf-to-root order and a
   `SK085-R06` line when projects reference each other in a cycle.
2. Run `sh scripts/scan-blockers.sh <solution-dir>`: it prints `file:line: RULE message` for
   `SK085-R01` (System.Web, Global.asax), `SK085-R02` (WCF server) and `SK085-R05` (GAC, COM, native).
3. Walk `references/checklist.md` for packages (R03) and Entity Framework 6 (R04) by hand.
4. Pick a strategy per project: retarget to netstandard2.0, multi-target, or port directly.
5. Propose characterization tests before each step.
6. Write the plan by phases with an exit criterion and a rollback for each phase.

Both scripts exit 0 with no findings, 1 with findings and 2 on a usage error.
