// -----------------------------------------------------------------------------
// File:        DocumentIngestionProcessor.cs
// Author:      Piergiorgio Vagnozzi
// Description: Extracts real document text and persists deterministic chunks before completion.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Ingestion.Models;
using Chishiki.Agent.Ingestion.Options;
using Microsoft.Extensions.Options;

namespace Chishiki.Agent.Ingestion.Services;

/// <summary>Processes source documents independently of the Kafka transport.</summary>
/// <param name="store">The required tenant-aware document and chunk store.</param>
/// <param name="options">The validated chunking settings.</param>
public sealed class DocumentIngestionProcessor(IIngestionDocumentStore store, IOptions<IngestionOptions> options)
{
    /// <summary>Extracts, chunks and durably persists a document before returning completion.</summary>
    /// <param name="document">The document ingestion event.</param>
    /// <param name="cancellationToken">Token observed across extraction and storage.</param>
    /// <returns>A completion notification suitable for publication after successful storage.</returns>
    public async Task<IngestionCompletedEvent> ProcessAsync(IngestionEvent document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(document.TenantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(document.CorpusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(document.SourceUri);
        if (document.RequestId == Guid.Empty)
            throw new ArgumentException("A document request ID is required.", nameof(document));
        cancellationToken.ThrowIfCancellationRequested();
        var text = await store.ReadTextAsync(document, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidDataException("Document extraction returned no text.");
        var settings = options.Value;
        var textChunks = TextChunker.Split(text, settings.ChunkSize, settings.ChunkOverlap, cancellationToken);
        var chunks = textChunks.Select((chunk, index) => new ChunkMessage(
            $"{document.RequestId:N}_{index}", document.TenantId, document.CorpusId, document.RequestId,
            index, chunk, new Dictionary<string, string>
            {
                ["SourceUri"] = document.SourceUri,
                ["FileName"] = document.FileName,
                ["MimeType"] = document.MimeType
            })).ToArray();
        await store.StoreChunksAsync(document, chunks, cancellationToken).ConfigureAwait(false);
        return new IngestionCompletedEvent(document.RequestId, document.TenantId, document.CorpusId,
            chunks.Length, DateTimeOffset.UtcNow);
    }
}
