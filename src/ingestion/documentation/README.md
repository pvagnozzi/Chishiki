# Embedded documentation ingestion

This folder contains reusable libraries for **Espressif ESP-IDF, NXP, STMicroelectronics, Texas Instruments, Microchip, Infineon, Nordic Semiconductor and Silicon Labs**:

| Library | Responsibility |
| --- | --- |
| `Chishiki.Ingestion.Documentation.Abstractions` | Versioned requests, publisher identity, downloaded bytes and provenance |
| `Chishiki.Ingestion.Documentation.Http` | Eight publisher profiles, exact HTTPS-host allowlists, disabled redirects, bounded downloads and whole-request cancellation |
| `Chishiki.Ingestion.Documentation.Extraction` | Strict UTF-8 text/Markdown, visible HTML and text-bearing PDF extraction |
| `Chishiki.Ingestion.Documentation.Pipeline` | Raw-source archiving, extraction, shared chunking and durable vector indexing with stable IDs |

## Versioned manifests, not unrestricted crawlers

`DocumentationSources.GetPortal(vendor)` supplies a discovery entry point, **not** a complete programming-documentation inventory. Supply explicit `DocumentationRequest` entries with the actual SDK version. `stable` and `latest` portal URLs are not immutable versions. Select SDK manuals, API references, application notes and PDFs deliberately; discovery pages and JavaScript-only portal shells may contain no useful API text.

```csharp
var requests = new[]
{
    new DocumentationRequest(
        new Uri("https://docs.espressif.com/projects/esp-idf/en/v5.5/esp32/api-reference/peripherals/gpio.html"),
        "ESP-IDF GPIO API", "5.5")
};
using var source = new HttpDocumentationSourceDriver(
    DocumentationVendor.Espressif, new SocketsHttpHandler());
var pipeline = new DocumentationIngestionService(
    objectStore, new TextDocumentExtractor(), ragClient, logger);
await pipeline.IngestAsync(source, authorizedCollection, requests, cancellationToken);
```

`objectStore` must be a configured `IObjectStore`, and `ragClient` a configured `ILLMRagClient` backed by real embedding and vector services. The Semantic Kernel adapter requires an application-registered `VectorStore`; no fake default is silently supplied. The application must authorize collection and storage-scope selection.

## Persistence and retry behavior

- Source identity hashes vendor, canonical source URI and explicit SDK version; content hashes are retained separately as provenance.
- The pipeline archives original bytes under `sources/{identity}`, with an isolated `documentation/{collection}/{vendor}` logical scope.
- Chunk IDs include document identity and chunk index. Replays upsert these IDs and delete obsolete tail chunks.
- A persisted high-water manifest records potential chunks before indexing; a retry cleans partially completed earlier writes.
- Archives, manifests and vector operations are not one distributed transaction. Serialize ingestion of the **same document identity** across workers. A failed run is retried, not reported as complete.
- Publisher credentials, if legitimately required, belong in the supplied handler. Redirects, login bypass, arbitrary subdomains and unrestricted crawling are deliberately unsupported.

## Extraction limits

Input is limited to 16 MiB, output to 8 Mi UTF-16 characters, and PDFs to 1000 pages. HTML parsing does not execute scripts or fetch external resources. Navigation, scripts and styles are excluded; block separators are preserved. Text decoding is strict UTF-8. Unsupported formats fail explicitly. Image-only PDFs require an independently configured OCR service. PDF parsing is synchronous: byte/page limits and cancellation checks are **not** a hard CPU sandbox for hostile documents.

## Shared S3 storage and Kafka ingestion

`src/shared/core/Chishiki.Storage.Minio` implements `IObjectStore` using the MinIO SDK and S3-compatible HTTP operations. Configure `ObjectStorage:Endpoint`, `Bucket`, `AccessKey`, `SecretKey` and `UseSsl`; TLS is enabled by default. Buckets must already exist. Supply credentials via environment variables or a secret manager. Scope prefixes are hashed; relative object keys reject traversal and ambiguous separators. Scope isolation is not a substitute for application authorization.

`AddMinioChishikiIngestion(configuration)` registers the actual S3-backed text/HTML/PDF Kafka worker. Source events must use relative `documents/...` keys in `ObjectIngestionDocumentStore.Scope(event)`; arbitrary HTTP/file URLs are rejected. Upload bytes into that scope before publishing the event. Trusted producers and topic ACLs must enforce tenant identity.

The worker persists the complete deterministic chunk set at `ObjectIngestionDocumentStore.ChunkKey(requestId)` before publishing completion and committing the source offset. Repeated requests replace the same stored chunk set. Malformed and processing-failed payloads retain their original Kafka value in the DLQ. Kafka and S3 are not transactionally atomic: a crash may repeat a completion; consumers must deduplicate by request/document ID.

Orleans `FileSystemGrain` and `DmsGrain` also require `IObjectStore`. Session files use `ObjectStoreIdentity.Scope("agent-session", sessionKey)`; DMS source uploads use `ObjectStoreIdentity.Scope("dms", grainKey)`. Register `AddMinioObjectStore(configuration.GetSection("ObjectStorage"))` in the silo services. RAG grains require the configured `ILLMRagClient`. Grain keys must be selected only after tenant authorization.

## Verification

```powershell
dotnet test .\Chishiki.slnx
pwsh -NoProfile -File .\scripts\Run-IngestionIntegration.ps1
```

The second command starts digest-pinned, loopback-only disposable **RustFS S3-compatible** and **Redpanda Kafka** services, uses randomized test credentials and ports, runs explicitly selected integration tests and removes only its own containers in `finally`. This validates the real S3 protocol through the MinIO SDK; it does not certify a particular production MinIO deployment. It verifies storage lifecycle/signing/isolation and actual Kafka text/HTML/PDF ingestion, retries, persisted chunks and malformed payload DLQ.

The earlier live publisher GET probe succeeded for Espressif, NXP, TI, Microchip and Silicon Labs. ST timed out; Infineon and Nordic returned HTTP 403. These are external-access limitations, not a successful certification of those publishers. HEAD responses and portal shells are not proof that complete SDK manuals can be ingested. Use authorized access and curated versioned manifests to finish deployment-specific validation.
