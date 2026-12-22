// -----------------------------------------------------------------------------
// File:        DocumentIngestionProcessorTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies real extraction, durable persistence and deterministic retry identities.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Ingestion.Models;
using Chishiki.Agent.Ingestion.Options;
using Chishiki.Agent.Ingestion.Services;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Chishiki.Agent.Ingestion.Tests;

/// <summary>Exercises processing without a Kafka broker or an external document store.</summary>
[TestFixture]
public sealed class DocumentIngestionProcessorTests
{
    /// <summary>Uses real extracted text and preserves stable chunk IDs on retry.</summary>
    [Test]
    public async Task ExtractsAndPersistsBeforeReturningCompletion()
    {
        var store = new MemoryDocumentStore();
        var processor = Create(store);
        var document = Document();
        var completed = await processor.ProcessAsync(document);
        Assert.That(store.Chunks, Has.Count.EqualTo(2));
        Assert.That(store.Chunks[0].Text, Is.EqualTo("actual source text"));
        Assert.That(completed.ChunkCount, Is.EqualTo(store.Chunks.Count));
        var ids = store.Chunks.Select(chunk => chunk.ChunkId).ToArray();
        await processor.ProcessAsync(document);
        Assert.That(store.Chunks.Select(chunk => chunk.ChunkId), Is.EqualTo(ids));
        Assert.That(store.Chunks.All(chunk => chunk.TenantId == document.TenantId), Is.True);
    }

    /// <summary>Does not acknowledge completion after failed storage.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task PersistenceFailureIsPropagated()
    {
        var store = new MemoryDocumentStore { FailStorage = true };
        await Assert.ThrowsAsync<IOException>(() => Create(store).ProcessAsync(Document()));
    }

    /// <summary>Rejects failed or empty extraction instead of fabricating document text.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task EmptyExtractionIsRejected()
    {
        var store = new MemoryDocumentStore { Text = " " };
        await Assert.ThrowsAsync<InvalidDataException>(() => Create(store).ProcessAsync(Document()));
        Assert.That(store.Chunks, Is.Empty);
    }

    /// <summary>Observes cancellation before extraction and persistence.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task CancellationStopsProcessing()
    {
        var store = new MemoryDocumentStore();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => Create(store).ProcessAsync(Document(), cancellation.Token));
        Assert.That(store.Chunks, Is.Empty);
    }

    /// <summary>Rejects requests without stable document identity.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task EmptyRequestIdentityIsRejected() =>
        await Assert.ThrowsAsync<ArgumentException>(() => Create(new MemoryDocumentStore()).ProcessAsync(Document() with { RequestId = Guid.Empty }));

    /// <summary>Creates processing settings with overlapping windows.</summary>
    private static DocumentIngestionProcessor Create(MemoryDocumentStore store) =>
        new(store, Microsoft.Extensions.Options.Options.Create(new IngestionOptions { ChunkSize = 3, ChunkOverlap = 1 }));

    /// <summary>Creates a tenant-scoped document event.</summary>
    private static IngestionEvent Document() => new(Guid.NewGuid(), "tenant", "corpus", "object-key", "text/plain", "guide", DateTimeOffset.UtcNow);

    /// <summary>Models extraction and persistence without external I/O.</summary>
    private sealed class MemoryDocumentStore : IIngestionDocumentStore
    {
        /// <summary>Gets or sets actual extracted source text.</summary>
        public string Text { get; init; } = "actual source text for ingestion";
        /// <summary>Gets or sets whether durable persistence fails.</summary>
        public bool FailStorage { get; init; }
        /// <summary>Gets the last successfully persisted chunk collection.</summary>
        public IReadOnlyList<ChunkMessage> Chunks { get; private set; } = [];
        /// <inheritdoc />
        public Task<string> ReadTextAsync(IngestionEvent document, CancellationToken cancellationToken = default) => Task.FromResult(Text);
        /// <inheritdoc />
        public Task StoreChunksAsync(IngestionEvent document, IReadOnlyList<ChunkMessage> chunks, CancellationToken cancellationToken = default)
        {
            if (FailStorage)
                throw new IOException("Persistence unavailable.");
            Chunks = chunks;
            return Task.CompletedTask;
        }
    }
}
