# Project record

## Objective

Plan a .NET Framework 4.x to .NET 8 migration project by project: dependency order, package compatibility, API blockers and test gates. The planner reads csproj, packages.config and sources, and reports findings for System.Web, WCF server APIs, packages without a known equivalent, Entity Framework 6 without a decision, GAC, COM or native dependencies, and project cycles.

## Scope

- In scope: the public API documented in [README.md](../README.md), which is documented and tested: `Net8Planner.Plan`, `Report`, `Cli.Run`, `Text.Normalize` and their models.
- Out of scope: anything that needs dependencies or I/O without an accepted ADR.

## Timeline

| Date | Event |
|---|---|
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric | Value |
|---|---|
| Tokens (input / output) | 1017528 / 247825 |
| Hours (human) | pending measurement |
| Cost (USD) | 1.8145 |

## Factory run sk085 (measured from API usage)

| Date (UTC) | Phase | Model | Batch | Input | Output | Cache write | Cache read | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4965 | 128000 | 6009 | 0 | 0.6570 |
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4965 | 82242 | 0 | 6009 | 0.4165 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | no | 8 | 959 | 11715 | 69728 | 0.0459 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | no | 10 | 2400 | 11686 | 84413 | 0.0617 |
| 2026-12-03 | fix-3 | claude-sonnet-5-5 | no | 6 | 938 | 11585 | 50331 | 0.0434 |
| 2026-12-03 | audit | claude-sonnet-5-5 | no | 12 | 7326 | 47328 | 165856 | 0.2082 |
| 2026-12-03 | fix-4 | claude-sonnet-5-5 | no | 26 | 16269 | 60501 | 592437 | 0.3732 |
| 2026-12-03 | docs | claude-haiku-5-5 | no | 38762 | 9691 | 0 | 0 | 0.0087 |

Total: $1.8145. Prices: Anthropic list prices. Providers serve the current version of each model id, so the date tells which version answered; versions, launch stages and price sources per line are in the factory's model register (docs/MODELS.md).
