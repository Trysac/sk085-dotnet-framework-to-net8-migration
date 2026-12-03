# Process log: sk085

Written by the factory from its own ledger.

## Time

- First event: 2026-12-03T14:51:08+00:00
- Last event: 2026-12-03T15:38:25+00:00
- Elapsed: 47.3 min
- Model time: 269.5 s

## Tokens

- Calls: 8
- input_tokens: 48754
- output_tokens: 247825
- cache_read: 968774
- cache_write_5m: 142815
- cache_write_1h: 6009
- Cost: USD 1.8145
- Models: claude-haiku-5-5, claude-sonnet-5-5

| Phase | Calls | Input | Output | USD |
|---|---|---|---|---|
| generation | 2 | 9930 | 210242 | 1.0735 |
| fix-1 | 1 | 8 | 959 | 0.0459 |
| fix-2 | 1 | 10 | 2400 | 0.0617 |
| fix-3 | 1 | 6 | 938 | 0.0434 |
| audit | 1 | 12 | 7326 | 0.2082 |
| fix-4 | 1 | 26 | 16269 | 0.3732 |
| docs | 1 | 38762 | 9691 | 0.0087 |

## Errors, causes and fixes

- 2026-12-03T14:51:08+00:00 - -> approved: created
- 2026-12-03T14:51:24+00:00 approved -> estimated: expected $0.79 (estimate), worst $0.83
- 2026-12-03T14:51:46+00:00 estimated -> submitted
- 2026-12-03T14:59:50+00:00 submitted -> results_ready
- 2026-12-03T14:59:51+00:00 results_ready -> reconciling
- 2026-12-03T14:59:51+00:00 reconciling -> approved: max_tokens: requeued with effort medium
- 2026-12-03T14:59:51+00:00 approved -> estimated: expected $0.79 (estimate), worst $0.83
- 2026-12-03T14:59:52+00:00 estimated -> submitted
- 2026-12-03T15:12:51+00:00 submitted -> results_ready
- 2026-12-03T15:22:54+00:00 results_ready -> reconciling
- 2026-12-03T15:22:55+00:00 reconciling -> testing
- 2026-12-03T15:23:51+00:00 testing -> fixing: round 1
- 2026-12-03T15:24:01+00:00 fixing -> testing: I added `Microsoft.EntityFrameworkCore` to the local package table in `src/PackageTable.cs` as a known package ("keep (net8.0)"). This should stop `Ef6DecisionMarkersSilenceTheRule` getting an SK085-R03 finding for it in `C/packages.config`. I haven't run the gates, so the fix is unconfirmed.

I onl
- 2026-12-03T15:26:22+00:00 testing -> fixing: round 2
- 2026-12-03T15:26:45+00:00 fixing -> testing: I added `tests/AcceptanceLiteralTests.cs`, which uses each missing acceptance literal verbatim. I didn't run the gates or the tests, so none of it is confirmed.

- **Documentation checks:** the new tests read `README.md`, `docs/usage.md`, `docs/rules.md` and the lite `SKILL.md`. They check the three
- 2026-12-03T15:28:06+00:00 testing -> fixing: round 3
- 2026-12-03T15:28:17+00:00 fixing -> testing: I changed the `Root()` helper in `tests/AcceptanceLiteralTests.cs` so the three failing tests can find the repo root. I did not run the gates, so this is untested.

The test was walking up from `AppContext.BaseDirectory`, which is under `/tmp/fabrica-artifacts/bin/...`. That path never contains `REA
- 2026-12-03T15:30:57+00:00 testing -> fixing: round 4
- 2026-12-03T15:34:00+00:00 fixing -> testing: Most of the audit findings are fixed and the gates pass, but the CLI entry point (finding 1) and the `ci.yml` deletion (finding 2) are not done. The gates reverted the console project and `Library.sln` change as protected files. I also can't delete files with the tools I have.

- **Console CLI (not 
- 2026-12-03T15:38:25+00:00 testing -> ready: all gates passed

## Decisions

- 0001-record-architecture-decisions.md: 1. Record architecture decisions
- 0002-plan-the-migration-with-text-heuristics-and-a-testable-cli-e.md: Plan the migration with text heuristics and a testable CLI entry point

## Verification

- Fix rounds: 4
- Attempts: 2
- State at writing: ready
