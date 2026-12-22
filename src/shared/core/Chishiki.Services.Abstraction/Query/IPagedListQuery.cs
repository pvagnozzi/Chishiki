// -----------------------------------------------------------------------------
// File:        IPagedListQuery.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IPagedListQuery.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// Paged list query interface
/// </summary>
/// <seealso cref="IListQuery" />
public interface IPagedListQuery : IListQuery
{
    /// <summary>
    /// Gets the index of the page.
    /// </summary>
    /// <value>
    /// The index of the page.
    /// </value>
    int PageIndex { get; }

    /// <summary>
    /// Gets the size of the page.
    /// </summary>
    /// <value>
    /// The size of the page.
    /// </value>
    int PageSize { get; }
}
