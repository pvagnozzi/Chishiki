# src/infrastructure — Infrastructure

Aspire orchestration and shared service defaults for the Chishiki platform.

| Project | Description |
|---|---|
| `Chishiki.Infrastructure.Aspire.AppHost` | Declares Keycloak, Qdrant, Ollama, Prometheus, Grafana, Redpanda, SeaweedFS, MCP, Backend API, and vulnerability ingestion. PostgreSQL and Redis can be externally managed. |
| `Chishiki.Infrastructure.Aspire.ServiceDefaults` | Configures OpenTelemetry, health checks, HTTP resilience, and service discovery for .NET hosts. |

## Local orchestration

Start the AppHost; Aspire prompts for parameters that are not configured in user secrets or environment variables:

```powershell
dotnet run --project .\src\infrastructure\aspire\Chishiki.Infrastructure.Aspire.AppHost\Chishiki.Infrastructure.Aspire.AppHost.csproj
```

The Aspire Dashboard is available at **http://localhost:15888**. Ollama must already have the model named by
`agent-model` in its persistent data volume.

## Self-hosted Docker Compose

Publish Compose artifacts from the repository root:

```powershell
aspire publish --apphost .\src\infrastructure\aspire\Chishiki.Infrastructure.Aspire.AppHost\Chishiki.Infrastructure.Aspire.AppHost.csproj --output-path .\docker-compose-artifacts
```

Supply parameters through an approved secret store or environment variables named `Parameters__<parameter-name>`.
Do not commit values or generated secret files. The Compose publisher emits environment placeholders for parameters.

| Parameter | Purpose |
|---|---|
| `vulnerability-database-connection` | Npgsql connection string for vulnerability persistence. |
| `redis-connection-string` | Connection string for the externally managed Redis service. |
| `keycloak-database-url` | JDBC URL for the externally managed Keycloak PostgreSQL database. |
| `keycloak-database-username`, `keycloak-database-password` | Keycloak database credentials. |
| `keycloak-admin-password` | Keycloak bootstrap administrator password. |
| `keycloak-public-url` | Public HTTPS issuer URL configured on Keycloak and used by the Backend API. |
| `allowed-web-origin` | Exact browser origin allowed by the Backend API CORS policy; do not include a path. |
| `agent-model` | Model identifier already available in the Ollama data volume. |
| `minio-root-user`, `minio-root-password` | Legacy parameter names for SeaweedFS S3 credentials. |
| `grafana-admin-user`, `grafana-admin-password` | Grafana administrator credentials. |
| `qdrant-api-key` | Qdrant service API key. |

Application endpoints are internal to the Compose network. Put a TLS-terminating reverse proxy on that network and
route only the required services. The MCP host does not implement authentication; protect it at the proxy before
making it reachable by clients. Configure the proxy to preserve the Keycloak issuer URL and forward trusted
`X-Forwarded-*` headers.

Redis and the vulnerability database are external; Keycloak can use a local or external PostgreSQL instance.
Provision external services separately with network restrictions, TLS, backups, and monitoring. SeaweedFS uses a
separate data volume; existing MinIO objects are not migrated automatically. See
[`containers/seaweedfs/README.md`](../../containers/seaweedfs/README.md) before switching storage. Pin and review
image versions before each deployment.

## Security scanners (opt-in)

Set `CHISHIKI_SECURITY_PROFILE=true` only in an isolated scanning environment. It activates scanner containers and
requires additional SonarQube database parameters; it is not part of the production service profile.
