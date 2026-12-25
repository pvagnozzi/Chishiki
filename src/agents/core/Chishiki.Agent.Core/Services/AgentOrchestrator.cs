// -----------------------------------------------------------------------------
// File:        AgentOrchestrator.cs
// Author:      Piergiorgio Vagnozzi
// Description: Coordinates model completion, streaming, model discovery, and plugin capability execution.
// Created:     2026-11-23
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Runtime.CompilerServices;
using Chishiki.Agent.Abstractions.Interfaces;
using Chishiki.Agent.Abstractions.Models;

namespace Chishiki.Agent.Core.Services;

/// <summary>Coordinates model provider calls and plugin capabilities through the agent contracts.</summary>
internal sealed class AgentOrchestrator(
    IModelRouter router,
    IEnumerable<IProvider> providers,
    IEnumerable<IPlugin> plugins) : IOrchestrator
{
    /// <inheritdoc/>
    public IReadOnlyList<IProvider> Providers { get; } = [.. providers];

    /// <inheritdoc/>
    public IReadOnlyList<IPlugin> Plugins { get; } = [.. plugins];

    /// <inheritdoc/>
    public async Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        var modelLists = await Task.WhenAll(Providers
            .Where(provider => provider.IsAvailable)
            .Select(provider => provider.ListModelsAsync(cancellationToken))).ConfigureAwait(false);

        return [.. modelLists.SelectMany(models => models)];
    }

    /// <inheritdoc/>
    public async Task<CompletionResponse> CompleteAsync(
        CompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (provider, model) = await router.ResolveAsync(request.Model, cancellationToken).ConfigureAwait(false);
        return await provider.CompleteAsync(request with { Model = model }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<CompletionChunk> StreamAsync(
        CompletionRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (provider, model) = await router.ResolveAsync(request.Model, cancellationToken).ConfigureAwait(false);
        await foreach (var chunk in provider
            .StreamAsync(request with { Model = model }, cancellationToken)
            .WithCancellation(cancellationToken)
            .ConfigureAwait(false))
        {
            yield return chunk;
        }
    }

    /// <inheritdoc/>
    public async Task<CapabilityResult> ExecuteCapabilityAsync(
        string pluginId,
        CapabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginId);
        ArgumentNullException.ThrowIfNull(request);

        var plugin = Plugins.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, pluginId, StringComparison.OrdinalIgnoreCase));
        var capability = plugin?.Capabilities.FirstOrDefault(candidate =>
            string.Equals(candidate.Name, request.CapabilityName, StringComparison.OrdinalIgnoreCase));

        if (capability is null)
        {
            return CapabilityResult.Fail(
                $"Capability '{request.CapabilityName}' was not found on plugin '{pluginId}'.");
        }

        var stopwatch = Stopwatch.StartNew();
        var result = await capability.ExecuteAsync(request, cancellationToken).ConfigureAwait(false);
        return result with { DurationMs = stopwatch.ElapsedMilliseconds };
    }
}
