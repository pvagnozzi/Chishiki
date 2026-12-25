// -----------------------------------------------------------------------------
// File:        HttpResponseParserTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies shared HTTP body, JSON and SSE parsing behavior.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Text.Json;
using NUnit.Framework;

namespace Chishiki.Core.Tests;

/// <summary>Exercises HTTP parsing independently of transport and status policy.</summary>
[TestFixture]
public sealed class HttpResponseParserTests
{
    /// <summary>Stores the expected line-oriented event payloads.</summary>
    private static readonly string[] ExpectedSsePayloads = ["first", "second", ""];
    /// <summary>Verifies that exact-limit bodies are accepted without checking response status.</summary>
    [Test]
    public async Task ReadBytesAsync_ExactLimit_PreservesStatusPolicy()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent("test") };
        Assert.That(await HttpResponseParser.ReadBytesAsync(response, 4), Is.EqualTo("test"u8.ToArray()));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    /// <summary>Verifies that actual body bytes are limited even if the declared size is false.</summary>
    [Test]
    public void ReadBytesAsync_FalseContentLength_RejectsOversizeBody()
    {
        using var response = new HttpResponseMessage { Content = new StringContent("oversized") };
        response.Content.Headers.ContentLength = 1;
        _ = Assert.ThrowsAsync<InvalidDataException>(async () => await HttpResponseParser.ReadBytesAsync(response, 4));
    }

    /// <summary>Verifies that document parsing returns caller-owned JSON.</summary>
    [Test]
    public async Task ReadDocumentAsync_ValidBody_ReturnsDocument()
    {
        using var response = new HttpResponseMessage { Content = new StringContent("{\"value\":42}") };
        using var document = await HttpResponseParser.ReadDocumentAsync(response);
        Assert.That(document.RootElement.GetProperty("value").GetInt32(), Is.EqualTo(42));
    }

    /// <summary>Verifies that JSON options are preserved and JSON null remains null.</summary>
    [Test]
    public async Task ReadJsonAsync_CustomOptionsAndNull_PreservesSemantics()
    {
        using var response = new HttpResponseMessage { Content = new StringContent("{\"value\":42}") };
        var result = await HttpResponseParser.ReadJsonAsync<Payload>(response,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.That(result?.Value, Is.EqualTo(42));
        using var empty = new HttpResponseMessage { Content = new StringContent("null") };
        Assert.That(await HttpResponseParser.ReadJsonAsync<Payload>(empty), Is.Null);
    }

    /// <summary>Verifies event filtering, optional spaces, empty payloads and the completion marker.</summary>
    [Test]
    public async Task ReadSseAsync_DataAndDone_YieldsOnlyPayloads()
    {
        using var response = new HttpResponseMessage
        {
            Content = new StringContent(": heartbeat\nevent: token\ndata: first\ndata:second\ndata:\ndata: [DONE]\ndata: ignored\n")
        };
        var values = new List<string>();
        await foreach (var value in HttpResponseParser.ReadSseAsync(response))
            values.Add(value);
        Assert.That(values, Is.EqualTo(ExpectedSsePayloads));
    }

    /// <summary>Verifies that malformed JSON and cancellation are not silently swallowed.</summary>
    [Test]
    public void ReadDocumentAsync_InvalidBodyOrCancellation_Throws()
    {
        using var invalid = new HttpResponseMessage { Content = new StringContent("invalid") };
        _ = Assert.CatchAsync<JsonException>(async () => await HttpResponseParser.ReadDocumentAsync(invalid));
        using var cancelled = new HttpResponseMessage { Content = new StringContent("{}") };
        using var token = new CancellationTokenSource();
        token.Cancel();
        _ = Assert.CatchAsync<OperationCanceledException>(async () => await HttpResponseParser.ReadDocumentAsync(cancelled, token.Token));
    }

    /// <summary>Represents a test response schema.</summary>
    private sealed class Payload
    {
        /// <summary>Gets or sets the test value.</summary>
        public int Value { get; set; }
    }
}
