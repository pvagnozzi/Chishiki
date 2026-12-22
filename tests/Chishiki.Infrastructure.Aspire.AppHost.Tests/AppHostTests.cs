// -----------------------------------------------------------------------------
// File:        AppHostTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers Aspire AppHost resource registration with and without the optional security profile.
// Created:     2026-06-10
// Modified:    2026-12-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using NUnit.Framework;

namespace Chishiki.Infrastructure.Aspire.AppHost.Tests;

/// <summary>Provides focused tests for AppHost resource registration and the optional security profile switch.</summary>
[TestFixture]
[NonParallelizable]
public sealed class AppHostTests
{
    /// <summary>Stores environment lock for this type's operations.</summary>
    private static readonly SemaphoreSlim EnvironmentLock = new(1, 1);

    /// <summary>Stores default resource names for this type's operations.</summary>
    private static readonly string[] DefaultResourceNames =
    [
        "chishiki-backend",
        "chishiki-backend-rebuilder",
        "chishiki-mcp",
        "chishiki-mcp-rebuilder",
        "chishiki-vulnerability-host",
        "chishiki-vulnerability-host-rebuilder",
        "chishiki-vulnerability-normalization",
        "chishiki-vulnerability-normalization-rebuilder",
        "grafana",
        "keycloak",
        "loki",
        "otel-collector",
        "seaweedfs",
        "ollama",
        "postgres",
        "prometheus",
        "qdrant",
        "redpanda",
        "redpanda-console",
        "redis",
        "security-imported",
        "security-normalized",
        "security-postgres",
    ];

    /// <summary>Verifies the expected behavior for the “Default Configuration Registers Core Infrastructure Resources And Mcp Host” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DefaultConfigurationRegistersCoreInfrastructureResourcesAndMcpHost()
    {
        var resources = await GetResourceNamesAsync(enableSecurityProfile: false);

        Assert.That(resources, Is.EquivalentTo(DefaultResourceNames));
    }

    /// <summary>Verifies the expected behavior for the “Security Profile Enabled Registers Optional Security Scanning Resources” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task SecurityProfileEnabledRegistersOptionalSecurityScanningResources()
    {
        var resources = await GetResourceNamesAsync(enableSecurityProfile: true);

        Assert.Multiple(() =>
        {
            Assert.That(resources, Does.Contain("semgrep"));
            Assert.That(resources, Does.Contain("sonarqube"));
            Assert.That(resources, Does.Contain("sonarqube-database"));
            Assert.That(resources, Does.Contain("dependency-check"));
            Assert.That(resources, Does.Contain("trivy"));
            Assert.That(resources, Does.Contain("gitleaks"));
            Assert.That(resources, Does.Contain("syft"));
            Assert.That(resources, Does.Contain("grype"));
            Assert.That(resources, Does.Contain("binskim"));
            Assert.That(resources, Does.Contain("nuclei"));
            Assert.That(resources, Does.Contain("sqlmap"));
            Assert.That(resources, Does.Contain("zap"));
            Assert.That(resources, Does.Contain("ffuf"));
            Assert.That(resources, Does.Contain("chishiki-mcp"));
        });
    }

    /// <summary>Verifies that each infrastructure container uses its own Dockerfile context.</summary>
    /// <param name="enableSecurityProfile">Whether to include the optional security scanners.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ContainerResources_Registered_UseMatchingDockerfileContexts(bool enableSecurityProfile)
    {
        await EnvironmentLock.WaitAsync();
        var originalValue = Environment.GetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE");

        try
        {
            Environment.SetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE", enableSecurityProfile ? "true" : null);
            var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Chishiki_Infrastructure_Aspire_AppHost>();
            var containers = builder.Resources.OfType<ContainerResource>().ToArray();

            Assert.That(containers, Is.Not.Empty);
            foreach (var container in containers)
            {
                var build = container.Annotations.OfType<DockerfileBuildAnnotation>().SingleOrDefault();
                Assert.That(build, Is.Not.Null, $"{container.Name} must use a Dockerfile.");
                Assert.That(Path.GetFileName(build!.ContextPath), Is.EqualTo(container.Name));
                Assert.That(File.Exists(build.DockerfilePath), Is.True, $"{container.Name} Dockerfile must exist.");
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE", originalValue);
            EnvironmentLock.Release();
        }
    }

    /// <summary>Verifies the Keycloak database resource and dependency for each configuration.</summary>
    /// <param name="external">Whether the external database is explicitly selected.</param>
    /// <param name="kubernetes">Whether the Kubernetes deployment target is selected.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task KeycloakDatabase_Configuration_SelectsExpectedResource(bool external, bool kubernetes)
    {
        await EnvironmentLock.WaitAsync();
        var originalExternal = Environment.GetEnvironmentVariable("CHISHIKI_KEYCLOAK_EXTERNAL_DATABASE");
        var originalTarget = Environment.GetEnvironmentVariable("CHISHIKI_DEPLOYMENT_TARGET");

        try
        {
            Environment.SetEnvironmentVariable("CHISHIKI_KEYCLOAK_EXTERNAL_DATABASE", external ? "true" : null);
            Environment.SetEnvironmentVariable("CHISHIKI_DEPLOYMENT_TARGET", kubernetes ? "kubernetes" : null);
            var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Chishiki_Infrastructure_Aspire_AppHost>();
            var keycloak = builder.Resources.OfType<ContainerResource>().Single(resource => resource.Name == "keycloak");
            var postgres = builder.Resources.OfType<PostgresServerResource>()
                .SingleOrDefault(resource => resource.Name == "postgres");
            var databaseUrl = builder.Resources.OfType<ParameterResource>()
                .SingleOrDefault(resource => resource.Name == "keycloak-database-url");

            if (external || kubernetes)
            {
                Assert.That(postgres, Is.Null);
                Assert.That(databaseUrl, Is.Not.Null);
                Assert.That(keycloak.Annotations.OfType<WaitAnnotation>()
                    .Any(annotation => annotation.Resource.Name == "postgres"), Is.False);
            }
            else
            {
                Assert.That(postgres, Is.Not.Null);
                Assert.That(databaseUrl, Is.Null);
                Assert.That(postgres!.Annotations.OfType<HealthCheckAnnotation>(), Is.Not.Empty);
                Assert.That(postgres.Annotations.OfType<ContainerMountAnnotation>()
                    .Any(mount => mount.Source == "postgres-keycloak-data" &&
                        mount.Target == "/var/lib/postgresql/data"), Is.True);
                Assert.That(keycloak.Annotations.OfType<WaitAnnotation>()
                    .Any(annotation => annotation.Resource == postgres), Is.True);
                Assert.That(postgres.PasswordParameter, Is.Not.Null);
                Assert.That(postgres.PasswordParameter!.Secret, Is.True);
                await using var application = builder.Build();
                var context = new global::Aspire.Hosting.DistributedApplicationExecutionContext(
                    new global::Aspire.Hosting.DistributedApplicationExecutionContextOptions(
                        global::Aspire.Hosting.DistributedApplicationOperation.Publish)
                    { Services = application.Services });
                var keycloakConfiguration = await ExecutionConfigurationBuilder.Create(keycloak)
                    .WithEnvironmentVariablesConfig().BuildAsync(context);
                var postgresConfiguration = await ExecutionConfigurationBuilder.Create(postgres)
                    .WithEnvironmentVariablesConfig().BuildAsync(context);
                Assert.That(keycloakConfiguration.Exception, Is.Null);
                Assert.That(postgresConfiguration.Exception, Is.Null);
                Assert.That(keycloakConfiguration.EnvironmentVariables.Single(item => item.Key == "KC_DB_URL").Value,
                    Is.EqualTo("jdbc:postgresql://postgres:5432/keycloak"));
                Assert.That(postgresConfiguration.EnvironmentVariables.Single(item => item.Key == "POSTGRES_DB").Value,
                    Is.EqualTo("keycloak"));
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("CHISHIKI_KEYCLOAK_EXTERNAL_DATABASE", originalExternal);
            Environment.SetEnvironmentVariable("CHISHIKI_DEPLOYMENT_TARGET", originalTarget);
            EnvironmentLock.Release();
        }
    }

    /// <summary>Verifies that stateful Kubernetes workloads bind their named persistent volumes.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task KubernetesTarget_StatefulWorkloads_BindPersistentVolumes()
    {
        await EnvironmentLock.WaitAsync();
        var originalTarget = Environment.GetEnvironmentVariable("CHISHIKI_DEPLOYMENT_TARGET");
        var originalProfile = Environment.GetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE");

        try
        {
            Environment.SetEnvironmentVariable("CHISHIKI_DEPLOYMENT_TARGET", "kubernetes");
            Environment.SetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE", "true");
            var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Chishiki_Infrastructure_Aspire_AppHost>();
            var expected = new Dictionary<string, string[]>
            {
                ["prometheus"] = ["prometheus-data"],
                ["grafana"] = ["grafana-data"],
                ["qdrant"] = ["qdrant-data", "qdrant-snapshots"],
                ["ollama"] = ["ollama-data"],
                ["redpanda"] = ["redpanda-data"],
                ["seaweedfs"] = ["seaweedfs-data"],
                ["security-postgres"] = ["postgres-security-data"],
                ["redis"] = ["redis-data"],
                ["sonarqube"] = ["sonarqube-data", "sonarqube-logs", "sonarqube-extensions"],
            };

            foreach (var (name, volumes) in expected)
            {
                var resource = builder.Resources.OfType<ContainerResource>().Single(container => container.Name == name);
                var mounts = resource.Annotations.OfType<ContainerMountAnnotation>().Select(mount => mount.Source);
                var bindings = resource.Annotations.Count(annotation =>
                    annotation.GetType().Name == "KubernetesPersistentVolumeBindingAnnotation");
                Assert.That(mounts, Is.EquivalentTo(volumes), $"{name} must mount its persistent volumes.");
                Assert.That(bindings, Is.EqualTo(volumes.Length), $"{name} must bind its persistent volumes.");
            }

        }
        finally
        {
            Environment.SetEnvironmentVariable("CHISHIKI_DEPLOYMENT_TARGET", originalTarget);
            Environment.SetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE", originalProfile);
            EnvironmentLock.Release();
        }
    }

    /// <summary>Performs the get resource names async operation using the supplied arguments.</summary>
    /// <param name="enableSecurityProfile">The enable security profile argument.</param>
    /// <returns>The operation result as Task&lt;string[]&gt;.</returns>
    private static async Task<string[]> GetResourceNamesAsync(bool enableSecurityProfile)
    {
        await EnvironmentLock.WaitAsync();
        var originalValue = Environment.GetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE");

        try
        {
            Environment.SetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE", enableSecurityProfile ? "true" : null);

            var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Chishiki_Infrastructure_Aspire_AppHost>();

            return builder.Resources
                .Where(resource => resource.Name != "__dotnet-project-build" && resource is not ParameterResource)
                .Select(resource => resource.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
        }
        finally
        {
            Environment.SetEnvironmentVariable("CHISHIKI_SECURITY_PROFILE", originalValue);
            EnvironmentLock.Release();
        }
    }
}
