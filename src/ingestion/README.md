# Ingestion libraries

All source ingestion and acquisition libraries live under this directory, grouped by topic:

- `documentation/` — publisher contracts, bounded HTTP downloads, document extraction and documentation pipelines.
- `agents/` — agent document ingestion, object storage integration and ingestion workers.
- `security/vulnerability/` — security source drivers, synchronization contracts and vulnerability ingestion workers.

Assembly and namespace names are preserved for compatibility. Security models, persistence and the runnable host remain in `src/security/vulnerability/`.

## Shared HTTP parsing

`src/shared/core/Chishiki.Core/HttpResponseParser.cs` centralizes bounded body reads, streamed JSON documents, typed JSON and line-oriented provider SSE payloads.
It does not own the HTTP response or impose status, timeout, redirects or authentication policies: callers retain these responsibilities.
Returned `JsonDocument` instances are owned by the caller. Body size limits remain caller-configured; SSE is streamed rather than buffered.

## Disposal conventions

Application-owned disposable classes inherit `Chishiki.Disposable` or `Chishiki.AsyncDisposable` and override cleanup hooks rather than reimplementing the public lifecycle.
`Disposable.Dispose()` is public so concrete instances and interface calls share the same cleanup path.
Snapshot drivers reject disposal during an active read without becoming permanently disposed; failed snapshot cleanup remains retryable.

Framework subclasses are explicit exceptions because C# does not support multiple class inheritance:
`BackgroundService` ingestion workers, `SecurityDbContext : DbContext` and the bounded `MemoryStream` implementation retain their required framework bases.

## Verification

```sh
dotnet build Chishiki.slnx
dotnet test Chishiki.slnx
dotnet run --project scripts/CodeAudit/CodeAudit.csproj -- . --disposable-inheritance
```

The Roslyn audit checks interfaces and indirect base-class ancestry, reports required framework exceptions, and fails on noncompliant application classes.
