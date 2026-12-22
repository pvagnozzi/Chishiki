// -----------------------------------------------------------------------------
// File:        ILlmJobGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain interface for a single LLM streaming job.
// Created:     2026-07-20
// Modified:    2026-07-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Orleans.Contracts.Models;

namespace Chishiki.Orleans.Contracts.Interfaces;

/// <summary>
/// Represents a single asynchronous LLM inference job. Tokens are produced
/// by an external worker and accumulated here for polling by the caller.
/// </summary>
/// <remarks>Keyed by <see cref="Guid"/> (jobId).</remarks>
[Alias("ILlmJobGrain")]
public interface ILlmJobGrain : IGrainWithGuidKey
{
    /// <summary>Starts the LLM job for the given prompt and model.</summary>
    /// <param name="prompt">The full prompt text (may include system message and history).</param>
    /// <param name="model">The model alias to use for inference.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("Start")]
    Task StartAsync(string prompt, string model, CancellationToken cancellationToken = default);

    /// <summary>Returns all tokens received after the given index.</summary>
    /// <param name="afterIndex">Zero-based token index to read from (exclusive).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Tokens from <paramref name="afterIndex"/> to the current tail.</returns>
    [Alias("GetTokens")]
    Task<IReadOnlyList<string>> GetTokensAsync(int afterIndex, CancellationToken cancellationToken = default);

    /// <summary>Returns whether the job has finished producing tokens.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("IsComplete")]
    Task<bool> IsCompleteAsync(CancellationToken cancellationToken = default);

    /// <summary>Appends a token received from the LLM worker stream.</summary>
    /// <param name="token">The token text to append.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("AppendToken")]
    Task AppendTokenAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Marks the job as complete (called by the LLM worker when streaming ends).</summary>
    /// <param name="errorMessage">Optional error message when the job failed.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("Complete")]
    Task CompleteAsync(string? errorMessage = null, CancellationToken cancellationToken = default);

    /// <summary>Returns the current snapshot of the job state.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("GetState")]
    Task<LlmJobState> GetStateAsync(CancellationToken cancellationToken = default);
}
