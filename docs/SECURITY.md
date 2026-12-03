# Security notes

## Threat model

`Trysac.DotnetFrameworkToNet8Migration` reads files under a path supplied by the caller and reports findings. It does not execute, compile or fetch the analysed code.

### Defended

- **No execution of analysed code**: sources and project files are read as text only. Nothing is compiled, run or restored.
- **No network and no environment reads**: the library makes no network calls and reads no environment variables.
- **Resource limits**: at most 2000 projects, 50000 relevant files, 2,000,000 bytes per file and 32 directory levels (`Net8Planner` constants). Exceeding a limit throws `MigrationException` with a stable code.
- **Link and junction escape**: directory reparse points are skipped during the walk, and `bin`, `obj`, `.git` and `node_modules` are not entered.
- **Regex denial of service**: all patterns are compiled with a 1000 ms match timeout.
- **Error text**: messages are capped at 200 characters.
- **Output**: output is deterministic and no file is written by the library.

### Not defended

- **Caller-chosen path**: the library reads whatever path the caller names. It does not confine reads to a root directory. Callers that take paths from untrusted users must restrict them.
- **Reparse points of files**: only directory reparse points are skipped. A file reached through a symbolic link is read.
- **Time-out errors**: a `RegexMatchTimeoutException` is not caught by `Cli.Run`, which only maps `MigrationException` and I/O errors. Callers must handle it.
- **Race conditions**: file size is checked before the file is read, so a file can change in between.
- **Memory use**: each accepted file is read fully into memory, so total use can reach the file count multiplied by the per-file limit.
- **Detection accuracy**: the rules are text heuristics. They can miss findings and can report false positives. The local package table is data only and must be verified manually.

## Publishing

No publishing workflow is part of this repository.

To report a vulnerability, use the security policy of the repository that hosts this code.