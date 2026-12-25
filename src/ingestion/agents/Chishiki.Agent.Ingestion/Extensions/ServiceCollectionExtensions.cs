// -----------------------------------------------------------------------------
// File:        ServiceCollectionExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI registration extension for the Chishiki ingestion pipeline services.
// Created:     2026-07-20
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Ingestion.Options;
using Chishiki.Agent.Ingestion.Services;
using Chishiki.Ingestion.Documentation.Extraction;
using Chishiki.Storage.Minio;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chishiki.Agent.Ingestion.Extensions;

/// <summary>Provides DI registration for the Chishiki ingestion pipeline.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the ingestion pipeline services: options binding, chunking service,
    /// and the Kafka consumer background worker.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The application configuration used to bind <see cref="IngestionOptions"/>.</param>
    /// <returns>The same <paramref name="services"/> for chaining.</returns>
    /// <remarks>Register an application-owned singleton IIngestionDocumentStore before starting the host.
    /// Missing storage integration fails dependency resolution rather than ingesting placeholder text.</remarks>
    public static IServiceCollection AddChishikiIngestion(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        _ = services.AddOptions<IngestionOptions>().Bind(configuration.GetSection("Ingestion"))
            .Validate(settings => settings.ChunkSize > 0 && settings.ChunkOverlap >= 0
                && settings.ChunkOverlap < settings.ChunkSize, "Chunk overlap must be smaller than a positive chunk size.")
            .ValidateOnStart();
        _ = services.AddSingleton<DocumentIngestionProcessor>();
        _ = services.AddSingleton<ChunkingService>();
        _ = services.AddHostedService<IngestionWorker>();
        return services;
    }

    /// <summary>Registers the complete S3-backed text/HTML/PDF ingestion worker with validated configuration.</summary>
    /// <param name="services">The application services.</param>
    /// <param name="configuration">The Ingestion and ObjectStorage application settings.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMinioChishikiIngestion(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        _ = services.AddMinioObjectStore(configuration.GetSection("ObjectStorage"));
        _ = services.AddSingleton<TextDocumentExtractor>();
        _ = services.AddSingleton<IIngestionDocumentStore, ObjectIngestionDocumentStore>();
        return services.AddChishikiIngestion(configuration);
    }
}
