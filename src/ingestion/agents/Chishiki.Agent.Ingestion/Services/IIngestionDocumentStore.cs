// -----------------------------------------------------------------------------
// File:        IIngestionDocumentStore.cs
// Author:      Piergiorgio Vagnozzi
// Description: Defines tenant-aware document extraction and idempotent chunk persistence.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Ingestion.Models;

namespace Chishiki.Agent.Ingestion.Services;

/// <summary>Connects ingestion to an application-owned document and chunk store.</summary>
/// <remarks>Implementations must authorize tenant access, bound document reads and upsert chunks by ChunkId.</remarks>
public interface IIngestionDocumentStore
{
    /// <summary>Loads and extracts the actual source document as plain text.</summary>
    /// <param name="document">The tenant-scoped source identity and media type.</param>
    /// <param name="cancellationToken">Token observed during extraction.</param>
    /// <returns>Extracted source text, never placeholder data.</returns>
    Task<string> ReadTextAsync(IngestionEvent document, CancellationToken cancellationToken = default);

    /// <summary>Persists all chunks durably and idempotently before acknowledging the source event.</summary>
    /// <param name="document">The tenant-scoped document identity.</param>
    /// <param name="chunks">The ordered chunks, with stable identifiers across retries.</param>
    /// <param name="cancellationToken">Token observed during persistence.</param>
    /// <returns>A task completing only after durable persistence succeeds.</returns>
    Task StoreChunksAsync(IngestionEvent document, IReadOnlyList<ChunkMessage> chunks, CancellationToken cancellationToken = default);
}
