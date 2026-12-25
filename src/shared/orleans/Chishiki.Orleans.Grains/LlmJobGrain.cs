// -----------------------------------------------------------------------------
// File:        LlmJobGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain implementation that accumulates streaming LLM tokens for a single inference job.
// Created:     2026-07-20
// Modified:    2026-07-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.Orleans.Grains;

/// <summary>
/// Accumulates streaming LLM tokens produced by an external worker and exposes
/// them for polling by callers. Grain state is persisted in Redis.
/// </summary>
[Reentrant]
public sealed partial class LlmJobGrain(
    [PersistentState("llm-job", storageName: "Default")]
    IPersistentState<LlmJobState> state,
    ILogger<LlmJobGrain> logger) : Grain, ILlmJobGrain
{
    #region Logging

    /// <summary>Logs that a new LLM job has been started.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "LlmJob {JobId} started on model '{Model}'")]
    private partial void LogJobStarted(Guid jobId, string model);

    /// <summary>Logs each token appended to the job buffer.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "LlmJob {JobId} appended token #{TokenIndex}")]
    private partial void LogTokenAppended(Guid jobId, int tokenIndex);

    /// <summary>Logs that a job has completed successfully.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "LlmJob {JobId} completed with {TokenCount} tokens")]
    private partial void LogJobCompleted(Guid jobId, int tokenCount);

    /// <summary>Logs that a job has completed with an error.</summary>
    [LoggerMessage(Level = LogLevel.Warning, Message = "LlmJob {JobId} failed: {Error}")]
    private partial void LogJobFailed(Guid jobId, string error);

    #endregion

    #region ILlmJobGrain

    /// <inheritdoc/>
    public async Task StartAsync(string prompt, string model, CancellationToken cancellationToken = default)
    {
        state.State.Model = model;
        state.State.Tokens.Clear();
        state.State.IsComplete = false;
        state.State.Error = null;
        await state.WriteStateAsync(cancellationToken);
        LogJobStarted(this.GetPrimaryKey(), model);
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<string>> GetTokensAsync(int afterIndex, CancellationToken cancellationToken = default)
    {
        var slice = state.State.Tokens.Skip(afterIndex).ToList();
        return Task.FromResult<IReadOnlyList<string>>(slice);
    }

    /// <inheritdoc/>
    public Task<bool> IsCompleteAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(state.State.IsComplete);

    /// <inheritdoc/>
    public async Task AppendTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        state.State.Tokens.Add(token);
        await state.WriteStateAsync(cancellationToken);
        LogTokenAppended(this.GetPrimaryKey(), state.State.Tokens.Count - 1);
    }

    /// <inheritdoc/>
    public async Task CompleteAsync(string? errorMessage = null, CancellationToken cancellationToken = default)
    {
        state.State.IsComplete = true;
        state.State.Error = errorMessage;
        await state.WriteStateAsync(cancellationToken);

        if (errorMessage is not null)
            LogJobFailed(this.GetPrimaryKey(), errorMessage);
        else
            LogJobCompleted(this.GetPrimaryKey(), state.State.Tokens.Count);
    }

    /// <inheritdoc/>
    public Task<LlmJobState> GetStateAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(state.State);

    #endregion
}
