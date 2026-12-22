// -----------------------------------------------------------------------------
// File:        IAgentSessionGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain interface for managing a single agent conversation session.
// Created:     2026-07-20
// Modified:    2026-07-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Orleans.Contracts.Models;

namespace Chishiki.Orleans.Contracts.Interfaces;

/// <summary>
/// Manages a single AI agent conversation session, including message history,
/// model selection, and streaming orchestration.
/// </summary>
/// <remarks>Keyed by <c>conversationId</c> (string GUID).</remarks>
[Alias("IAgentSessionGrain")]
public interface IAgentSessionGrain : IGrainWithStringKey
{
    /// <summary>Sends a user message and returns the job identifier for the streaming response.</summary>
    /// <param name="message">The user message text.</param>
    /// <param name="model">Optional model alias override; uses the session default when null.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The <see cref="Guid"/> of the <see cref="ILlmJobGrain"/> handling the response.</returns>
    [Alias("SendMessage")]
    Task<Guid> SendMessageAsync(string message, string? model = null, CancellationToken cancellationToken = default);

    /// <summary>Returns the full message history of this session.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>An ordered read-only list of <see cref="ConversationMessage"/> entries.</returns>
    [Alias("GetHistory")]
    Task<IReadOnlyList<ConversationMessage>> GetHistoryAsync(CancellationToken cancellationToken = default);

    /// <summary>Sets the default model for this session.</summary>
    /// <param name="model">The model alias to use.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("SetModel")]
    Task SetModelAsync(string model, CancellationToken cancellationToken = default);

    /// <summary>Sets the language code for this session (affects i18n responses).</summary>
    /// <param name="languageCode">BCP-47 language code, e.g. "en", "it".</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("SetLanguage")]
    Task SetLanguageAsync(string languageCode, CancellationToken cancellationToken = default);

    /// <summary>Clears all messages from this session's history.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("ClearHistory")]
    Task ClearHistoryAsync(CancellationToken cancellationToken = default);
}
