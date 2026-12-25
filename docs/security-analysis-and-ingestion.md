# Security analysis and incremental ingestion

## Implemented projects

| Project | Responsibility |
| --- | --- |
| `src/security/Chishiki.Security.Formats/` | Editable OSV, CSAF product trees/status, CycloneDX, SPDX 2.x packages/relationships, OpenVEX, SARIF, Semgrep, Sigma, Nuclei, OVAL and YARA document models |
| `src/security/Chishiki.Security.Analysis/` | Source-specific rule envelopes, evidence, NuGet applicability evaluation, inventory analysis and SARIF export |
| `src/ingestion/security/Chishiki.Security.Ingestion/` | Bounded document conversion, streaming ingestion, deterministic projections, reports and local artifact polling |
| `src/ingestion/security/vulnerability/Chishiki.Security.Vulnerability.Ingestion/` | Incremental synchronization of the ten cybersecurity source drivers, checkpointing and periodic source coordination |
| `src/security/vulnerability/Chishiki.Security.Vulnerability.Persistence/` | PostgreSQL conditional bulk upserts, original artifact history, typed query APIs and additive schema deployment |

The models retain unmodeled standard fields through `JsonExtensionData`. Parsing includes structural checks, duplicate-key rejection, byte/depth budgets and safe XML configuration; it is **not comprehensive certification against every published standard schema**.

## Supported analysis versus native execution

- NuGet dependency applicability is executable using `NuGet.Versioning`: explicit affected versions, OSV ECOSYSTEM intervals, inclusive/exclusive boundaries and supported GitHub comparator conjunctions.
- The coordinator indexes package names rather than evaluating the full Cartesian product of rules and inventory components.
- SPDX package identities and dependency direction can be converted to a CycloneDX-shaped common inventory without guessing package ecosystems.
- SAST findings can be imported through SARIF, preserving native code flows, locations, fingerprints and suppressions in extension fields.
- Semgrep taint/pattern rules, Sigma, Nuclei, OVAL and YARA are **stored native artifacts**, not automatically executed. YARA source is preserved as a complete pack rather than parsed into individual native rules.
- NVD/CVE applicability trees are preserved as structured source predicates. Their environment evaluators, Git ancestry, strict SEMVER ordering and non-NuGet ecosystem matchers remain explicitly unsupported, not approximated as regexes or generic version comparison.
- VEX statements are stored as product-scoped assertions. They do not suppress findings without an implemented issuer-trust and applicability policy.
- A dependency match is applicability evidence, not proof of code reachability or successful exploitation.

## Database schema

Apply `src/security/vulnerability/Chishiki.Security.Vulnerability.Persistence/schema.sql` using a deployment identity. The script is embedded in the persistence assembly and can also be applied through:

```csharp
await SecurityDatabaseSchema.ApplyAsync(deploymentConnectionString, cancellationToken);
```

Schema application is explicit. The host supports `SecurityIngestion:ApplySchema=true`, but production should normally use a separate deployment identity and leave that flag false for ordinary runs.

The SQL schema is additive and tracked as version 2 in `security_schema_versions`; this is not an EF migrations history and does not infer arbitrary changes to incompatible existing schemas.

New tables:

- `security_source_artifacts`: immutable original record/document representations, exact UTF-8 SHA-256 digest, format and archival time.
- `security_converted_documents`: latest converted interchange document, normalization version, digest and execution status.
- `security_normalized_records`: source-specific normalized vulnerability contributions and normalization version.
- `security_rules`: compiled applicability or preserved native rule definitions, keyed by source/document/record.
- `security_inventory_components`: normalized inventory components.
- `security_findings`: normalized scanner findings with original evidence.
- `security_vex_statements`: contextual product/vulnerability assertions.
- `security_ingestion_runs`: successful source/document reports and best-effort periodic-worker failure reports.

Existing source, canonical and checkpoint tables remain compatible. Package-expression indexes support targeted rule queries; composite primary keys prevent duplicate source/document/child records.
The runtime role needs SELECT, INSERT, UPDATE and DELETE, not CREATE privileges. All cooperating writers must obey the source advisory-lock protocol.

## Idempotence and transactions

### Source-driver synchronization

1. Acquire the dedicated source session advisory lock.
2. Replay missing or obsolete normalized projections from stored source records in bounded batches before resuming the remote checkpoint.
3. Read driver pages using the last committed checkpoint.
4. Normalize contributions while preserving matching syntax, raw records and applicability trees.
5. Bulk upsert only changed JSONB content/canonical identities. Original formatting changes do not rewrite normalized records.
6. Archive new original representations, materialize changed/version-obsolete normalized records and replace their source-specific rule snapshots.
7. Rebuild only changed canonical IDs with conditional writes; canonical `Sources` omit large raw artifacts.
8. Commit the final source checkpoint and success report together.

Batches have at most 256 entries and 4 MiB of serialized input. Each batch commits independently; earlier batches can remain after a later failure. The checkpoint is not advanced on incomplete runs, so replay safely resumes without creating duplicates.

Existing legacy payloads are archived server-side before replacement. Projection rebuilding cannot recover information discarded by an old driver if no original artifact was retained; those sources must be re-ingested.

### Interchange artifact ingestion

Each source/document is a complete replacement snapshot. Its parent document, original artifact version, child upserts/removal and success report commit in one transaction under the source lock.

Canonical JSON sorts object keys and preserves ordered arrays and expression trees. The digest includes normalization version and document family. Unchanged documents do not rewrite parent or child rows. Exact raw-content changes can append an artifact version independently of normalized equality.

Child rows missing from a **complete artifact snapshot** are removed only for that source/document. Missing source-feed entries are not implicitly deleted. Conflicting duplicate child identities fail conversion instead of silently overwriting data.

Limits: 8 MiB original documents; JSON/XML depth/entity protections; YAML recursion/expansion budgets; 100,000 children and 32 MiB converted projection budget. Oversize or unsupported inputs fail explicitly rather than being truncated.

Report rows are append-only execution events: repeated runs may legitimately create reports even when no domain data changes. Original artifact history is retained; no automatic destructive retention policy is enabled.

## Background updates

The separated pipeline uses two microservices and two databases, with Kafka carrying committed change
notifications. See [Kafka split ingestion](kafka-split-ingestion.md) for periodic paged import, durable
provider cooldowns, normalized projections, database ownership and non-destructive legacy backfill.
The earlier [RabbitMQ implementation](rabbitmq-microservices.md) remains opt-in for compatibility;
it must not run concurrently with the Kafka import pipeline.


The existing vulnerability host registers the optimized source worker. Configure:

```json
{
  "SecurityIngestion": {
    "Interval": "06:00:00",
    "MaximumConcurrentSources": 4,
    "MaximumRetryDelay": "06:00:00",
    "SourceTimeout": "02:00:00",
    "ApplySchema": false
  },
  "SecurityArtifacts": {
    "Enabled": true,
    "Interval": "00:05:00",
    "Inputs": [
      {
        "SourceId": "artifact:my-repository",
        "DocumentId": "inventory",
        "Path": "C:/scan-output/bom.json",
        "Format": "CycloneDx",
        "IsYaml": false
      },
      {
        "SourceId": "artifact:my-repository",
        "DocumentId": "sast",
        "Path": "C:/scan-output/semgrep.sarif",
        "Format": "Sarif",
        "IsYaml": false
      }
    ]
  }
}
```

Provide `ConnectionStrings:VulnerabilityDatabase` via secrets/environment configuration. Configure the existing `SecurityIngestion:Sources` switches and credentials independently; no live source credential is embedded in these examples.

Use distinct, target-scoped artifact producer IDs (for example `artifact:repository:branch`) that do not collide with feed source IDs such as `osv` or `nvd`. One input owns each source/document snapshot. Paths are trusted operator configuration, not URLs extracted from advisories.

- Sources never overlap their own runs; a global gate bounds source concurrency.
- Source failures use capped exponential backoff; healthy sources continue independently.
- Local artifact inputs are polled sequentially with bounded asynchronous reads. Successfully imported raw hashes are cached, so unchanged files skip conversion; failures do not poison the cache and are retried.
- Failure reports from periodic workers have a five-second best-effort persistence deadline; inability to store them is logged without leaking exception bodies.
- Driver checkpoint capabilities determine remote incremental efficiency. Full-refresh catalogs still require downloads; this implementation does not claim universal HTTP ETag caching.
- External scanner execution/output arguments remain operator-managed. The existing Aspire scanner profile provisions tools, not automatic execution of arbitrary imported rules.

## C# APIs

```csharp
var osv = SecurityDocumentReader.Read<OsvDocument>(utf8Json);
osv.Aliases.Add("CVE-2026-1234");
var edited = SecurityDocumentReader.Write(osv);

var converted = SecurityArtifactNormalizer.Normalize(
    new SecurityArtifact("artifact:osv", osv.Id, SecurityArtifactFormat.Osv,
        System.Text.Encoding.UTF8.GetString(edited)));
var statistics = await artifactStore.SaveAsync(converted, cancellationToken);

var inventory = SecurityDocumentReader.Read<CycloneDxDocument>(bomBytes);
var rules = await artifactStore.GetRulesForPackageAsync("Example.Package", "NuGet", cancellationToken);
var report = SecurityAnalysisCoordinator.Analyze(inventory, rules, inventoryComplete: false);
var sarif = SecurityAnalysisCoordinator.ToSarif(report);
```

Resolve `PostgresSecurityArtifactStore` or `ISecurityArtifactStore` through `AddPostgresSecurityPersistence`. `SecurityArtifactIngestionService.IngestAsync` accepts an `IAsyncEnumerable<SecurityArtifact>` and returns aggregate committed statistics.

Query APIs include latest converted documents, normalized children (`SecurityRecordKind`), indexed package rules, recent ingestion reports, original artifact versions and immutable content by digest.
Package-rule queries fail above their bound rather than silently truncating analysis. Findings retain `Match`, `NoMatch`, `Unknown` and `Unsupported`; SARIF exports matching findings and keeps uncertain/unsupported evaluations in run properties.

## Verification

```sh
dotnet build Chishiki.slnx
dotnet test Chishiki.slnx
dotnet run --project scripts/CodeAudit/CodeAudit.csproj -- . --disposable-inheritance
```

PostgreSQL tests are explicit and require a disposable database:

```sh
dotnet test tests/Chishiki.Security.Vulnerability.Ingestion.Tests/Chishiki.Security.Vulnerability.Ingestion.Tests.csproj --filter 'FullyQualifiedName~PostgresSecurityEntryStoreTests'
```

Supply `CHISHIKI_TEST_POSTGRES` securely. Each test uses an isolated schema. Do not point integration tests at production. No application database is modified merely by building the solution.
