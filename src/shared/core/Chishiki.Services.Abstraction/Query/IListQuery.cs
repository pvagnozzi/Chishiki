// -----------------------------------------------------------------------------
// File:        IListQuery.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IListQuery.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// List query interface.
/// </summary>
/// <seealso cref="IQuery" />
public interface IListQuery : IQuery
{
    /// <summary>
    /// Gets the filters.
    /// </summary>
    /// <returns></returns>
    IPropertyFilter[] GetFilters();

    /// <summary>
    /// Gets the sorts.
    /// </summary>
    /// <returns></returns>
    IPropertySortPredicate[] GetSorts();
}
