# Migration checklist (Lite)

## Order

- [ ] Projects ordered leaf to root (`order-projects.sh`).
- [ ] No reference cycle (SK085-R06); if there is one, extract the shared code first.

## Blockers per project

- [ ] SK085-R01: `System.Web` and `Global.asax` have a replacement (ASP.NET Core middleware and startup).
- [ ] SK085-R02: WCF server has a decision (CoreWCF or gRPC).
- [ ] SK085-R03: every `packages.config` package supports .NET 8 or has a replacement.
- [ ] SK085-R04: Entity Framework 6 has a recorded decision (EF Core or stay on EF6).
- [ ] SK085-R05: GAC, COM and native assemblies have a plan.

## Strategy per project

- Library without blockers: retarget to netstandard2.0.
- Library with blockers: multi-target net48 and net8.0 behind abstractions.
- Executable or web host: port directly, last.

## Gates per phase

- [ ] Characterization tests green before the step.
- [ ] Same tests green after the step.
- [ ] Rollback: the previous commit still builds and passes.
