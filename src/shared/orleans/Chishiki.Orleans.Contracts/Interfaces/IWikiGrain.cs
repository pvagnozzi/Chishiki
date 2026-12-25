// -----------------------------------------------------------------------------
// File:        IWikiGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain interface for the LLMWiki knowledge base.
// Created:     2026-07-20
// Modified:    2026-07-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Orleans.Contracts.Models;

namespace Chishiki.Orleans.Contracts.Interfaces;

/// <summary>
/// Provides CRUD and search operations for the LLMWiki — a structured, multilingual
/// knowledge base backed by Qdrant (vectors) and PostgreSQL (metadata + content).
/// </summary>
/// <remarks>Keyed by tenant identifier (string).</remarks>
[Alias("IWikiGrain")]
public interface IWikiGrain : IGrainWithStringKey
{
    /// <summary>Creates a new Wiki page and returns its assigned identifier.</summary>
    /// <param name="page">The page to create. <see cref="WikiPage.Id"/> is ignored; a new ID is assigned.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The <see cref="Guid"/> of the newly created page.</returns>
    [Alias("CreatePage")]
    Task<Guid> CreatePageAsync(WikiPage page, CancellationToken cancellationToken = default);

    /// <summary>Updates an existing Wiki page.</summary>
    /// <param name="page">The updated page. Must include a valid <see cref="WikiPage.Id"/>.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("UpdatePage")]
    Task UpdatePageAsync(WikiPage page, CancellationToken cancellationToken = default);

    /// <summary>Returns a Wiki page by its identifier.</summary>
    /// <param name="pageId">The page identifier.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The <see cref="WikiPage"/> or <c>null</c> when not found.</returns>
    [Alias("GetPage")]
    Task<WikiPage?> GetPageAsync(Guid pageId, CancellationToken cancellationToken = default);

    /// <summary>Searches the Wiki using semantic (vector) and keyword search.</summary>
    /// <param name="query">The natural-language or keyword search query.</param>
    /// <param name="language">Optional language filter (e.g. "en", "it").</param>
    /// <param name="topK">Maximum number of results to return.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("Search")]
    Task<IReadOnlyList<WikiPage>> SearchAsync(string query, string? language = null, int topK = 10, CancellationToken cancellationToken = default);

    /// <summary>Deletes a Wiki page and removes its vector embedding.</summary>
    /// <param name="pageId">The page identifier to delete.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("DeletePage")]
    Task DeletePageAsync(Guid pageId, CancellationToken cancellationToken = default);
}
