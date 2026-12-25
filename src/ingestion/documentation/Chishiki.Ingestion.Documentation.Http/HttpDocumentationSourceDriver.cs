// -----------------------------------------------------------------------------
// File:        HttpDocumentationSourceDriver.cs
// Author:      Piergiorgio Vagnozzi
// Description: Downloads curated vendor documents with bounded and cancellable HTTP I/O.
// Created:     2026-12-12
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Security.Cryptography;
using Chishiki.Ingestion.Documentation.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Ingestion.Documentation;

/// <summary>Provides a common transport for the eight official embedded documentation publishers.</summary>
/// <remarks>Owns its handler. Custom handlers must not follow redirects. Does not crawl links or bypass login.</remarks>
public sealed partial class HttpDocumentationSourceDriver : Disposable, IDocumentationSourceDriver
{
    /// <summary>The owned HTTP transport.</summary>
    private readonly HttpClient _client;
    /// <summary>The maximum document size.</summary>
    private readonly int _maximumBytes;
    /// <summary>The complete request deadline, including body reads.</summary>
    private readonly TimeSpan _timeout;
    /// <summary>The optional structured diagnostics sink.</summary>
    private readonly ILogger<HttpDocumentationSourceDriver>? _logger;

    /// <summary>Creates a driver for a single publisher with an owned handler.</summary>
    /// <param name="vendor">The approved publisher.</param>
    /// <param name="handler">The owned handler, configured before its first use.</param>
    /// <param name="maximumBytes">The positive maximum response body size.</param>
    /// <param name="timeout">The positive whole-request deadline; defaults to two minutes.</param>
    /// <param name="logger">Optional structured diagnostics.</param>
    public HttpDocumentationSourceDriver(DocumentationVendor vendor, HttpMessageHandler handler,
        int maximumBytes = 16 * 1024 * 1024, TimeSpan? timeout = null,
        ILogger<HttpDocumentationSourceDriver>? logger = null)
    {
        _ = DocumentationSources.GetPortal(vendor);
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        _timeout = timeout ?? TimeSpan.FromMinutes(2);
        if (_timeout <= TimeSpan.Zero || _timeout.TotalMilliseconds > uint.MaxValue - 1)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        handler.DisableAutomaticRedirects();
        _client = new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("Chishiki-Documentation/1.0");
        _client.DefaultRequestHeaders.Accept.ParseAdd("text/html, application/xhtml+xml, application/pdf, text/plain");
        Vendor = vendor;
        _maximumBytes = maximumBytes;
        _logger = logger;
    }

    /// <inheritdoc />
    public DocumentationVendor Vendor { get; }

    /// <inheritdoc />
    public async Task<IngestedDocument> ReadAsync(DocumentationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Version);
        if (!DocumentationSources.IsAllowed(Vendor, request.Uri))
        {
            throw new ArgumentException("The document must use an approved publisher HTTPS host.", nameof(request));
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_timeout);
        if (_logger is not null)
            DownloadStarted(_logger, Vendor);
        try
        {
            using var response = await _client.GetAsync(request.Uri, HttpCompletionOption.ResponseHeadersRead,
                deadline.Token).ConfigureAwait(false);
            _ = response.EnsureSuccessStatusCode();
            var mediaType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
            if (mediaType is not ("text/html" or "application/xhtml+xml" or "text/plain" or "application/pdf"))
            {
                throw new InvalidDataException("The response is not a supported documentation media type.");
            }

            var bytes = await HttpResponseParser.ReadBytesAsync(response, _maximumBytes, deadline.Token).ConfigureAwait(false);
            if (bytes.Length == 0)
            {
                throw new InvalidDataException("The document body is empty.");
            }

            if (_logger is not null)
                DownloadCompleted(_logger, Vendor, bytes.Length);
            return new IngestedDocument(Vendor, request, mediaType, bytes,
                Convert.ToHexString(SHA256.HashData(bytes)), response.Content.Headers.LastModified);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Do not emit URI queries or upstream response bodies which may contain secrets.
            if (_logger is not null)
                DownloadFailed(_logger, Vendor);
            throw;
        }
    }

    /// <summary>Disposes the owned transport and handler.</summary>
    protected override void DisposeManaged() => _client.Dispose();

    /// <summary>Logs the start of external I/O.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Documentation download started for {Vendor}.")]
    private static partial void DownloadStarted(ILogger logger, DocumentationVendor vendor);

    /// <summary>Logs a successfully downloaded document size.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Documentation downloaded for {Vendor}: {ByteCount} bytes.")]
    private static partial void DownloadCompleted(ILogger logger, DocumentationVendor vendor, int byteCount);

    /// <summary>Logs a download failure without leaking source credentials.</summary>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Documentation download failed for {Vendor}.")]
    private static partial void DownloadFailed(ILogger logger, DocumentationVendor vendor);
}
