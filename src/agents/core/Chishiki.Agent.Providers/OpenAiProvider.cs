// -----------------------------------------------------------------------------
// File:        OpenAiProvider.cs
// Author:      Piergiorgio Vagnozzi
// Description: OpenAI-compatible provider (also used for OpenRouter).
// Created:     2026-06-28
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Chishiki.Agent.Abstractions.Models;
using Microsoft.Extensions.Logging;

namespace Chishiki.Agent.Providers;

/// <summary>Provider adapter for OpenAI and OpenAI-compatible APIs (including OpenRouter).</summary>
/// <remarks>Initializes a new instance of the <see cref="OpenAiProvider"/> class.</remarks>
/// <param name="http">Preconfigured HTTP client (BaseAddress and Authorization set by factory).</param>
/// <param name="id">The logical provider ID (e.g. "openai" or "openrouter").</param>
/// <param name="displayName">Human-readable display name.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class OpenAiProvider(HttpClient http, string id, string displayName, ILogger<OpenAiProvider> logger) : HttpProviderBase(http, logger)
{
    #region Fields

    /// <summary>Stores id for this type's operations.</summary>
    private readonly string _id = id;
    /// <summary>Stores display name for this type's operations.</summary>
    private readonly string _displayName = displayName;

    #endregion
    #region Constructor

    #endregion

    #region IProvider

    /// <inheritdoc/>
    public override string Id => _id;

    /// <inheritdoc/>
    public override string DisplayName => _displayName;

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        var response = await Http.GetAsync("models", cancellationToken);
        var list = await FromJsonAsync<OpenAiModelList>(response, cancellationToken);
        return [.. list.Data.Select(m => new ModelInfo(m.Id, m.Id, _id, 128_000, 4096, true, false, 0, 0))];
    }

    /// <inheritdoc/>
    public override async Task<CompletionResponse> CompleteAsync(
        CompletionRequest request, CancellationToken cancellationToken = default)
    {
        LogSendingRequest(Logger, _id, request.Model, request.Messages.Count);
        var body = BuildRequestBody(request, stream: false);
        using var content = ToJson(body);
        var httpResp = await Http.PostAsync("chat/completions", content, cancellationToken);
        var (result, ms) = await MeasureAsync(() => FromJsonAsync<OpenAiChatResponse>(httpResp, cancellationToken));

        var choice = result.Choices.FirstOrDefault();
        LogCompletion(Logger, _id, result.Usage?.TotalTokens ?? 0, ms);

        return new CompletionResponse(
            result.Id,
            result.Model ?? request.Model,
            _id,
            new ChatMessage(ChatRole.Assistant, choice?.Message?.Content ?? string.Empty),
            result.Usage?.PromptTokens ?? 0,
            result.Usage?.CompletionTokens ?? 0,
            result.Usage?.TotalTokens ?? 0,
            choice?.FinishReason ?? "stop",
            null,
            ms);
    }

    /// <inheritdoc/>
    public override async IAsyncEnumerable<CompletionChunk> StreamAsync(
        CompletionRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var body = BuildRequestBody(request, stream: true);
        using var content = ToJson(body);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "chat/completions") { Content = content };
        using var httpResp = await Http.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        await foreach (var payload in ReadSseAsync(httpResp, cancellationToken))
        {
            OpenAiStreamChunk? chunk;
            try
            { chunk = JsonSerializer.Deserialize<OpenAiStreamChunk>(payload); }
            catch { continue; }

            if (chunk is null)
                continue;
            var delta = chunk.Choices.FirstOrDefault()?.Delta?.Content;
            var finish = chunk.Choices.FirstOrDefault()?.FinishReason;
            var isFinished = !string.IsNullOrEmpty(finish);
            yield return new CompletionChunk(chunk.Id, chunk.Model ?? request.Model, delta, isFinished, finish);
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>Performs the build request body operation using the supplied arguments.</summary>
    /// <param name="request">The request argument.</param>
    /// <param name="stream">The stream argument.</param>
    /// <returns>The operation result as object.</returns>
    private static object BuildRequestBody(CompletionRequest request, bool stream) =>
        new
        {
            model = request.Model,
            messages = request.Messages.Select(m => new { role = m.Role.ToString().ToLowerInvariant(), content = m.Content }),
            max_tokens = request.MaxTokens,
            temperature = request.Temperature,
            top_p = request.TopP,
            stream,
        };

    #endregion

    #region Wire DTOs

    /// <summary>Defines the open ai model list contract and implementation members.</summary>
    /// <param name="Data">The data argument.</param>
    private sealed record OpenAiModelList([property: JsonPropertyName("data")] List<OpenAiModelItem> Data);
    /// <summary>Defines the open ai model item contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    private sealed record OpenAiModelItem([property: JsonPropertyName("id")] string Id);
    /// <summary>Defines the open ai chat response contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    /// <param name="Model">The model argument.</param>
    /// <param name="Choices">The choices argument.</param>
    /// <param name="Usage">The usage argument.</param>
    private sealed record OpenAiChatResponse(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("model")] string? Model,
        [property: JsonPropertyName("choices")] List<OpenAiChoice> Choices,
        [property: JsonPropertyName("usage")] OpenAiUsage? Usage);
    /// <summary>Defines the open ai choice contract and implementation members.</summary>
    /// <param name="Message">The message argument.</param>
    /// <param name="FinishReason">The finish reason argument.</param>
    private sealed record OpenAiChoice(
        [property: JsonPropertyName("message")] OpenAiMessage? Message,
        [property: JsonPropertyName("finish_reason")] string? FinishReason);
    /// <summary>Defines the open ai message contract and implementation members.</summary>
    /// <param name="Content">The content argument.</param>
    private sealed record OpenAiMessage(
        [property: JsonPropertyName("content")] string Content);
    /// <summary>Defines the open ai usage contract and implementation members.</summary>
    /// <param name="PromptTokens">The prompt tokens argument.</param>
    /// <param name="CompletionTokens">The completion tokens argument.</param>
    /// <param name="TotalTokens">The total tokens argument.</param>
    private sealed record OpenAiUsage(
        [property: JsonPropertyName("prompt_tokens")] int PromptTokens,
        [property: JsonPropertyName("completion_tokens")] int CompletionTokens,
        [property: JsonPropertyName("total_tokens")] int TotalTokens);
    /// <summary>Defines the open ai stream chunk contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    /// <param name="Model">The model argument.</param>
    /// <param name="Choices">The choices argument.</param>
    private sealed record OpenAiStreamChunk(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("model")] string? Model,
        [property: JsonPropertyName("choices")] List<OpenAiStreamChoice> Choices);
    /// <summary>Defines the open ai stream choice contract and implementation members.</summary>
    /// <param name="Delta">The delta argument.</param>
    /// <param name="FinishReason">The finish reason argument.</param>
    private sealed record OpenAiStreamChoice(
        [property: JsonPropertyName("delta")] OpenAiStreamDelta? Delta,
        [property: JsonPropertyName("finish_reason")] string? FinishReason);
    /// <summary>Defines the open ai stream delta contract and implementation members.</summary>
    /// <param name="Content">The content argument.</param>
    private sealed record OpenAiStreamDelta(
        [property: JsonPropertyName("content")] string? Content);

    #endregion
}
