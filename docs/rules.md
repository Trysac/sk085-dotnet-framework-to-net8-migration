# Rules

All rules are heuristics over text; none executes or compiles the code.

## SK085-R01

**What:** a reference to the `System.Web` assembly (also `System.Web.Mvc` and similar) in a `.csproj`, a
`using System.Web...;` in a `.cs` file (first one per file), or a `Global.asax` file.
**Why:** ASP.NET Core has no `System.Web`; HttpContext, modules, handlers and startup change.
**Fix:** plan the replacement with ASP.NET Core middleware, `Program.cs` and minimal hosting.
**Caveat:** every occurrence is reported because the tool cannot see a replacement plan.

## SK085-R02

**What:** a `ServiceHost` or `ServiceContract` token in code (the first per file, comments skipped).
**Why:** WCF server is not part of .NET 8.
**Fix:** move to CoreWCF or to gRPC or HTTP APIs.
**Caveat:** a WCF client that shares a contract interface also matches.

## SK085-R03

**What:** a package id in `packages.config` that is missing from the local table or marked as having no
equivalent.
**Why:** such a package may not support .NET 8.
**Fix:** find a replacement package or isolate the code.
**Caveat:** the table is small local data; NuGet is never queried, so an unknown package may still work.
The finding means "not in the local table, verify manually", not "known to be incompatible"; expect false
positives for packages the table does not list.

## SK085-R04

**What:** Entity Framework 6 (`EntityFramework` package or `using System.Data.Entity`) with no decision.
**Why:** EF6 on .NET 8 has limits; the choice between EF Core and staying on EF6 shapes the plan.
**Fix:** decide, then add the comment `net8-migrate: ef-decision` in a `.cs` or `.csproj` file of the
project, or reference a `Microsoft.EntityFrameworkCore` package.
**Caveat:** the marker records a decision, it does not verify it.

## SK085-R05

**What:** a `COMReference`, a reference with a GAC hint path, or `DllImport` and `ComImport` in code.
**Why:** the GAC does not exist on .NET 8; COM and native assemblies need a platform plan.
**Fix:** ship the assembly as a package, replace it or isolate it behind an interface.
**Caveat:** a `DllImport` of a cross-platform native library also matches.

## SK085-R06

**What:** projects that reference each other in a cycle (including a self reference).
**Why:** no leaf-to-root order exists.
**Fix:** extract the shared code to a new project and break the cycle.
**Caveat:** only `ProjectReference` entries on one line are read.
