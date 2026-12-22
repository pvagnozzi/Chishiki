// -----------------------------------------------------------------------------
// File:        SiloHostExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Extension methods to configure and add the Chishiki Orleans Silo to the host.
// Created:     2026-07-20
// Modified:    2026-07-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans.Configuration;
using StackExchange.Redis;

namespace Chishiki.Orleans.Silo;

/// <summary>Provides extension methods to register the Chishiki Orleans silo with the .NET generic host.</summary>
public static class SiloHostExtensions
{
    /// <summary>Adds Orleans silo services to the host builder with Chishiki-standard configuration.</summary>
    /// <param name="builder">The host builder to configure.</param>
    /// <param name="configuration">Application configuration used to read connection strings.</param>
    /// <returns>The same host builder for chaining.</returns>
    public static IHostBuilder AddChishikiSilo(this IHostBuilder builder, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configuration);

        var redisConnection = configuration.GetConnectionString("Redis") ?? "redis:6379";
        var redisOptions = ConfigurationOptions.Parse(redisConnection);

        return builder.UseOrleans(silo => _ = silo
                // ── Cluster membership (Redis) ────────────────────────────────
                .UseRedisClustering(options =>
                    options.ConfigurationOptions = redisOptions)

                // ── Grain persistence (Redis — "Default" storage provider) ────
                .AddRedisGrainStorage("Default", options =>
                    options.ConfigurationOptions = redisOptions)

                // ── Reminders (Redis) ─────────────────────────────────────────
                .UseRedisReminderService(options =>
                    options.ConfigurationOptions = redisOptions)

                // ── In-memory streams (dev/test; swap for Kafka in production) ─
                .AddMemoryStreams("default-stream")

                // ── Cluster identity ──────────────────────────────────────────
                .ConfigureServices(services =>
                    services.Configure<ClusterOptions>(opts =>
                    {
                        opts.ClusterId = "chishiki-cluster";
                        opts.ServiceId = "chishiki";
                    }))

                // ── Silo endpoints ────────────────────────────────────────────
                .ConfigureEndpoints(siloPort: 11111, gatewayPort: 30000)

                // ── Logging ───────────────────────────────────────────────────
                .ConfigureLogging(logging => logging.AddConsole()));
    }
}
