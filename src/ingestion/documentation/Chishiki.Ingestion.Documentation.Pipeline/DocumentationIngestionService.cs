// -----------------------------------------------------------------------------
// File:        DocumentationIngestionService.cs
// Author:      Piergiorgio Vagnozzi
// Description: Archives, extracts and indexes curated versioned embedded documentation manifests.
// Created:     2026-12-12
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Chishiki.AI.LLM.Abstractions;
using Chishiki.Core;
using Chishiki.Ingestion.Documentation.Abstractions;
using Chishiki.Ingestion.Documentation.Extraction;
using Microsoft.Extensions.Logging;

namespace Chishiki.Ingestion.Documentation;

/// <summary>Replays explicit manifests into durable raw storage and a caller-authorized vector collection.</summary>
/// <param name="objectStore">The actual archived-source backend.</param>
/// <param name="extractor">The bounded source text extractor.</param>
/// <param name="ragClient">The embedding and vector persistence client.</param>
/// <param name="logger">Structured manifest progress diagnostics.</param>
/// <remarks>No unrestricted crawling, OCR or credential bypass occurs. Stable chunk IDs make retries idempotent; archive and vector writes are not an atomic transaction.</remarks>
public sealed partial class DocumentationIngestionService(IObjectStore objectStore, TextDocumentExtractor extractor,
    ILLMRagClient ragClient, ILogger<DocumentationIngestionService> logger)
{
    /// <summary>Downloads, archives, extracts and indexes every manifest entry sequentially with bounded memory.</summary>
    /// <param name="source">The approved publisher source driver.</param>
    /// <param name="collection">The application-authorized corpus collection name.</param>
    /// <param name="manifest">The caller-curated, version-pinned document entries.</param>
    /// <param name="cancellationToken">Token observed throughout the pipeline.</param>
    /// <returns>The number of fully indexed documents.</returns>
    public async Task<int> IngestAsync(IDocumentationSourceDriver source, string collection,
        IReadOnlyList<DocumentationRequest> manifest, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(collection);
        ArgumentNullException.ThrowIfNull(manifest);
        using var activity = IngestionTelemetry.Start("documentation");
        var started = Stopwatch.GetTimestamp();
        IngestionStarted(logger, manifest.Count);
        try
        {
            var count = await IngestCoreAsync(source, collection, manifest, cancellationToken).ConfigureAwait(false);
            IngestionTelemetry.Record("documentation", "success", started);
            IngestionCompleted(logger, count);
            return count;
        }
        catch (OperationCanceledException)
        {
            IngestionTelemetry.Record("documentation", "cancelled", started);
            IngestionCancelled(logger);
            throw;
        }
        catch (Exception exception)
        {
            IngestionTelemetry.Record("documentation", "failure", started);
            IngestionFailed(logger, exception.GetType().Name);
            throw;
        }
    }

    /// <summary>Executes the durable document pipeline after validating the manifest.</summary>
    /// <param name="source">The approved source driver.</param>
    /// <param name="collection">The authorized collection.</param>
    /// <param name="manifest">The curated manifest.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The number of indexed documents.</returns>
    private async Task<int> IngestCoreAsync(IDocumentationSourceDriver source, string collection,
        IReadOnlyList<DocumentationRequest> manifest, CancellationToken cancellationToken)
    {
        var completed = 0;
        foreach (var request in manifest)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(request);
            var document = await source.ReadAsync(request, cancellationToken).ConfigureAwait(false);
            if (document.Vendor != source.Vendor || document.Request != request)
                throw new InvalidDataException("The driver returned different source provenance.");
            var identity = DocumentId(document.Vendor, request);
            await objectStore.WriteAsync(ObjectStoreIdentity.Scope("documentation", collection, source.Vendor.ToString()),
                $"sources/{identity}", document.Content, document.MediaType, cancellationToken).ConfigureAwait(false);
            var text = await extractor.ExtractAsync(document.Content, document.MediaType, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidDataException("The source contains no indexable text.");
            var chunks = TextChunker.Split(text, 512, 64, cancellationToken);
            // Replace individual documents by stable index; remove obsolete tail chunks from a previous longer version.
            var metadata = new Dictionary<string, string>
            {
                ["Vendor"] = source.Vendor.ToString(),
                ["Version"] = request.Version,
                ["Title"] = request.Title,
                ["SourceUri"] = request.Uri.AbsoluteUri,
                ["Sha256"] = document.Sha256,
                ["DocumentId"] = identity
            };
            var scope = ObjectStoreIdentity.Scope("documentation", collection, source.Vendor.ToString());
            int previousCount;
            try
            {
                var previous = await objectStore.ReadAsync(scope, $"manifests/{identity}.json", 4096, cancellationToken).ConfigureAwait(false);
                previousCount = JsonSerializer.Deserialize<int>(previous);
            }
            catch (FileNotFoundException) { previousCount = 0; }
            if (previousCount is < 0 or > 100000)
                throw new InvalidDataException("The prior chunk manifest is invalid.");
            // Persist a cleanup high-water mark before indexing so a partially failed run cannot orphan new chunks.
            await objectStore.WriteAsync(scope, $"manifests/{identity}.json", JsonSerializer.SerializeToUtf8Bytes(Math.Max(previousCount, chunks.Count)),
                "application/json", cancellationToken).ConfigureAwait(false);
            await ragClient.IngestBatchAsync(collection, chunks.Select((chunk, index) =>
                new LLMRagDocument($"{identity}-{index}", chunk, metadata)).ToArray(), cancellationToken).ConfigureAwait(false);
            for (var index = chunks.Count; index < previousCount; index++)
                await ragClient.DeleteAsync(collection, $"{identity}-{index}", cancellationToken).ConfigureAwait(false);
            await objectStore.WriteAsync(scope, $"manifests/{identity}.json", JsonSerializer.SerializeToUtf8Bytes(chunks.Count),
                "application/json", cancellationToken).ConfigureAwait(false);
            completed++;
            DocumentIndexed(logger, source.Vendor, chunks.Count);
        }
        return completed;
    }

    /// <summary>Creates a stable identity including vendor, canonical source address and explicit SDK version.</summary>
    /// <param name="vendor">The publisher.</param>
    /// <param name="request">The version-pinned source identity.</param>
    /// <returns>The lowercase SHA-256 document identity.</returns>
    public static string DocumentId(DocumentationVendor vendor, DocumentationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new[] { vendor.ToString(), request.Uri.AbsoluteUri, request.Version }))));
    }

    /// <summary>Logs the manifest size without document identities.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Documentation ingestion started with {DocumentCount} documents")]
    private static partial void IngestionStarted(ILogger logger, int documentCount);

    /// <summary>Logs successful manifest completion.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Documentation ingestion completed: {DocumentCount} documents")]
    private static partial void IngestionCompleted(ILogger logger, int documentCount);

    /// <summary>Logs cancellation distinctly from successful completion.</summary>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Documentation ingestion cancelled")]
    private static partial void IngestionCancelled(ILogger logger);

    /// <summary>Logs the failure category without sensitive exception messages.</summary>
    [LoggerMessage(Level = LogLevel.Error, Message = "Documentation ingestion failed ({FailureKind})")]
    private static partial void IngestionFailed(ILogger logger, string failureKind);

    /// <summary>Logs fully acknowledged indexing without recording source content or credential-bearing URLs.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Indexed {Vendor} documentation containing {ChunkCount} chunks")]
    private static partial void DocumentIndexed(ILogger logger, DocumentationVendor vendor, int chunkCount);
}
