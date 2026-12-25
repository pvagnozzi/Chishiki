// -----------------------------------------------------------------------------
// File:        AgentSessionGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain implementation that manages a single AI agent conversation session.
// Created:     2026-07-20
// Modified:    2026-07-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.Orleans.Grains;

/// <summary>
/// Manages a single AI agent conversation session, including message history,
/// model selection, and LLM job orchestration.
/// </summary>
[Reentrant]
public sealed partial class AgentSessionGrain(
    [PersistentState("agent-session", storageName: "Default")]
    IPersistentState<AgentSessionState> state,
    ILogger<AgentSessionGrain> logger) : Grain, IAgentSessionGrain
{
    #region Logging

    /// <summary>Logs that a new session has been activated.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "AgentSession {SessionId} activated with model '{Model}'")]
    private partial void LogSessionCreated(string sessionId, string model);

    /// <summary>Logs that a user message has been received.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "AgentSession {SessionId} received message (length={Length})")]
    private partial void LogMessageReceived(string sessionId, int length);

    /// <summary>Logs that a new LLM job has been started.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "AgentSession {SessionId} started LLM job {JobId} on model '{Model}'")]
    private partial void LogJobStarted(string sessionId, Guid jobId, string model);

    #endregion

    #region Grain Lifecycle

    /// <inheritdoc/>
    public override async Task OnActivateAsync(CancellationToken cancellationToken)
    {
        await state.ReadStateAsync(cancellationToken);
        LogSessionCreated(this.GetPrimaryKeyString(), state.State.Model);
        await base.OnActivateAsync(cancellationToken);
    }

    #endregion

    #region IAgentSessionGrain

    /// <inheritdoc/>
    public async Task<Guid> SendMessageAsync(string message, string? model = null, CancellationToken cancellationToken = default)
    {
        var sessionId = this.GetPrimaryKeyString();
        LogMessageReceived(sessionId, message.Length);

        // Persist user message.
        state.State.Messages.Add(new ConversationMessage
        {
            Role = "user",
            Content = message,
            Timestamp = DateTimeOffset.UtcNow,
        });
        state.State.LastActivity = DateTimeOffset.UtcNow;
        await state.WriteStateAsync(cancellationToken);

        // Resolve model: explicit override > session default > hard-coded fallback.
        var resolvedModel = model ?? state.State.Model;
        if (string.IsNullOrWhiteSpace(resolvedModel))
            resolvedModel = "default";

        // Build prompt from history.
        var prompt = BuildPrompt(state.State.Messages);

        // Start a new LLM job grain.
        var jobId = Guid.NewGuid();
        var jobGrain = GrainFactory.GetGrain<ILlmJobGrain>(jobId);
        await jobGrain.StartAsync(prompt, resolvedModel, cancellationToken);

        LogJobStarted(sessionId, jobId, resolvedModel);
        return jobId;
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<ConversationMessage>> GetHistoryAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ConversationMessage>>(state.State.Messages.AsReadOnly());

    /// <inheritdoc/>
    public async Task SetModelAsync(string model, CancellationToken cancellationToken = default)
    {
        state.State.Model = model;
        await state.WriteStateAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task SetLanguageAsync(string languageCode, CancellationToken cancellationToken = default)
    {
        state.State.Language = languageCode;
        await state.WriteStateAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task ClearHistoryAsync(CancellationToken cancellationToken = default)
    {
        state.State.Messages.Clear();
        await state.WriteStateAsync(cancellationToken);
    }

    #endregion

    #region Helpers

    /// <summary>Builds a single-string prompt from the conversation history.</summary>
    private static string BuildPrompt(IEnumerable<ConversationMessage> messages)
    {
        var parts = messages
            .Select(m => $"{m.Role}: {m.Content}")
            .ToList();
        return string.Join('\n', parts);
    }

    #endregion
}
