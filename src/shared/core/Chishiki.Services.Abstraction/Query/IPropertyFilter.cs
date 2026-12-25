// -----------------------------------------------------------------------------
// File:        IPropertyFilter.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IPropertyFilter.
// Created:     2026-09-27
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// Property filter interface.
/// </summary>
public interface IPropertyFilter : IPropertyPredicate
{
    /// <summary>
    /// Gets the filter operator
    /// </summary>
    QueryOperator FilterOperator { get; }

    /// <summary>
    /// Gets the value type.
    /// </summary>
    QueryValueType ValueType { get; }

    /// <summary>Gets whether string comparisons ignore casing.</summary>
    bool IgnoreCasing { get; }

    /// <summary>Gets the enum type associated with the filter value, if specified.</summary>
    string? TypeValueEnum { get; }

    /// <summary>
    /// Gets the values.
    /// </summary>
    /// <returns>Filter values</returns>
    string? GetValue();
}
