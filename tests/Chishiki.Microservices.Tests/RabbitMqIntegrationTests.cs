// -----------------------------------------------------------------------------
// File:        RabbitMqIntegrationTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exercises delayed redelivery outside a real PostgreSQL inbox/outbox.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Security.Vulnerability.Microservices;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace Chishiki.Microservices.Tests;

/// <summary>Requires disposable PostgreSQL and RabbitMQ with the delayed-message-exchange plugin.</summary>
[Explicit("Requires CHISHIKI_TEST_RABBITMQ, CHISHIKI_TEST_RABBITMQ_USER, CHISHIKI_TEST_RABBITMQ_PASSWORD and CHISHIKI_TEST_MESSAGING_POSTGRES.")]
public sealed class RabbitMqIntegrationTests
{
    /// <summary>A rate-limited message is actually consumed again, not suppressed by its original inbox identity.</summary>
    [Test]
    public async Task RateLimitedMessageRedeliversOutsideInbox()
    {
        var connection = Required("CHISHIKI_TEST_MESSAGING_POSTGRES");
        var address = new Uri(Required("CHISHIKI_TEST_RABBITMQ"));
        var user = Required("CHISHIKI_TEST_RABBITMQ_USER");
        var password = Required("CHISHIKI_TEST_RABBITMQ_PASSWORD");
        var services = new ServiceCollection();
        _ = services.AddSingleton<ProbeAttempts>();
        _ = services.AddDbContext<IngestionDbContext>(options => options.UseNpgsql(connection));
        _ = services.AddMassTransitTestHarness(bus =>
        {
            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("test-" + Guid.NewGuid().ToString("N"), false));
            _ = bus.AddConsumer<RateProbeConsumer>();
            bus.AddDelayedMessageScheduler();
            bus.AddEntityFrameworkOutbox<IngestionDbContext>(outbox => outbox.UsePostgres());
            bus.AddConfigureEndpointsCallback((context, _, endpoint) =>
            {
                endpoint.UseDelayedRedelivery(retry => retry.SetRetryPolicy(_ => new ProviderRetryPolicy()));
                endpoint.UseEntityFrameworkOutbox<IngestionDbContext>(context);
            });
            bus.UsingRabbitMq((context, transport) =>
            {
                transport.Host(address, host => { host.Username(user); host.Password(password); });
                transport.UseDelayedMessageScheduler();
                transport.ConfigureEndpoints(context);
            });
        });
        await using var provider = services.BuildServiceProvider(true);
        await using (var scope = provider.CreateAsyncScope())
            _ = await scope.ServiceProvider.GetRequiredService<IngestionDbContext>().Database.EnsureCreatedAsync();
        var harness = provider.GetRequiredService<ITestHarness>();
        harness.TestTimeout = TimeSpan.FromSeconds(40);
        await harness.Start();
        await harness.Bus.Publish(new RateProbe(Guid.NewGuid()));
        await provider.GetRequiredService<ProbeAttempts>().Completed.Task.WaitAsync(TimeSpan.FromSeconds(35));
        Assert.That(provider.GetRequiredService<ProbeAttempts>().Count, Is.EqualTo(2));
    }

    private static string Required(string name) => Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException($"Set {name} to disposable integration infrastructure.");
}

/// <summary>Test-only rate-limit probe.</summary>
/// <param name="CorrelationId">Unique probe identity.</param>
public sealed record RateProbe(Guid CorrelationId);

/// <summary>Tracks probe delivery attempts.</summary>
public sealed class ProbeAttempts
{
    private int _count;
    /// <summary>Gets the attempt count.</summary>
    public int Count => Volatile.Read(ref _count);
    /// <summary>Atomically records another delivery attempt.</summary>
    /// <returns>The updated attempt count.</returns>
    public int Increment() => Interlocked.Increment(ref _count);
    /// <summary>Gets the completion signal.</summary>
    public TaskCompletionSource Completed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

/// <summary>Fails once with a provider cooldown and succeeds on redelivery.</summary>
/// <param name="attempts">Shared attempt counter.</param>
/// <param name="logger">Test diagnostics.</param>
public sealed class RateProbeConsumer(ProbeAttempts attempts, ILogger<RateProbeConsumer> logger)
    : ReliableConsumer<RateProbe>(logger)
{
    /// <inheritdoc />
    protected override Task HandleAsync(ConsumeContext<RateProbe> context)
    {
        if (attempts.Increment() == 1)
            throw new RateLimitException(TimeSpan.FromSeconds(1));
        _ = attempts.Completed.TrySetResult();
        return Task.CompletedTask;
    }
}
