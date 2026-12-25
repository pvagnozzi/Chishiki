---
title: Verified integrations
description: AppHost resources and configuration boundaries.
---

## AppHost resources

| Resource | Declared integration |
| --- | --- |
| PostgreSQL | pgvector image, database data volume. |
| Redis | Cache/state infrastructure container. |
| Keycloak | Development OIDC server configured against PostgreSQL. |
| Prometheus/Grafana | Metrics and visualization containers. |
| Qdrant | Vector store with storage/snapshot volumes. |
| Ollama | Local model inference container. |
| Redpanda/Console | Kafka-compatible broker and console. |
| MinIO | Blob API and console with data volume. |
| MCP | Project resource with infrastructure endpoint references. |

These are declarations in AppHost, not proof that every service is healthy.
Optional scanners are enabled through the existing security profile.

## Observability and discovery

ServiceDefaults registers OpenTelemetry logging/metrics/tracing, OTLP export
when configured, optional Azure Monitor, HTTP resilience and service discovery.

## Credentials and external dependencies

NuGet sources use package source mapping. The root configuration no longer
contains a Windows-only offline source. Vulnerability auditing explicitly uses
nuget.org rather than querying the private feed for audit data.
Do not commit private-feed credentials.
AppHost contains development defaults; use it only on a trusted development
machine. The Dev Container does not mount host credentials or the host daemon.

## Evidence

- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/AppHost.cs`.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.ServiceDefaults/Extensions.cs`.
- `NuGet.Config`, `Directory.Packages.props`.
- `.devcontainer/devcontainer.json`.
