// -----------------------------------------------------------------------------
// File:        IPropertySortPredicate.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IPropertySortPredicate.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// Property sort predicate.
/// </summary>
public interface IPropertySortPredicate : IPropertyPredicate
{
    /// <summary>
    /// Gets or sets a value indicating whether if the sort is descending.
    /// </summary>
    bool Descending { get; }
}
