// -----------------------------------------------------------------------------
// File:        IRagGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain interface for RAG (Retrieval-Augmented Generation) queries.
// Created:     2026-07-20
// Modified:    2026-07-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Orleans.Contracts.Models;

namespace Chishiki.Orleans.Contracts.Interfaces;

/// <summary>
/// Executes RAG queries against the vector store and returns an augmented answer.
/// This grain is stateless — all state lives in Qdrant and PostgreSQL.
/// </summary>
/// <remarks>Keyed by corpus/tenant identifier (string).</remarks>
[Alias("IRagGrain")]
public interface IRagGrain : IGrainWithStringKey
{
    /// <summary>Queries the knowledge base and returns a generated answer with source references.</summary>
    /// <param name="question">The natural-language question to answer.</param>
    /// <param name="topK">Number of relevant chunks to retrieve before generation.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A <see cref="RagResult"/> with the generated answer and source IDs.</returns>
    [Alias("Query")]
    Task<RagResult> QueryAsync(string question, int topK = 5, CancellationToken cancellationToken = default);

    /// <summary>Ingests a text chunk into the vector store for future retrieval.</summary>
    /// <param name="chunkId">Unique identifier for this chunk.</param>
    /// <param name="text">The text content to embed and store.</param>
    /// <param name="metadata">Optional key-value metadata attached to the chunk.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("IngestChunk")]
    Task IngestChunkAsync(string chunkId, string text, IReadOnlyDictionary<string, string>? metadata = null, CancellationToken cancellationToken = default);

    /// <summary>Removes a previously ingested chunk from the vector store.</summary>
    /// <param name="chunkId">Identifier of the chunk to remove.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("RemoveChunk")]
    Task RemoveChunkAsync(string chunkId, CancellationToken cancellationToken = default);
}
