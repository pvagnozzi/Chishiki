// -----------------------------------------------------------------------------
// File:        FilterConditionExpression.cs
// Author:      Piergiorgio Vagnozzi
// Description: Record representing a filter condition expression in query specifications.
// Created:     2024-04-15
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
namespace Chishiki.Data.Specifications;

/// <summary>Represents a filter condition expression in query specifications.</summary>
/// <remarks>
/// This record combines property-level filtering with specific operators and values,
/// enabling flexible query filtering with support for case-sensitive/insensitive matching.
/// </remarks>
/// <param name="PropertyName">The name of the property to filter on.</param>
/// <param name="ConditionOperator">The comparison operator to apply.</param>
/// <param name="Value">The value to compare against, or <see langword="null"/> for null checks.</param>
/// <param name="IgnoreCasing">Whether string comparisons ignore casing.</param>
/// <seealso cref="PropertyExpression" />
/// <seealso cref="IFilterConditionExpression" />
public record FilterConditionExpression(
    string PropertyName,
    FilterConditionOperator ConditionOperator,
    object? Value = null,
    bool IgnoreCasing = false)
    : PropertyExpression(PropertyName), IFilterConditionExpression;


