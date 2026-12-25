# Ingestion observability and completion

## Local Aspire topology

Services export OTLP HTTP/protobuf logs and metrics to `otel-collector`. Logs go to Loki; metrics are exposed on collector port 8889 and scraped by Prometheus. Grafana provisions both data sources and the **Chishiki ingestion** dashboard automatically. Prometheus also scrapes Redpanda public metrics. Logs and metrics have seven-day retention. Collector queues are memory-backed: this local setup does not guarantee delivery during process/container crashes. Traces are accepted for basic collector diagnostics, not persisted in a trace backend.

Grafana is available on port 3000 and Prometheus on 9090. Existing Aspire secret parameters supply Grafana credentials. Loki and collector are unauthenticated development infrastructure: do not expose them publicly or deploy this topology without network access controls and appropriate authentication.

## Pipelines

- The MCP host registers the existing S3/Kafka document worker when `Ingestion:Enabled=true` (wired by AppHost). Upload source objects into the authorized tenant/corpus scope before publishing raw events. The S3 bucket must already exist. This worker persists chunks, acknowledges the completion publication and commits the source offset before logging successful completion. It uses idempotent Kafka production and a DLQ; delivery remains at-least-once, and consumers must deduplicate completion events.
- `DocumentationIngestionService` processes explicit, version-pinned publisher manifests into raw storage and a vector collection. It logs manifest start, indexed documents, completion, cancellation and failure category.
- `SecuritySynchronizationService` reads paginated sources and acknowledges final checkpoint persistence before reporting completion. It logs saved-page progress and distinguishes failures/cancellation from success. This checkpointed pull path does not require Kafka; inserting a non-transactional event publication into the checkpoint commit would weaken its guarantees. Use Kafka for decoupled document jobs, not merely for every HTTP download.

Operational metrics use only fixed pipeline/outcome labels, not tenant IDs, file names, URLs or source content. Trace correlation is created for each ingestion operation. Kafka document operations currently create local consumer spans; cross-producer trace-header propagation is not implemented.

## Run and verify

Prerequisites: working Docker engine, configured AppHost secret parameters (including the PostgreSQL vulnerability database), an initialized schema, an existing S3 bucket, and an explicit document corpus/manifest. Configure API credentials only for sources that require them; never paste credentials into logs.

```powershell
# Finite security run: exits only after every configured source has synchronized successfully.
$env:CHISHIKI_INGESTION_RUN_ONCE = 'true'
dotnet run --project src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/Chishiki.Infrastructure.Aspire.AppHost.csproj

# Real S3/Kafka document integration checks with disposable containers.
pwsh -NoProfile -File scripts/Run-IngestionIntegration.ps1
```

One-shot security mode retries failing sources using the existing backoff; it never labels a failed source complete. The standalone host exits after all registered sources succeed. The document Kafka worker remains a continuous service: corpus completion means all submitted request IDs have acknowledged completions, no relevant DLQ entries remain unresolved, and consumer lag is drained. An empty topic is not evidence that a requested corpus was ingested.

## Verification in this workspace

Docker reports `Docker Desktop is unable to start`, including with the explicit `desktop-linux` context. A normal Desktop start was attempted without changing global settings. The real ingestion integration launcher fails before S3/Kafka services start. No live Loki/Grafana/Prometheus delivery, real database synchronization or complete external corpus ingestion can therefore be certified from this run. Code/build/unit checks are separate from this blocked runtime verification.
