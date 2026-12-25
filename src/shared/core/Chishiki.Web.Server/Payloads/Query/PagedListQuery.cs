// -----------------------------------------------------------------------------
// File:        PagedListQuery.cs
// Author:      Piergiorgio Vagnozzi
// Description: Paged list query payload extending list query with page metadata.
// Created:     2026-09-13
// Modified:    2026-09-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services.Abstraction.Query;

namespace Chishiki.Web.Server.Payloads.Query;

/// <summary>
/// Paged list query payload.
/// </summary>
public sealed class PagedListQuery : ListQuery, IPagedListQuery
{
    /// <summary>
    /// Gets or sets the zero-based page index.
    /// </summary>
    public int PageIndex { get; init; }

    /// <summary>
    /// Gets or sets the requested page size.
    /// </summary>
    public int PageSize { get; init; } = 10;
}
