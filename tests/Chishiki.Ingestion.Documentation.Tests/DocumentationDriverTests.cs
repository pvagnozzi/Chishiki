// -----------------------------------------------------------------------------
// File:        DocumentationDriverTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exercises all publisher profiles and bounded transport failure paths offline.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Security.Cryptography;
using Chishiki.Ingestion.Documentation.Abstractions;
using NUnit.Framework;

namespace Chishiki.Ingestion.Documentation.Tests;

/// <summary>Verifies source policy and deterministic downloads without external services.</summary>
[TestFixture]
public sealed class DocumentationDriverTests
{
    /// <summary>The expected normalized overlapping word windows.</summary>
    private static readonly string[] ExpectedChunks = ["one two three", "three four five"];

    /// <summary>Reads actual handler bytes for every vendor and preserves versioned provenance.</summary>
    [Test]
    public async Task EveryVendorReadsContentAndHash([Values] DocumentationVendor vendor)
    {
        using var handler = new ResponseHandler(HttpStatusCode.OK, "guide", "text/html");
        using var driver = new HttpDocumentationSourceDriver(vendor, handler);
        var request = new DocumentationRequest(DocumentationSources.GetPortal(vendor), "Guide", "1.0");
        var document = await driver.ReadAsync(request);
        Assert.That(document.Vendor, Is.EqualTo(vendor));
        Assert.That(document.Request, Is.EqualTo(request));
        Assert.That(document.Content.ToArray(), Is.EqualTo("guide"u8.ToArray()));
        Assert.That(document.Sha256, Is.EqualTo(Convert.ToHexString(SHA256.HashData("guide"u8))));
    }

    /// <summary>Rejects unsafe addresses before issuing any network request.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [TestCase("http://docs.espressif.com/guide")]
    [TestCase("https://docs.espressif.com.evil.example/guide")]
    [TestCase("https://user:secret@docs.espressif.com/guide")]
    [TestCase("https://docs.espressif.com:8443/guide")]
    [TestCase("https://127.0.0.1/guide")]
    [TestCase("/relative")]
    public async Task UnsafeAddressIsRejected(string address)
    {
        using var handler = new ResponseHandler(HttpStatusCode.OK, "guide", "text/html");
        using var driver = new HttpDocumentationSourceDriver(DocumentationVendor.Espressif, handler);
        var request = new DocumentationRequest(new Uri(address, UriKind.RelativeOrAbsolute), "Guide", "1.0");
        _ = await Assert.ThrowsAsync<ArgumentException>(() => driver.ReadAsync(request));
        Assert.That(handler.Calls, Is.Zero);
    }

    /// <summary>Does not treat redirects, missing pages or throttling as successful documents.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [TestCase(HttpStatusCode.Found)]
    [TestCase(HttpStatusCode.NotFound)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    public async Task FailureStatusIsPropagated(HttpStatusCode status)
    {
        using var driver = new HttpDocumentationSourceDriver(DocumentationVendor.Nordic,
            new ResponseHandler(status, "error", "text/html"));
        _ = await Assert.ThrowsAsync<HttpRequestException>(() => driver.ReadAsync(Request(DocumentationVendor.Nordic)));
    }

    /// <summary>Rejects oversized, empty and unexpected bodies, including missing content length.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [TestCase("large body", "text/html", 4)]
    [TestCase("", "text/html", 4)]
    [TestCase("{}", "application/json", 4)]
    public async Task InvalidBodyIsRejected(string body, string mediaType, int maximumBytes)
    {
        using var driver = new HttpDocumentationSourceDriver(DocumentationVendor.Microchip,
            new ResponseHandler(HttpStatusCode.OK, body, mediaType), maximumBytes);
        _ = await Assert.ThrowsAsync<InvalidDataException>(() => driver.ReadAsync(Request(DocumentationVendor.Microchip)));
    }

    /// <summary>Observes caller cancellation before accessing the network.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task CancellationStopsDownload()
    {
        using var handler = new ResponseHandler(HttpStatusCode.OK, "guide", "text/html");
        using var driver = new HttpDocumentationSourceDriver(DocumentationVendor.SiliconLabs, handler);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => driver.ReadAsync(Request(DocumentationVendor.SiliconLabs), cancellation.Token));
        Assert.That(handler.Calls, Is.Zero);
    }

    /// <summary>Enforces a byte budget on streams without relying on HTTP metadata.</summary>
    [TestCase(3, true)]
    [TestCase(4, false)]
    [TestCase(5, false)]
    public async Task BoundedStreamHandlesExactLimit(int limit, bool oversized)
    {
        using var source = new MemoryStream("data"u8.ToArray());
        if (oversized)
        {
            _ = Assert.ThrowsAsync<InvalidDataException>(() => BoundedStreamReader.ReadAsync(source, limit));
        }
        else
        {
            Assert.That(await BoundedStreamReader.ReadAsync(source, limit), Is.EqualTo("data"u8.ToArray()));
        }
        Assert.That(source.CanRead, Is.True);
    }

    /// <summary>Disables standard HTTP redirects through a delegating pipeline.</summary>
    [Test]
    public void SharedTransportConfigurationDisablesRedirects()
    {
        using var transport = new HttpClientHandler();
        using var pipeline = new PassThroughHandler { InnerHandler = transport };
        pipeline.DisableAutomaticRedirects();
        Assert.That(transport.AllowAutoRedirect, Is.False);
    }

    /// <summary>Chunks whitespace-delimited words with validated overlapping windows.</summary>
    [Test]
    public void SharedChunkerHandlesWhitespaceAndOverlap()
    {
        Assert.That(TextChunker.Split("one\ttwo\nthree four five", 3, 1),
            Is.EqualTo(ExpectedChunks));
        Assert.That(TextChunker.Split("  \n\t", 3, 0), Is.Empty);
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TextChunker.Split("one", 0, 0));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TextChunker.Split("one", 3, 3));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TextChunker.Split("one", 3, -1));
    }

    /// <summary>Applies the request deadline to response body reads, not only response headers.</summary>
    [Test]
    public void DeadlineCancelsSlowResponseBody()
    {
        using var driver = new HttpDocumentationSourceDriver(DocumentationVendor.Espressif,
            new SlowResponseHandler(), timeout: TimeSpan.FromMilliseconds(30));
        _ = Assert.CatchAsync<OperationCanceledException>(() => driver.ReadAsync(Request(DocumentationVendor.Espressif)));
    }

    /// <summary>Creates a versioned manifest entry for a vendor.</summary>
    private static DocumentationRequest Request(DocumentationVendor vendor) =>
        new(DocumentationSources.GetPortal(vendor), "Guide", "1.0");

    /// <summary>Returns immediate headers with a stalled response body.</summary>
    private sealed class SlowResponseHandler : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = new StreamContent(new SlowStream());
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/html");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }

    /// <summary>Models a stalled source that observes the supplied read cancellation token.</summary>
    private sealed class SlowStream : MemoryStream
    {
        /// <inheritdoc />
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }
    }

    /// <summary>A delegating pipeline used to exercise transport traversal.</summary>
    private sealed class PassThroughHandler : DelegatingHandler;

    /// <summary>A deterministic HTTP transport returning streamed content.</summary>
    /// <param name="status">The response status.</param>
    /// <param name="body">The response content.</param>
    /// <param name="mediaType">The advertised content type.</param>
    private sealed class ResponseHandler(HttpStatusCode status, string body, string mediaType) : HttpMessageHandler
    {
        /// <summary>Gets the number of requests received.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls++;
            var content = new StreamContent(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body)));
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
            return Task.FromResult(new HttpResponseMessage(status) { Content = content });
        }
    }
}
