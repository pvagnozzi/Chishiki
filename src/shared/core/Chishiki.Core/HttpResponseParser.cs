// -----------------------------------------------------------------------------
// File:        HttpResponseParser.cs
// Author:      Piergiorgio Vagnozzi
// Description: Provides shared HTTP response body, JSON and event-stream parsing.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Chishiki;

/// <summary>Parses HTTP response bodies without owning the response or changing transport policy.</summary>
public static class HttpResponseParser
{
    /// <summary>Reads a body while enforcing a limit on actual bytes, not just declared length.</summary>
    /// <param name="response">The caller-owned response.</param>
    /// <param name="maximumBytes">The positive maximum body length.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The bounded response bytes.</returns>
    /// <exception cref="InvalidDataException">The response exceeds the byte limit.</exception>
    public static async Task<byte[]> ReadBytesAsync(HttpResponseMessage response, int maximumBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        if (response.Content.Headers.ContentLength > maximumBytes)
        {
            throw new InvalidDataException("The response exceeds the configured byte limit.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await BoundedStreamReader.ReadAsync(stream, maximumBytes, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Parses a streamed JSON body, preserving caller-owned HTTP status policy.</summary>
    /// <param name="response">The caller-owned response.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A JSON document that the caller must dispose.</returns>
    public static async Task<JsonDocument> ReadDocumentAsync(HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Deserializes a streamed JSON body using the caller's schema and options.</summary>
    /// <typeparam name="T">The response schema.</typeparam>
    /// <param name="response">The caller-owned response.</param>
    /// <param name="options">Optional serializer settings.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The deserialized value, including null when the JSON payload is null.</returns>
    public static async Task<T?> ReadJsonAsync<T>(HttpResponseMessage response, JsonSerializerOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await JsonSerializer.DeserializeAsync<T>(stream, options, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads SSE data lines, stopping at the provider's optional completion marker.</summary>
    /// <param name="response">The caller-owned response.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Data payloads without SSE field prefixes.</returns>
    /// <remarks>Retains the provider protocol's line-oriented payload behavior.</remarks>
    public static async IAsyncEnumerable<string> ReadSseAsync(HttpResponseMessage response,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream);
        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
                yield break;
            if (!line.StartsWith("data:", StringComparison.Ordinal))
                continue;
            var data = line[5..];
            if (data.StartsWith(' '))
                data = data[1..];
            if (data == "[DONE]")
                yield break;
            yield return data;
        }
    }
}
