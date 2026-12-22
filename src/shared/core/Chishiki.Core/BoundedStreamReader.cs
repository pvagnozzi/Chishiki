// -----------------------------------------------------------------------------
// File:        BoundedStreamReader.cs
// Author:      Piergiorgio Vagnozzi
// Description: Reads untrusted streams with an enforced byte limit.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Buffers;

namespace Chishiki;

/// <summary>Provides cancellable, bounded buffering without trusting content-length headers.</summary>
public static class BoundedStreamReader
{
    /// <summary>Reads the remaining stream contents, leaving the source open.</summary>
    /// <param name="source">The readable source stream.</param>
    /// <param name="maximumBytes">The positive maximum number of bytes accepted.</param>
    /// <param name="cancellationToken">Token observed on every read.</param>
    /// <returns>The buffered content.</returns>
    /// <exception cref="InvalidDataException">The stream exceeds the configured limit.</exception>
    public static async Task<byte[]> ReadAsync(Stream source, int maximumBytes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        cancellationToken.ThrowIfCancellationRequested();
        var buffer = ArrayPool<byte>.Shared.Rent(Math.Min(81920, maximumBytes));
        try
        {
            using var destination = new MemoryStream();
            while (true)
            {
                // Read one byte past the remaining budget to detect oversized/chunked responses.
                var count = (int)Math.Min(buffer.Length, (long)maximumBytes - destination.Length + 1);
                var read = await source.ReadAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    return destination.ToArray();
                }

                if (destination.Length + read > maximumBytes)
                {
                    throw new InvalidDataException("The content exceeds the configured byte limit.");
                }

                destination.Write(buffer, 0, read);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
