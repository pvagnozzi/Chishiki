# Separate imported and normalized databases with Kafka

## Architecture

```text
Providers → import microservice → imported-data PostgreSQL
                                  ├─ immutable source versions
                                  ├─ latest source records
                                  ├─ checkpoints / page cursors / cooldowns
                                  └─ transactional change outbox
                                            ↓ acknowledged Kafka publish
                               chishiki.security.imported.v1
                                            ↓ manual offset commit
                              normalization microservice
                                  ├─ read-only immutable-record lookup
                                  └─ normalized-data PostgreSQL
                                      ├─ normalized contributions
                                      ├─ consolidated canonical records
                                      ├─ processed-event inbox
                                      └─ durable dead letters
```

These are **two independent runnable hosts and two distinct databases**. The importer does not register normalized persistence in Kafka mode. The normalizer registers no provider drivers, import scheduler or raw-data writer. RabbitMQ and the old combined periodic worker are not used in this pipeline; enabling RabbitMQ and Kafka simultaneously fails configuration validation.

### Components

- `src/shared/core/Chishiki.Microservices.Kafka`: reusable Kafka settings and acknowledged idempotent producer.
- `src/ingestion/security/vulnerability/Chishiki.Security.Vulnerability.Kafka`: imported-data store, periodic source worker, transactional outbox dispatcher, normalization store/consumer and explicit legacy backfill.
- `src/security/vulnerability/Chishiki.Security.Vulnerability.Host`: import microservice when `Kafka:Enabled=true`.
- `src/security/vulnerability/Chishiki.Security.Vulnerability.Normalization.Host`: independent normalization microservice.
- Aspire registers both hosts, with Kafka dependencies and separate secret database parameters.

## Database ownership

Apply `raw-schema.sql` **only** to the imported database and `normalized-schema.sql` **only** to the normalized database. Both scripts are embedded in the Kafka ingestion library and may be applied using `SplitIngestionSchema.ApplyAsync` with a deployment identity.

Imported tables: `imported_versions`, `imported_latest`, `imported_source_progress`, `imported_outbox`.

Normalized tables: `normalized_entries`, `normalized_canonical`, `normalization_inbox`, `normalization_dead_letters`.

The importer writes only imported tables. The normalizer writes only normalized tables. Its imported connection requires only SELECT on `imported_versions`; supply a separate read-only identity, not the importer credentials:

```sql
GRANT CONNECT ON DATABASE imported TO ingestion_reader;
GRANT USAGE ON SCHEMA public TO ingestion_reader;
GRANT SELECT ON imported_versions TO ingestion_reader;
```

The consumer fetches immutable content by version, event ID, source identity and digest. It cannot accept an arbitrary URL, connection string or mutable latest-record pointer from a Kafka event. The normalizer verifies the exact envelope digest before projecting it.

For stricter ownership boundaries, the immutable-record read can later be moved behind an authenticated import API or object store. The implemented version uses a deliberately restricted read-only database connection.

## Start the two services

Supply credentials using environment variables or a secret provider. Do not commit connection strings or SASL passwords.

| Import host | Configuration |
| --- | --- |
| Enable separated pipeline | `Kafka__Enabled=true` |
| Imported database writer | `ConnectionStrings__ImportedDatabase` |
| Broker addresses | `Kafka__BootstrapServers` |
| Change topic | `Kafka__Topic=chishiki.security.imported.v1` |
| Source refresh interval | `SecurityIngestion__Interval=06:00:00` |
| Maximum remote pages in flight | `SecurityIngestion__Concurrency=4` |
| Remote page timeout | `SecurityIngestion__PageTimeout=02:00:00` |
| Provider switches and credentials | Existing `SecurityIngestion__Sources__…` settings |
| Durable snapshot storage | `SecurityIngestion__SnapshotDirectory` |

| Normalization host | Configuration |
| --- | --- |
| Imported immutable-record reader | `ConnectionStrings__ImportedDatabaseReadOnly` |
| Normalized database writer | `ConnectionStrings__NormalizedDatabase` |
| Broker addresses / change topic | Same `Kafka__BootstrapServers` and `Kafka__Topic` |
| Shared normalization consumer group | `Kafka__GroupId=chishiki-security-normalization-v1` |

Both hosts support `Kafka__SecurityProtocol`, `Kafka__SaslMechanism`, `Kafka__SaslUsername` and `Kafka__SaslPassword`. Use TLS/SASL and topic ACLs outside trusted development networks.

```sh
dotnet run --project src/security/vulnerability/Chishiki.Security.Vulnerability.Host/Chishiki.Security.Vulnerability.Host.csproj
dotnet run --project src/security/vulnerability/Chishiki.Security.Vulnerability.Normalization.Host/Chishiki.Security.Vulnerability.Normalization.Host.csproj
```

Provision the topic beforehand using broker administration. Automatic topic creation is disabled. Choose partition count and replication for the deployment; producers require all-replica acknowledgements. Use the same topic only for the corresponding imported database: rebuilding databases or changing topic ownership requires a deliberate retention/replay plan.

For explicit initial development schema setup, the importer accepts `SecurityIngestion__ApplySchema=true`, and the normalizer accepts `Normalization__ApplySchema=true`. Leave these false for ordinary production identities.

Aspire provisions a dedicated `security-postgres` resource with `security-imported` and
`security-normalized` databases. The two hosts receive named service references for their
writer and reader connection strings, and local development applies the split schemas at startup.
Production deployments should replace local development resources with managed databases and
restricted credentials. Topic provisioning remains an explicit operator action.

## Import schedule, blocks and rate limits

A source is protected by a PostgreSQL session advisory lock across replicas. Each attempt downloads one provider page and persists source records in transactions of at most 256 entries. An individual envelope is limited to 4 MiB. Provider libraries still determine their remote page size; bulk ZIP sources still require their supported full snapshot download.

The source stores its frozen checkpoint, current continuation and `next_attempt` in the imported database. A restart resumes the same continuation instead of restarting the beginning of a rate-limited scan. The checkpoint advances only after all records on the final page are durable.

HTTP 429 and exhausted-quota GitHub 403 are recognized by the shared provider handler. `Retry-After` and quota-reset timestamps are respected conservatively. Retryable network/5xx/database faults and page timeouts use exponential backoff and jitter. The cooldown is persisted, not just held in process memory. Source locks and concurrency slots are released between attempts; other sources continue independently.

Completed sources run again after the configured interval. Permanent invalid inputs retain their cursor and diagnostic category and are attempted only after the configured interval; they require operator remediation, not immediate blind retry. Connection/dispatcher failures also have capped process-level backoff. This respects quotas and does not bypass provider limits. Anonymous quotas can still make a full bootstrap impractical without a token.

Protect and retain snapshot files across restarts; replicas receiving snapshot-backed work must share the required durable snapshot storage. Do not remove files referenced by active progress.

## Change detection and Kafka delivery

The import stage retains the provider's `SourcePayload` and the **unnormalized source-driver envelope**. Existing drivers already parse source records into a source-specific model; the importer does not call `SecurityEntryNormalizer` or consolidate these envelopes. Fields discarded by an old driver cannot be reconstructed.

Each envelope is SHA-256 hashed. If its hash equals the source record's latest hash, no new version or event is created. A change appends an immutable version, updates the latest pointer and writes an outbox notification in the **same transaction**. Returning to earlier content after an intervening change creates a new monotonic version, rather than reusing an obsolete identity.

Kafka messages contain only versioned references: event ID, imported version, source/record identity and digest. Large source payloads are not sent through the broker. The source/record key provides partition affinity.

The dispatcher claims an outbox row, waits for broker acknowledgement, then marks it published. A crash after acknowledgement but before that database commit can publish a duplicate. This is intentional **at-least-once delivery**, not a distributed exactly-once transaction.

## Normalization and recovery

The normalizer applies the shared `SecurityEntryNormalizer` and consolidates canonical contributions in the normalized database. Original `SourcePayload` is excluded from its stored contributions. Source and canonical advisory locks serialize conflicting projections.

The processed-event inbox, source contribution and canonical updates commit atomically. Imported-version guards reject stale events, even when they arrive out of order. Duplicate delivery does not duplicate data. Only after durable processing does the consumer manually commit its Kafka offset; automatic commits and offset storage are disabled.

Transient database operations have bounded local retry. Fatal/unrecoverable infrastructure failures can terminate a host and must be restarted by the deployment supervisor; already committed data remains replay-safe. Recoverable consume/commit errors are retried. Configure supervisor restart and alerting rather than assuming an in-process loop repairs invalid credentials or schema.

Malformed, unsupported or digest-invalid control messages are stored in `normalization_dead_letters` before their offset is acknowledged. This is a durable database quarantine, **not a separate Kafka DLQ topic**. Correct the underlying cause and replay the retained event through the change topic; monitor this table. Oversized messages retain the topic/partition/offset and category without copying their unbounded body.

No automatic deletion is inferred from missing feed records. No destructive retention job is enabled. This pipeline currently projects security source contributions and canonical records; execution of native scanner rules and the separate interchange-artifact pipeline are not implicitly enabled by it.

## Non-destructive migration from the combined database

1. Back up the old database and pause the legacy ingestion worker.
2. Provision the two new databases and the Kafka topic. Keep the old database intact.
3. Configure the import host's new imported writer and a read-only `ConnectionStrings__LegacyIngestionDatabase`.
4. Set `Migration__Run=true` for the explicit initial backfill run.
5. The backfill reads legacy `security_entries` in bounded batches and writes imported versions plus outbox notifications. It records each source's legacy checkpoint only after copying the source. Completed/previously initialized source progress is skipped to avoid overwriting newer imports.
6. Start the normalization host to build the new normalized database from those notifications.
7. Verify counts, checkpoints, pending outbox rows and dead letters. Switch downstream queries deliberately to the new normalized schema.
8. Set `Migration__Run=false`. Retain the old database until the approved cutover/retention decision.

Legacy backfill copies the latest retained source envelopes, not every historical artifact row. Preserve the old artifact history separately. If a legacy source envelope no longer contains its original payload, re-ingest that provider to recover it where possible. Snapshot checkpoints require compatible retained snapshot files.

No existing application database was automatically migrated or deleted by this implementation.

## Verification

```sh
dotnet test tests/Chishiki.Security.Vulnerability.Kafka.Tests/Chishiki.Security.Vulnerability.Kafka.Tests.csproj
dotnet test tests/Chishiki.Infrastructure.Aspire.AppHost.Tests/Chishiki.Infrastructure.Aspire.AppHost.Tests.csproj
```

The explicit integration test requires disposable infrastructure through `CHISHIKI_TEST_IMPORTED_POSTGRES`, `CHISHIKI_TEST_NORMALIZED_POSTGRES` and `CHISHIKI_TEST_KAFKA`:

```sh
dotnet test tests/Chishiki.Security.Vulnerability.Kafka.Tests/Chishiki.Security.Vulnerability.Kafka.Tests.csproj --filter 'FullyQualifiedName~SplitIngestionIntegrationTests'
```

It covers preserved raw content, resumed rate-limited cursors, unchanged-record detection, duplicate/out-of-order events, real Kafka dispatch/normalization and durable malformed-message quarantine. Never supply production databases or a production broker to these tests.
