// -----------------------------------------------------------------------------
// File:        ListQuery.cs
// Author:      Piergiorgio Vagnozzi
// Description: List query payload for filtering and sorting API list endpoints.
// Created:     2026-09-13
// Modified:    2026-09-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services.Abstraction.Query;

namespace Chishiki.Web.Server.Payloads.Query;

/// <summary>
/// List query payload.
/// </summary>
public class ListQuery : IListQuery
{
    /// <summary>
    /// Gets or sets the correlation id.
    /// </summary>
    public Guid CorrelationId { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the property filters.
    /// </summary>
    public PropertyFilter[] Filters { get; init; } = [];

    /// <summary>
    /// Gets or sets the property sorts.
    /// </summary>
    public PropertySortPredicate[] Sorts { get; init; } = [];

    /// <summary>
    /// Gets the filter predicates.
    /// </summary>
    /// <returns>The filter predicates.</returns>
    public IPropertyFilter[] GetFilters() => Filters;

    /// <summary>
    /// Gets the sort predicates.
    /// </summary>
    /// <returns>The sort predicates.</returns>
    public IPropertySortPredicate[] GetSorts() => Sorts;
}
