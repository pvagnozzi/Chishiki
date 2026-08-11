// -----------------------------------------------------------------------------
// File:        AgentApiClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: HTTP client that calls the Chishiki Agent WebAPI (OpenAI-compatible).
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Chishiki.Agent.UI.Shared.Models;

namespace Chishiki.Agent.UI.Shared.Services;

/// <summary>Client for the Chishiki Agent WebAPI endpoints.</summary>
public sealed class AgentApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    #region Models

    /// <summary>Fetches available model IDs from the API.</summary>
    public async Task<IReadOnlyList<string>> GetModelsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await http.GetFromJsonAsync<ModelListResponse>("/v1/models", JsonOpts, cancellationToken)
                           ?? new ModelListResponse();
            return response.Data.Select(m => m.Id).ToList();
        }
        catch
        {
            return [];
        }
    }

    #endregion

    #region Streaming Completion

    /// <summary>
    /// Streams completion chunks from the API using Server-Sent Events (SSE).
    /// Each yielded string is a delta token from the model.
    /// </summary>
    public async IAsyncEnumerable<string> StreamCompletionAsync(
        string model,
        IEnumerable<UiMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var body = new ChatCompletionRequest
        {
            Model = model,
            Stream = true,
            Messages = messages
                .Where(m => m.Role != UiRole.System)
                .Select(m => new ChatMessageDto
                {
                    Role = m.Role == UiRole.User ? "user" : "assistant",
                    Content = m.Content,
                })
                .ToList(),
        };

        var json = JsonSerializer.Serialize(body, JsonOpts);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/chat/completions")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;

            if (!line.StartsWith("data: ", StringComparison.Ordinal)) continue;

            var data = line["data: ".Length..];
            if (data == "[DONE]") yield break;

            string? delta = null;
            try
            {
                using var doc = JsonDocument.Parse(data);
                delta = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("delta")
                    .GetProperty("content")
                    .GetString();
            }
            catch
            {
                // chunk without content — skip
            }

            if (!string.IsNullOrEmpty(delta))
                yield return delta;
        }
    }

    #endregion

    #region DTOs

    private sealed class ModelListResponse
    {
        public List<ModelDto> Data { get; set; } = [];
    }

    private sealed class ModelDto
    {
        public string Id { get; set; } = string.Empty;
    }

    private sealed class ChatCompletionRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("messages")]
        public List<ChatMessageDto> Messages { get; set; } = [];

        [JsonPropertyName("stream")]
        public bool Stream { get; set; }
    }

    private sealed class ChatMessageDto
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = "user";

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

    #endregion
}
