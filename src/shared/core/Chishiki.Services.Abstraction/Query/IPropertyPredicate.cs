// -----------------------------------------------------------------------------
// File:        IPropertyPredicate.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IPropertyPredicate.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// Property predicate interface
/// </summary>
public interface IPropertyPredicate
{
    /// <summary>
    /// Gets the property names.
    /// </summary>
    string Name { get; }
}
