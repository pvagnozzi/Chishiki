// -----------------------------------------------------------------------------
// File:        WikiGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain implementing LLMWiki CRUD and in-memory search operations.
// Created:     2026-07-20
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;
using Orleans.Concurrency;

namespace Chishiki.Orleans.Grains;

/// <summary>
/// Persisted state for <see cref="WikiGrain"/>. Holds the full page index for a tenant.
/// </summary>
[Alias("WikiGrainState")]
[GenerateSerializer]
public sealed class WikiGrainState
{
    /// <summary>Gets or sets the dictionary of all Wiki pages keyed by their identifier.</summary>
    [Id(0)]
    public Dictionary<Guid, WikiPage> Pages { get; set; } = [];
}

/// <summary>
/// Reentrant Orleans grain that manages the LLMWiki knowledge base for a single tenant.
/// Pages are persisted in Redis grain storage; search is performed in-memory over the
/// loaded state. Production implementation will delegate search to Qdrant + PostgreSQL.
/// </summary>
[Reentrant]
public sealed partial class WikiGrain(
    [PersistentState("wiki-index", storageName: "Default")] IPersistentState<WikiGrainState> state,
    ILogger<WikiGrain> logger) : Grain, IWikiGrain
{
    #region Logging

    /// <summary>Records the structured log page created diagnostic.</summary>
    /// <param name="tenantKey">The tenant key argument.</param>
    /// <param name="pageId">The page id argument.</param>
    /// <param name="title">The title argument.</param>
    [LoggerMessage(Level = LogLevel.Information, Message = "Wiki page created on tenant '{TenantKey}': pageId={PageId} title='{Title}'")]
    private partial void LogPageCreated(string tenantKey, Guid pageId, string title);

    /// <summary>Records the structured log page updated diagnostic.</summary>
    /// <param name="tenantKey">The tenant key argument.</param>
    /// <param name="pageId">The page id argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Wiki page updated on tenant '{TenantKey}': pageId={PageId}")]
    private partial void LogPageUpdated(string tenantKey, Guid pageId);

    /// <summary>Records the structured log page deleted diagnostic.</summary>
    /// <param name="tenantKey">The tenant key argument.</param>
    /// <param name="pageId">The page id argument.</param>
    [LoggerMessage(Level = LogLevel.Information, Message = "Wiki page deleted from tenant '{TenantKey}': pageId={PageId}")]
    private partial void LogPageDeleted(string tenantKey, Guid pageId);

    /// <summary>Records the structured log search executed diagnostic.</summary>
    /// <param name="tenantKey">The tenant key argument.</param>
    /// <param name="query">The query argument.</param>
    /// <param name="language">The language argument.</param>
    /// <param name="topK">The top k argument.</param>
    /// <param name="resultCount">The result count argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Wiki search on tenant '{TenantKey}': query='{Query}' language='{Language}' topK={TopK} results={ResultCount}")]
    private partial void LogSearchExecuted(string tenantKey, string query, string language, int topK, int resultCount);

    #endregion

    #region IWikiGrain

    /// <inheritdoc/>
    public async Task<Guid> CreatePageAsync(WikiPage page, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Guid.NewGuid();
        var canonicalId = page.CanonicalId == Guid.Empty ? id : page.CanonicalId;
        var newPage = page with { Id = id, CanonicalId = canonicalId, UpdatedAt = DateTimeOffset.UtcNow };
        state.State.Pages[id] = newPage;
        await state.WriteStateAsync(cancellationToken);
        LogPageCreated(this.GetPrimaryKeyString(), id, newPage.Title);
        return id;
    }

    /// <inheritdoc/>
    public async Task UpdatePageAsync(WikiPage page, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var updated = page with { UpdatedAt = DateTimeOffset.UtcNow };
        state.State.Pages[page.Id] = updated;
        await state.WriteStateAsync(cancellationToken);
        LogPageUpdated(this.GetPrimaryKeyString(), page.Id);
    }

    /// <inheritdoc/>
    public Task<WikiPage?> GetPageAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(state.State.Pages.GetValueOrDefault(pageId));
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<WikiPage>> SearchAsync(
        string query,
        string? language = null,
        int topK = 10,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var lower = query.ToLowerInvariant();

        IEnumerable<WikiPage> candidates = state.State.Pages.Values;

        if (!string.IsNullOrWhiteSpace(language))
            candidates = candidates.Where(p => p.Language.Equals(language, StringComparison.OrdinalIgnoreCase));

        var results = candidates
            .Where(p =>
                p.Title.Contains(lower, StringComparison.OrdinalIgnoreCase) ||
                p.Content.Contains(lower, StringComparison.OrdinalIgnoreCase) ||
                p.Tags.Contains(lower, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.UpdatedAt)
            .Take(topK)
            .ToList()
            .AsReadOnly();

        LogSearchExecuted(this.GetPrimaryKeyString(), query, language ?? "*", topK, results.Count);
        return Task.FromResult<IReadOnlyList<WikiPage>>(results);
    }

    /// <inheritdoc/>
    public async Task DeletePageAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        state.State.Pages.Remove(pageId);
        await state.WriteStateAsync(cancellationToken);
        LogPageDeleted(this.GetPrimaryKeyString(), pageId);
    }

    #endregion
}
