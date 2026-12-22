# RabbitMQ microservices and background security ingestion

The newer [Kafka split ingestion pipeline](kafka-split-ingestion.md) separates imported and normalized
data into two databases and independent hosts. This RabbitMQ mode remains available for compatibility,
but must not be enabled concurrently with Kafka import.

## Implemented components

- `src/shared/core/Chishiki.Microservices`: RabbitMQ registration, bounded endpoint concurrency, PostgreSQL inbox/outbox, transient-failure classification, provider cooldown handler, durable delayed redelivery, reusable consumers and Courier compensating-activity base.
- `src/ingestion/security/vulnerability/Chishiki.Security.Vulnerability.Microservices`: persisted source saga, versioned control contracts, one-provider-page consumer, isolated driver resolution and periodic background coordinator.
- `src/security/vulnerability/Chishiki.Security.Vulnerability.Host`: opt-in RabbitMQ mode. Existing periodic ingestion remains the default. The two source workers are never registered together.
- `containers/rabbitmq`: pinned RabbitMQ image and SHA-256-verified delayed-message-exchange plugin.

MassTransit is pinned to 8.5.10. This implementation uses its established transport, saga repository, transactional outbox and Courier APIs rather than inventing a message broker or rollback protocol.

## Configure and run

Build the broker image from its narrow context:

```sh
docker build -t chishiki-rabbitmq:local containers/rabbitmq
```

Run it using your deployment platform, persistent broker storage and externally supplied credentials. Expose only required ports on trusted interfaces. Use TLS and restricted virtual-host permissions outside local development. Do not place secrets in Dockerfiles or committed configuration.

Supply the following host configuration using environment variables or a secret provider:

| Configuration | Purpose |
| --- | --- |
| `RabbitMq__Enabled=true` | Enables the background RabbitMQ ingestion service |
| `RabbitMq__Address` | Broker address, including the chosen virtual host |
| `RabbitMq__Username`, `RabbitMq__Password` | Secret credentials, never embedded in the URI |
| `RabbitMq__Concurrency=4` | Maximum concurrent deliveries per endpoint |
| `ConnectionStrings__VulnerabilityDatabase` | Existing security data database |
| `ConnectionStrings__IngestionMessagingDatabase` | Dedicated PostgreSQL messaging database |
| `SecurityIngestion__Interval=06:00:00` | Periodic source start interval |
| `SecurityIngestion__Sources__…` | Existing source switches and provider credentials |
| `SecurityIngestion__SnapshotDirectory` | Persistent protected snapshot storage |

```sh
dotnet run --project src/security/vulnerability/Chishiki.Security.Vulnerability.Host/Chishiki.Security.Vulnerability.Host.csproj
```

For **explicit initial development provisioning**, `SecurityIngestion__ApplySchema=true` applies the existing data schema, while `RabbitMq__ApplyInitialSchema=true` calls EF `EnsureCreated` on the **dedicated, empty messaging database**. These are not migration switches. Do not use the initial-schema switch against a shared database or as an upgrade strategy. Production schema changes require reviewed EF migrations or reviewed deployment SQL generated from `IngestionDbContext`; ordinary identities must not have DDL privileges. Leave both provisioning switches false after deployment.

The RabbitMQ delayed-message-exchange plugin is required for retries. Starting successfully against a broker without the plugin does not verify delayed delivery. Its delayed-message storage has different durability/HA limitations from quorum queues; this setup does not claim cluster-wide loss-free scheduling. For stricter scheduling durability, replace it with a persistent external scheduler using the MassTransit scheduling APIs.

## Processing and crash recovery

1. The coordinator writes source start messages to the PostgreSQL bus outbox.
2. A deterministic source correlation ID admits only one active run per source. Duplicate starts while running are ignored.
3. The PostgreSQL saga repository uses pessimistic concurrency. Saga transitions and outgoing commands use the transactional consumer outbox.
4. Each command imports **one remote provider page**, normalizes it and writes entry batches of at most 256 records. Existing persistence also enforces its serialized batch budget.
5. The saga receives the committed block acknowledgement and publishes the next cursor. Duplicate/stale block events do not advance its page counter.
6. Only the final provider page commits the remote checkpoint. Earlier pages remain safely replayable.
7. `Completed` and `Failed` rows are retained. A new run identity starts a subsequent run; duplicate terminal starts with the same run identity are ignored.

Data persistence and messaging persistence use separate transactions. This is deliberately **at-least-once**, not distributed exactly-once: a crash after saving data but before saving an acknowledgement replays an idempotent data upsert. Source-scoped entry-store locks prevent simultaneous database writes. Do not run the old periodic worker against the same sources while RabbitMQ mode is active.

Snapshots for MITRE CVE/OSV are retained across block deliveries. Use durable storage shared by any replicas that can receive those deliveries. Provider-specific full-refresh requirements remain: blocks do not turn a bulk ZIP into a remote incremental feed. Snapshot retention/garbage collection is operator-managed; never remove snapshots referenced by active or recoverable messages.

## Rate limits and retry

- HTTP 429 and exhausted-quota GitHub 403 become `RateLimitException`.
- `Retry-After` (seconds or HTTP date) and `X-RateLimit-Reset` are interpreted conservatively; the longest advertised cooldown wins.
- Network failures, HTTP 408/5xx and transient database faults use exponential backoff plus jitter. Validation failures, ordinary 400/401/403 and malformed data are not blindly retried.
- At most twelve delayed redeliveries are scheduled. Broker scheduling releases worker capacity and source database locks; it does not sleep for hours inside a consumer.
- Redelivery middleware runs **outside** the transactional inbox/outbox. Catching a fault, scheduling another copy and returning success inside an inbox would suppress that copy as an already-consumed message; the integration test covers this regression.
- Exhausted retries enter the MassTransit `_error` queue and publish a fault, moving the matching active saga to `Failed`. Inspect the fault, correct the cause and replay the failed block or start a new run. Do not delete source data as compensation.
- NVD retains its existing request pacing. The source saga serializes each source across replicas; quotas shared with other applications or identities still require operator coordination.

This respects provider quotas; it does not bypass them. Tokens are still needed when a provider's anonymous quota cannot support the initial import. Long retries preserve the cursor within the current run. A fresh run still follows each driver's checkpoint capabilities; the GitHub driver currently performs complete refreshes.

## Reuse in other services and sagas

Use `AddRabbitMqMicroservices<TContext>` with a service-owned EF context. Add the framework inbox/outbox entities via `modelBuilder.AddMicroserviceOutbox()`, then register consumers and saga state machines in the registration callback. Endpoint prefixes must be stable and unique per service.

Derive handlers from `ReliableConsumer<TMessage>` and implement `HandleAsync`. Keep work idempotent, bounded, cancellation-aware and version message contracts. Publish follow-up events through `ConsumeContext`, not an unrelated bus instance. The handler must not swallow failures or acknowledge before durable work is saved.

For business operations requiring compensation, derive from `CompensatingActivity<TArguments,TLog>` and use MassTransit Courier routing slips. Implement both execution and compensation idempotently; persist only the minimal compensation log and never credentials. Courier coordinates reverse-order compensation and exposes compensation failures. The base does not invent universal undo semantics, and no application-specific compensation is implied by inheriting it.

Security-feed ingestion deliberately retains partial pages rather than deleting useful source records. This is replay recovery, not an ACID rollback across services.

## Verification

```sh
dotnet test tests/Chishiki.Microservices.Tests/Chishiki.Microservices.Tests.csproj
dotnet test tests/Chishiki.Security.Vulnerability.Ingestion.Tests/Chishiki.Security.Vulnerability.Ingestion.Tests.csproj
```

The explicit delayed-delivery integration test requires disposable infrastructure and these secret environment variables:

- `CHISHIKI_TEST_RABBITMQ`
- `CHISHIKI_TEST_RABBITMQ_USER`
- `CHISHIKI_TEST_RABBITMQ_PASSWORD`
- `CHISHIKI_TEST_MESSAGING_POSTGRES` (dedicated disposable messaging database)

```sh
dotnet test tests/Chishiki.Microservices.Tests/Chishiki.Microservices.Tests.csproj --filter 'FullyQualifiedName~RabbitMqIntegrationTests'
```

Never point these integration tests at production. Ordinary unit tests do not contact live providers or databases.
