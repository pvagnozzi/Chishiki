// -----------------------------------------------------------------------------
// File:        RagGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Delegates corpus-isolated Orleans RAG operations to the configured durable client.
// Created:     2026-07-20
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.AI.LLM.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Orleans.Grains;

/// <summary>Executes retrieval, embedding and deletion against the application-configured RAG backend.</summary>
/// <param name="ragClient">The durable RAG client.</param>
/// <param name="logger">Structured corpus operation diagnostics.</param>
/// <remarks>Grain keys must be selected only after tenant authorization at the application boundary.</remarks>
[StatelessWorker]
public sealed partial class RagGrain(ILLMRagClient ragClient, ILogger<RagGrain> logger) : Grain, IRagGrain
{
    /// <inheritdoc />
    public async Task<RagResult> QueryAsync(string question, int topK = 5, CancellationToken cancellationToken = default)
    {
        var corpus = this.GetPrimaryKeyString();
        var result = await ragClient.AskAsync(corpus, question, new() { TopK = topK }, cancellationToken: cancellationToken);
        QueryCompleted(logger, corpus, result.Sources.Count);
        return new() { Answer = result.Answer, SourceIds = result.Sources.Select(source => source.Document.Id).ToArray() };
    }

    /// <inheritdoc />
    public Task IngestChunkAsync(string chunkId, string text, IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default) =>
        ragClient.IngestAsync(this.GetPrimaryKeyString(), new(chunkId, text, metadata), cancellationToken);

    /// <inheritdoc />
    public Task RemoveChunkAsync(string chunkId, CancellationToken cancellationToken = default) =>
        ragClient.DeleteAsync(this.GetPrimaryKeyString(), chunkId, cancellationToken);

    /// <summary>Logs completed retrieval without recording user questions or document text.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "RAG query completed for corpus {CorpusKey} with {SourceCount} sources")]
    private static partial void QueryCompleted(ILogger logger, string corpusKey, int sourceCount);
}
