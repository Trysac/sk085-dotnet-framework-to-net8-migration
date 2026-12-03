# Stack

## Used

| Tool | Why |
|---|---|
| .NET 10 (`net10.0`) with C# and nullable reference types | Target of the library, as recorded in `src/packages.lock.json` and `tests/packages.lock.json`. |
| .NET base class library | The only runtime dependency. Used for file access, regular expressions and JSON writing (`Utf8JsonWriter`). |
| `GeneratedRegex` source generators | Compiled regular expressions with a match timeout of 1000 ms, in `src/Patterns.cs`. |
| MSBuild (`Library.csproj`, `Library.Tests.csproj`) | Standard build. Packages are pinned to exact versions by the factory tooling. |
| xUnit 2.9.3 with xunit.runner.visualstudio | Example-based tests in `tests/`. |
| FsCheck.Xunit 3.6.0 | Property-based testing package referenced by the test project. |
| Microsoft.NET.Test.Sdk 18.11.1 | Test host for `dotnet test`. |
| coverlet.collector 10.1.0 | Coverage collection during `dotnet test`. |

## Discarded

No discarded tools are recorded in this repository.
