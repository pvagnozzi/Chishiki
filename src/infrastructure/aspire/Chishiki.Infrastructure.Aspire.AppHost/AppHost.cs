// -----------------------------------------------------------------------------
// File:        AppHost.cs
// Author:      Piergiorgio Vagnozzi
// Description: Aspire AppHost entry point — declares and wires all Chishiki infrastructure containers and services.
// Created:     2026-04-26
// Modified:    2026-12-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
// This AppHost declares infrastructure services and the Chishiki MCP host.
using Aspire.Hosting.Kubernetes;

var builder = DistributedApplication.CreateBuilder(args);
IResourceBuilder<KubernetesEnvironmentResource>? kubernetes = null;
if (string.Equals(builder.Configuration["CHISHIKI_DEPLOYMENT_TARGET"], "kubernetes", StringComparison.OrdinalIgnoreCase))
{
    kubernetes = builder.AddKubernetesEnvironment("chishiki");
    kubernetes.Resource.DefaultStorageType = "pvc";
    kubernetes.Resource.DefaultStorageSize = builder.Configuration["CHISHIKI_KUBERNETES_STORAGE_SIZE"] ?? "10Gi";
    kubernetes.Resource.DefaultStorageClassName = builder.Configuration["CHISHIKI_KUBERNETES_STORAGE_CLASS"];
    var registryAddress = builder.Configuration["CHISHIKI_CONTAINER_REGISTRY"];
    if (!string.IsNullOrWhiteSpace(registryAddress))
    {
#pragma warning disable ASPIRECOMPUTE003
        var registry = builder.AddContainerRegistry("container-registry", registryAddress);
        _ = kubernetes.WithContainerRegistry(registry);
#pragma warning restore ASPIRECOMPUTE003
    }
}
else
{
    _ = builder.AddDockerComposeEnvironment("chishiki");
}

// ── External managed services and deployment parameters ─────────────────────
var keycloakDatabaseUsername = builder.AddParameter("keycloak-database-username");
var keycloakDatabasePassword = builder.AddParameter("keycloak-database-password", secret: true);
var keycloakAdminPassword = builder.AddParameter("keycloak-admin-password", secret: true);
var keycloakPublicUrl = builder.AddParameter("keycloak-public-url");
var keycloakTrustedProxies = builder.AddParameter("keycloak-trusted-proxies");
var minioRootUser = builder.AddParameter("minio-root-user");
var minioRootPassword = builder.AddParameter("minio-root-password", secret: true);
var grafanaAdminUser = builder.AddParameter("grafana-admin-user");
var grafanaAdminPassword = builder.AddParameter("grafana-admin-password", secret: true);
var qdrantApiKey = builder.AddParameter("qdrant-api-key", secret: true);
var agentModel = builder.AddParameter("agent-model");
var allowedWebOrigin = builder.AddParameter("allowed-web-origin");

// ── Keycloak OIDC ────────────────────────────────────────────────────────────
var keycloak = builder.AddDockerfile("keycloak", "../../../../containers/keycloak")
    .WithEndpoint(port: 8180, targetPort: 8080, name: "http", scheme: "http")
    .WithHttpEndpoint(targetPort: 9000, name: "management")
    .WithHttpProbe(ProbeType.Startup, "/health/started", periodSeconds: 10, failureThreshold: 30,
        endpointName: "management")
    .WithHttpProbe(ProbeType.Readiness, "/health/ready", endpointName: "management")
    .WithHttpProbe(ProbeType.Liveness, "/health/live", endpointName: "management")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakAdminPassword)
    .WithEnvironment("KC_DB", "postgres")
    .WithEnvironment("KC_DB_USERNAME", keycloakDatabaseUsername)
    .WithEnvironment("KC_DB_PASSWORD", keycloakDatabasePassword)
    .WithEnvironment("KC_HOSTNAME", keycloakPublicUrl)
    .WithEnvironment("KC_PROXY_HEADERS", "xforwarded")
    .WithEnvironment("KC_PROXY_TRUSTED_ADDRESSES", keycloakTrustedProxies)
    .WithEnvironment("KC_HTTP_ENABLED", "true")
    .WithArgs("start", "--optimized", "--import-realm");

var useExternalKeycloakDatabase = kubernetes is not null ||
    string.Equals(builder.Configuration["CHISHIKI_KEYCLOAK_EXTERNAL_DATABASE"], "true", StringComparison.OrdinalIgnoreCase);
if (useExternalKeycloakDatabase)
{
    var keycloakDatabaseUrl = builder.AddParameter("keycloak-database-url");
    _ = keycloak.WithEnvironment("KC_DB_URL", keycloakDatabaseUrl);
}
else
{
    var postgres = builder.AddPostgres("postgres", keycloakDatabaseUsername, keycloakDatabasePassword)
        .WithDockerfile("../../../../containers/postgres")
        .WithEnvironment("POSTGRES_DB", "keycloak")
        .WithVolume("postgres-keycloak-data", "/var/lib/postgresql/data");

    _ = keycloak.WithReference(postgres.GetEndpoint("tcp"))
        .WithEnvironment("KC_DB_URL", "jdbc:postgresql://postgres:5432/keycloak")
        .WaitFor(postgres);
}

var securityPostgres = builder.AddPostgres(
        "security-postgres", keycloakDatabaseUsername, keycloakDatabasePassword)
    .WithDockerfile("../../../../containers/security-postgres")
    .WithVolume("postgres-security-data", "/var/lib/postgresql/data");
var importedDatabase = securityPostgres.AddDatabase("security-imported", "chishiki_imported");
var normalizedDatabase = securityPostgres.AddDatabase("security-normalized", "chishiki_normalized");
var redis = builder.AddRedis("redis")
    .WithDockerfile("../../../../containers/redis")
    .WithDataVolume("redis-data");

// ── OTLP logs and metrics (local, unauthenticated internal endpoints) ─────────
var loki = builder.AddDockerfile("loki", "../../../../containers/loki")
    .WithHttpEndpoint(targetPort: 3100, name: "http")
    .WithVolume("loki-data", "/loki");
var telemetry = builder.AddDockerfile("otel-collector", "../../../../containers/otel-collector")
    .WithHttpEndpoint(targetPort: 4318, name: "otlp")
    .WithHttpEndpoint(targetPort: 8889, name: "metrics")
    .WithReference(loki.GetEndpoint("http"))
    .WaitFor(loki);

// ── Prometheus ───────────────────────────────────────────────────────────────
var prometheus = builder.AddDockerfile("prometheus", "../../../../containers/prometheus")
    .WithHttpEndpoint(port: 9090, targetPort: 9090, name: "http")
    .WithVolume("prometheus-data", "/prometheus")
    .WithArgs("--config.file=/etc/prometheus/prometheus.yml", "--storage.tsdb.path=/prometheus",
        "--storage.tsdb.retention.time=7d")
    .WithReference(telemetry.GetEndpoint("metrics"))
    .WaitFor(telemetry);

// ── Grafana ──────────────────────────────────────────────────────────────────
var grafana = builder.AddDockerfile("grafana", "../../../../containers/grafana")
    .WithHttpEndpoint(port: 3000, targetPort: 3000, name: "http")
    .WithEnvironment("GF_SECURITY_ADMIN_USER", grafanaAdminUser)
    .WithEnvironment("GF_SECURITY_ADMIN_PASSWORD", grafanaAdminPassword)
    .WithEnvironment("GF_USERS_ALLOW_SIGN_UP", "false")
    .WithVolume("grafana-data", "/var/lib/grafana")
    .WithReference(prometheus.GetEndpoint("http"))
    .WithReference(loki.GetEndpoint("http"))
    .WaitFor(prometheus)
    .WaitFor(loki);

// ── Qdrant (vector search) ───────────────────────────────────────────────────
var qdrant = builder.AddDockerfile("qdrant", "../../../../containers/qdrant")
    .WithHttpEndpoint(port: 6333, targetPort: 6333, name: "http")
    .WithEndpoint(port: 6334, targetPort: 6334, name: "grpc", scheme: "grpc")
    .WithEnvironment("QDRANT__SERVICE__API_KEY", qdrantApiKey)
    .WithVolume("qdrant-data", "/qdrant/storage")
    .WithVolume("qdrant-snapshots", "/qdrant/snapshots");

// ── Ollama (LLM inference) ───────────────────────────────────────────────────
var ollama = builder.AddDockerfile("ollama", "../../../../containers/ollama")
    .WithHttpEndpoint(port: 11434, targetPort: 11434, name: "http")
    .WithVolume("ollama-data", "/root/.ollama");

// ── Kafka / Redpanda (streaming + ingestion) ────────────────────────────────
var kafka = builder.AddDockerfile("redpanda", "../../../../containers/redpanda")
    .WithHttpEndpoint(port: 9644, targetPort: 9644, name: "admin")
    .WithEndpoint(port: 9092, targetPort: 9092, name: "kafka", scheme: "tcp")
    .WithEndpoint(port: 29092, targetPort: 29092, name: "kafka-external", scheme: "tcp", isProxied: false)
    .WithEndpoint(port: 18081, targetPort: 18081, name: "schema-registry", scheme: "http")
    .WithArgs(
        "redpanda", "start",
        "--overprovisioned",
        "--smp", "1",
        "--memory", "512M",
        "--reserve-memory", "0M",
        "--node-id", "0",
        "--check=false",
        "--kafka-addr", "internal://0.0.0.0:9092,external://0.0.0.0:29092",
        "--advertise-kafka-addr", "internal://redpanda:9092,external://127.0.0.1:29092")
    .WithVolume("redpanda-data", "/var/lib/redpanda/data");

_ = prometheus.WithReference(kafka.GetEndpoint("admin"));

// ── SeaweedFS S3 (DMS blob storage + Agent FS) ──────────────────────────────
var seaweedfs = builder.AddDockerfile("seaweedfs", "../../../../containers/seaweedfs")
    .WithHttpEndpoint(port: 9000, targetPort: 8333, name: "api")
    .WithEnvironment("AWS_ACCESS_KEY_ID", minioRootUser)
    .WithEnvironment("AWS_SECRET_ACCESS_KEY", minioRootPassword)
    .WithVolume("seaweedfs-data", "/data");

if (kubernetes is not null)
{
    _ = loki.WithPersistentVolume(kubernetes.AddPersistentVolume("loki-data"));
    _ = prometheus.WithPersistentVolume(kubernetes.AddPersistentVolume("prometheus-data"));
    _ = grafana.WithPersistentVolume(kubernetes.AddPersistentVolume("grafana-data"));
    _ = qdrant.WithPersistentVolume(kubernetes.AddPersistentVolume("qdrant-data"))
        .WithPersistentVolume(kubernetes.AddPersistentVolume("qdrant-snapshots"));
    _ = ollama.WithPersistentVolume(kubernetes.AddPersistentVolume("ollama-data"));
    _ = kafka.WithPersistentVolume(kubernetes.AddPersistentVolume("redpanda-data"));
    _ = seaweedfs.WithPersistentVolume(kubernetes.AddPersistentVolume("seaweedfs-data"));
    _ = securityPostgres.WithPersistentVolume(kubernetes.AddPersistentVolume("postgres-security-data"));
    _ = redis.WithPersistentVolume(kubernetes.AddPersistentVolume("redis-data"));
}

// ── Redpanda Console (Kafka UI) ──────────────────────────────────────────────
_ = builder.AddDockerfile("redpanda-console", "../../../../containers/redpanda-console")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http")
    .WithEnvironment("KAFKA_BROKERS", "redpanda:9092")
    .WithReference(kafka.GetEndpoint("kafka"))
    .WaitFor(kafka);

// ── MCP Host ─────────────────────────────────────────────────────────────────
var mcp = builder.AddDotnetProject(
        "chishiki-mcp",
        "../../../mcp/Chishiki.MCP.Host/Chishiki.MCP.Host.csproj")
    .WithReference(kafka.GetEndpoint("kafka"))
    .WithReference(seaweedfs.GetEndpoint("api"))
    .WithReference(telemetry.GetEndpoint("otlp"))
    .WithEnvironment("Ingestion__Enabled", "true")
    .WithEnvironment("Ingestion__BootstrapServers", kafka.GetEndpoint(builder.ExecutionContext.IsPublishMode
        ? "kafka" : "kafka-external").Property(EndpointProperty.HostAndPort))
    .WithEnvironment("ObjectStorage__Endpoint", seaweedfs.GetEndpoint("api").Property(EndpointProperty.HostAndPort))
    .WithEnvironment("ObjectStorage__AccessKey", minioRootUser)
    .WithEnvironment("ObjectStorage__SecretKey", minioRootPassword)
    .WithEnvironment("ObjectStorage__UseSsl", "false")
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", telemetry.GetEndpoint("otlp"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", "")
    .WaitFor(kafka)
    .WaitFor(seaweedfs)
    .WaitFor(telemetry);

// ── Backend API ──────────────────────────────────────────────────────────────
_ = builder.AddDotnetProject(
        "chishiki-backend",
        "../../../backend/Chishiki.Backend.WebApi/Chishiki.Backend.WebApi.csproj")
    .WithReference(ollama.GetEndpoint("http"))
    .WithReference(keycloak.GetEndpoint("http"))
    .WithReference(redis)
    .WithReference(telemetry.GetEndpoint("otlp"))
    .WaitFor(keycloak)
    .WaitFor(ollama)
    .WaitFor(redis)
    .WaitFor(telemetry)
    .WithEnvironment("Agent__Providers__ollama__BaseUrl", "http://ollama/v1/")
    .WithEnvironment("Agent__Providers__ollama__DisplayName", "Ollama")
    .WithEnvironment("Agent__Routes__default__Provider", "ollama")
    .WithEnvironment("Agent__Routes__default__Model", agentModel)
    .WithEnvironment("Keycloak__Authority", keycloakPublicUrl)
    .WithEnvironment("Cors__AllowedOrigins__0", allowedWebOrigin)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", telemetry.GetEndpoint("otlp"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", "");

// ── Vulnerability ingestion host ─────────────────────────────────────────────
_ = builder.AddDotnetProject(
        "chishiki-vulnerability-host",
        "../../../security/vulnerability/Chishiki.Security.Vulnerability.Host/Chishiki.Security.Vulnerability.Host.csproj")
    .WithReference(importedDatabase, "ImportedDatabase")
    .WaitFor(importedDatabase)
    .WithEnvironment("Kafka__Enabled", "true")
    .WithEnvironment("Kafka__BootstrapServers", kafka.GetEndpoint(builder.ExecutionContext.IsPublishMode
        ? "kafka" : "kafka-external").Property(EndpointProperty.HostAndPort))
    .WithReference(kafka.GetEndpoint("kafka"))
    .WithReference(telemetry.GetEndpoint("otlp"))
    .WithEnvironment("SecurityIngestion__ApplySchema", "true")
    .WaitFor(kafka)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", telemetry.GetEndpoint("otlp"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", "")
    .WaitFor(telemetry);

// ── Independent Kafka normalization microservice ────────────────────────────
_ = builder.AddDotnetProject(
        "chishiki-vulnerability-normalization",
        "../../../security/vulnerability/Chishiki.Security.Vulnerability.Normalization.Host/Chishiki.Security.Vulnerability.Normalization.Host.csproj")
    .WithReference(importedDatabase, "ImportedDatabaseReadOnly")
    .WithReference(normalizedDatabase, "NormalizedDatabase")
    .WaitFor(importedDatabase)
    .WaitFor(normalizedDatabase)
    .WithEnvironment("Kafka__BootstrapServers", kafka.GetEndpoint(builder.ExecutionContext.IsPublishMode
        ? "kafka" : "kafka-external").Property(EndpointProperty.HostAndPort))
    .WithReference(kafka.GetEndpoint("kafka"))
    .WithReference(telemetry.GetEndpoint("otlp"))
    .WithEnvironment("Normalization__ApplySchema", "true")
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", telemetry.GetEndpoint("otlp"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", "")
    .WaitFor(kafka)
    .WaitFor(telemetry);

// ── Security scanners (opt-in via CHISHIKI_SECURITY_PROFILE=true) ───────────
if (string.Equals(builder.Configuration["CHISHIKI_SECURITY_PROFILE"], "true", StringComparison.OrdinalIgnoreCase))
{
    // SAST: Semgrep — static analysis across all source files.
    _ = builder.AddDockerfile("semgrep", "../../../../containers/semgrep")
           .WithBindMount("../../../../", "/src", isReadOnly: true)
           .WithVolume("scan-semgrep-output", "/output");

    // SAST: SonarQube — multi-language code quality and security.
    var sonarDatabase = securityPostgres.AddDatabase("sonarqube-database", "sonarqube");
    var sonarqube = builder.AddDockerfile("sonarqube", "../../../../containers/sonarqube")
           .WithHttpEndpoint(port: 9001, targetPort: 9000, name: "http")
           .WithReference(sonarDatabase)
           .WithEnvironment("SONAR_JDBC_URL", "jdbc:postgresql://security-postgres:5432/sonarqube")
           .WithEnvironment("SONAR_JDBC_USERNAME", keycloakDatabaseUsername)
           .WithEnvironment("SONAR_JDBC_PASSWORD", keycloakDatabasePassword)
           .WithVolume("sonarqube-data", "/opt/sonarqube/data")
           .WithVolume("sonarqube-logs", "/opt/sonarqube/logs")
           .WithVolume("sonarqube-extensions", "/opt/sonarqube/extensions")
           .WaitFor(sonarDatabase);

    if (kubernetes is not null)
    {
        _ = sonarqube.WithPersistentVolume(kubernetes.AddPersistentVolume("sonarqube-data"))
            .WithPersistentVolume(kubernetes.AddPersistentVolume("sonarqube-logs"))
            .WithPersistentVolume(kubernetes.AddPersistentVolume("sonarqube-extensions"));
    }

    // SCA: OWASP Dependency-Check — NuGet package CVE scanning.
    _ = builder.AddDockerfile("dependency-check", "../../../../containers/dependency-check")
           .WithBindMount("../../../../", "/src", isReadOnly: true)
           .WithVolume("scan-dependency-check-output", "/output");

    // SCA + containers: Trivy — filesystem and image vulnerability scanning.
    _ = builder.AddDockerfile("trivy", "../../../../containers/trivy")
           .WithBindMount("/var/run/docker.sock", "/var/run/docker.sock", isReadOnly: true)
           .WithBindMount("../../../../", "/src", isReadOnly: true)
           .WithVolume("scan-trivy-output", "/output");

    // Secret scanning: gitleaks — detect secrets in git history and working tree.
    _ = builder.AddDockerfile("gitleaks", "../../../../containers/gitleaks")
           .WithBindMount("../../../../", "/path", isReadOnly: true)
           .WithVolume("scan-gitleaks-output", "/output");

    // SBOM generation: Syft — produce CycloneDX SBOM from source and images.
    _ = builder.AddDockerfile("syft", "../../../../containers/syft")
           .WithBindMount("/var/run/docker.sock", "/var/run/docker.sock", isReadOnly: true)
           .WithBindMount("../../../../", "/src", isReadOnly: true)
           .WithVolume("scan-syft-output", "/output");

    // SCA: Grype — vulnerability scan against Syft SBOM and filesystem.
    _ = builder.AddDockerfile("grype", "../../../../containers/grype")
           .WithBindMount("/var/run/docker.sock", "/var/run/docker.sock", isReadOnly: true)
           .WithBindMount("../../../../", "/src", isReadOnly: true)
           .WithVolume("scan-grype-output", "/output");

    // Binary analysis: BinSkim — PE/ELF binary security checks on build output.
    _ = builder.AddDockerfile("binskim", "../../../../containers/binskim")
           .WithBindMount("../../../../", "/src", isReadOnly: true)
           .WithVolume("scan-binskim-output", "/output");

    // DAST: Nuclei — template-driven HTTP vulnerability probes.
    _ = builder.AddDockerfile("nuclei", "../../../../containers/nuclei")
           .WithEnvironment("NUCLEI_TARGET", "http://chishiki-mcp:8080")
           .WithReference(mcp)
           .WithVolume("scan-nuclei-output", "/output")
           .WaitFor(mcp);

    // DAST: SQLMap — automated SQL injection detection.
    _ = builder.AddDockerfile("sqlmap", "../../../../containers/sqlmap")
           .WithEnvironment("SQLMAP_TARGET", "http://chishiki-mcp:8080")
           .WithReference(mcp)
           .WithVolume("scan-sqlmap-output", "/output")
           .WaitFor(mcp);

    // DAST: OWASP ZAP — active web application security scanner.
    _ = builder.AddDockerfile("zap", "../../../../containers/zap")
           .WithHttpEndpoint(port: 8090, targetPort: 8090, name: "http");

    // Fuzzing: ffuf — HTTP endpoint fuzzing with common wordlist.
    _ = builder.AddDockerfile("ffuf", "../../../../containers/ffuf")
           .WithEnvironment("FFUF_TARGET", "http://chishiki-mcp:8080/FUZZ")
           .WithReference(mcp)
           .WithVolume("scan-ffuf-output", "/output")
           .WaitFor(mcp);
}

builder.Build().Run();
