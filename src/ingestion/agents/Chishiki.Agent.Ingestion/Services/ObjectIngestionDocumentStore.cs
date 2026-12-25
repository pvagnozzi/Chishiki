// -----------------------------------------------------------------------------
// File:        ObjectIngestionDocumentStore.cs
// Author:      Piergiorgio Vagnozzi
// Description: Extracts tenant/corpus-scoped objects and durably replaces deterministic chunk sets.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Ingestion.Models;
using Chishiki.Ingestion.Documentation.Extraction;

namespace Chishiki.Agent.Ingestion.Services;

/// <summary>Connects trusted ingestion events to scope-isolated object storage and real document extraction.</summary>
/// <param name="objectStore">The durable object backend.</param>
/// <param name="extractor">The bounded text/HTML/PDF extractor.</param>
/// <remarks>Producers must be tenant-authorized and Kafka topics protected by ACLs. SourceUri is a relative documents/ key, not a network URL.</remarks>
public sealed class ObjectIngestionDocumentStore(IObjectStore objectStore, TextDocumentExtractor extractor) : IIngestionDocumentStore
{
    /// <inheritdoc />
    public async Task<string> ReadTextAsync(IngestionEvent document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        _ = ObjectStoreIdentity.ValidateKey(document.SourceUri);
        if (!document.SourceUri.StartsWith("documents/", StringComparison.Ordinal))
            throw new ArgumentException("SourceUri must be a relative documents/ object key.", nameof(document));
        var content = await objectStore.ReadAsync(Scope(document), document.SourceUri,
            TextDocumentExtractor.MaximumBytes, cancellationToken).ConfigureAwait(false);
        return await extractor.ExtractAsync(content, document.MimeType, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task StoreChunksAsync(IngestionEvent document, IReadOnlyList<ChunkMessage> chunks, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(chunks);
        cancellationToken.ThrowIfCancellationRequested();
        if (document.RequestId == Guid.Empty || chunks.Any(chunk => chunk.TenantId != document.TenantId ||
            chunk.CorpusId != document.CorpusId || chunk.DocumentId != document.RequestId) ||
            chunks.Select(chunk => chunk.ChunkId).Distinct(StringComparer.Ordinal).Count() != chunks.Count)
        {
            throw new ArgumentException("Chunks must have unique IDs and belong to the source tenant, corpus and document.", nameof(chunks));
        }

        var content = JsonSerializer.SerializeToUtf8Bytes(chunks);
        if (content.Length > 64 * 1024 * 1024)
            throw new InvalidDataException("Serialized chunks exceed 64 MiB.");
        // Replacing a single complete object avoids stale chunks after a shorter retry/re-ingestion.
        return objectStore.WriteAsync(Scope(document), ChunkKey(document.RequestId), content, "application/json", cancellationToken);
    }

    /// <summary>Builds the unambiguous storage scope used by source uploads and chunk retrieval.</summary>
    /// <param name="document">The authorized event identity.</param>
    /// <returns>The tenant/corpus-isolated logical scope.</returns>
    public static string Scope(IngestionEvent document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return ObjectStoreIdentity.Scope("ingestion", document.TenantId, document.CorpusId);
    }

    /// <summary>Builds the stable key of a document's complete stored chunk set.</summary>
    /// <param name="requestId">The source request identity.</param>
    /// <returns>The relative JSON chunk object key.</returns>
    public static string ChunkKey(Guid requestId) => $"chunks/{requestId:N}.json";
}
