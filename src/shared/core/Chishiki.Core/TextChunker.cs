// -----------------------------------------------------------------------------
// File:        TextChunker.cs
// Author:      Piergiorgio Vagnozzi
// Description: Provides validated overlapping word windows for document ingestion.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki;

/// <summary>Splits plain text into word-based chunks independently of ingestion infrastructure.</summary>
public static class TextChunker
{
    /// <summary>Builds overlapping windows using all whitespace characters as word separators.</summary>
    /// <param name="text">The plain text to chunk.</param>
    /// <param name="chunkSize">The positive maximum number of words per chunk.</param>
    /// <param name="overlap">The nonnegative overlap, strictly smaller than the chunk size.</param>
    /// <param name="cancellationToken">Token observed before and during processing.</param>
    /// <returns>Ordered chunks with normalized space separators.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The chunk size or overlap is invalid.</exception>
    public static IReadOnlyList<string> Split(string text, int chunkSize, int overlap,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSize);
        if (overlap < 0 || overlap >= chunkSize)
        {
            throw new ArgumentOutOfRangeException(nameof(overlap));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var chunks = new List<string>();
        for (var start = 0; start < words.Length;)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var count = Math.Min(chunkSize, words.Length - start);
            // Join directly from the existing array, without allocating a range array per chunk.
            chunks.Add(string.Join(" ", words, start, count));
            if (count == words.Length - start)
                break;
            start += chunkSize - overlap;
        }
        return chunks;
    }
}
