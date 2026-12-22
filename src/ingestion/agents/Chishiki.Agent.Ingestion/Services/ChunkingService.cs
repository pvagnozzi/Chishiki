// -----------------------------------------------------------------------------
// File:        ChunkingService.cs
// Author:      Piergiorgio Vagnozzi
// Description: Splits document text into overlapping word-based chunks for embedding.
// Created:     2026-07-20
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Agent.Ingestion.Services;

/// <summary>Provides text chunking by splitting input into overlapping windows of words.</summary>
internal sealed class ChunkingService
{
    /// <summary>
    /// Splits the given text into overlapping chunks of approximately <paramref name="chunkSize"/> words,
    /// with <paramref name="overlap"/> words shared between consecutive chunks.
    /// </summary>
    /// <param name="text">The source text to split.</param>
    /// <param name="chunkSize">Target number of words per chunk.</param>
    /// <param name="overlap">Number of words overlapping between consecutive chunks.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>An ordered read-only list of chunk strings.</returns>
#pragma warning disable CA1822 // ChunkingService is intentionally registered with DI; method has no instance state by design
    public Task<IReadOnlyList<string>> ChunkTextAsync(
        string text,
        int chunkSize,
        int overlap,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(TextChunker.Split(text, chunkSize, overlap, cancellationToken));
    }
}
