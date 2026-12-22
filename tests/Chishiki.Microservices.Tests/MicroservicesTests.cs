// -----------------------------------------------------------------------------
// File:        MicroservicesTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies cooldowns, persisted models and source saga transitions.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using Chishiki.Microservices;
using Chishiki.Security.Vulnerability.Microservices;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Chishiki.Microservices.Tests;

/// <summary>Exercises shared reliability and ingestion saga foundations without live provider credentials.</summary>
public sealed class MicroservicesTests
{
    /// <summary>Only recoverable HTTP statuses are retried.</summary>
    [TestCase(HttpStatusCode.TooManyRequests, true)]
    [TestCase(HttpStatusCode.ServiceUnavailable, true)]
    [TestCase(HttpStatusCode.RequestTimeout, true)]
    [TestCase(HttpStatusCode.BadRequest, false)]
    [TestCase(HttpStatusCode.Unauthorized, false)]
    [TestCase(HttpStatusCode.Forbidden, false)]
    public void ClassifiesHttpFailures(HttpStatusCode status, bool expected) =>
        Assert.That(RetryPolicy.IsTransient(new HttpRequestException("", null, status)), Is.EqualTo(expected));

    /// <summary>Long provider cooldowns are not shortened by the exponential backoff cap.</summary>
    [Test]
    public void HonorsProviderCooldown() => Assert.That(RetryPolicy.Delay(1,
        new RateLimitException(TimeSpan.FromHours(2))), Is.GreaterThanOrEqualTo(TimeSpan.FromHours(2)));

    /// <summary>Both quota reset and Retry-After are respected.</summary>
    [Test]
    public void ChoosesLongestAdvertisedCooldown()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        var now = DateTimeOffset.FromUnixTimeSeconds(1000);
        response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(10));
        response.Headers.Add("X-RateLimit-Reset", "1100");
        Assert.That(RateLimitHandler.GetCooldown(response, now), Is.EqualTo(TimeSpan.FromSeconds(101)));
    }

    /// <summary>Malformed quota headers use a conservative fallback.</summary>
    [Test]
    public void InvalidResetUsesFallback()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.Add("X-RateLimit-Reset", "invalid");
        Assert.That(RateLimitHandler.GetCooldown(response, DateTimeOffset.UtcNow), Is.EqualTo(TimeSpan.FromMinutes(1)));
    }

    /// <summary>Source identities remain stable while distinct sources remain isolated.</summary>
    [Test]
    public void SourceCorrelationIsStable()
    {
        Assert.That(SourceIdentity.For("nvd"), Is.EqualTo(SourceIdentity.For("nvd")));
        Assert.That(SourceIdentity.For("nvd"), Is.Not.EqualTo(SourceIdentity.For("osv")));
    }

    /// <summary>The deployable PostgreSQL model includes saga state and inbox/outbox storage.</summary>
    [Test]
    public void BuildsPostgresModel()
    {
        using var context = new IngestionDbContext(new DbContextOptionsBuilder<IngestionDbContext>()
            .UseNpgsql("Host=localhost;Database=model_only").Options);
        var script = context.Database.GenerateCreateScript();
        Assert.That(script, Does.Contain("InboxState").And.Contain("OutboxMessage").And.Contain("IngestionState"));
    }

    /// <summary>Duplicate and old-run block events cannot advance the durable workflow.</summary>
    [Test]
    public async Task SagaIgnoresDuplicateAndStaleBlocks()
    {
        await using var provider = new ServiceCollection().AddMassTransitTestHarness(bus =>
            bus.AddSagaStateMachine<IngestionSaga, IngestionState>().InMemoryRepository()).BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        harness.TestTimeout = TimeSpan.FromSeconds(10);
        await harness.Start();
        var saga = harness.GetSagaStateMachineHarness<IngestionSaga, IngestionState>();
        var id = SourceIdentity.For("nvd");
        var run = Guid.NewGuid();
        await harness.Bus.Publish(new StartIngestion(id, "nvd", run));
        Assert.That(await saga.Exists(id, machine => machine.Running), Is.Not.Null);
        await harness.Bus.Publish(new BlockImported(id, 0, "next", "frozen", run));
        Assert.That(await harness.Published.Any<ImportBlock>(message => message.Context.Message.Block == 1), Is.True);
        await harness.Bus.Publish(new BlockImported(id, 0, null, "frozen", run));
        await harness.Bus.Publish(new BlockImported(id, 1, null, "frozen", Guid.NewGuid()));
        await harness.Bus.Publish(new BlockImported(id, 1, null, "frozen", run));
        Assert.That(await saga.Exists(id, machine => machine.Completed), Is.Not.Null);
        await harness.Bus.Publish(new StartIngestion(id, "nvd", run));
        var nextRun = Guid.NewGuid();
        await harness.Bus.Publish(new StartIngestion(id, "nvd", nextRun));
        Assert.That(await saga.Exists(id, machine => machine.Running), Is.Not.Null);
        await harness.Bus.Publish<Fault<ImportBlock>>(new
        {
            Message = new ImportBlock(id, "nvd", 0, null, null, nextRun)
        });
        Assert.That(await saga.Exists(id, machine => machine.Failed), Is.Not.Null);
    }
}
