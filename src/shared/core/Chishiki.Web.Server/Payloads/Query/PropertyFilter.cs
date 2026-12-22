// -----------------------------------------------------------------------------
// File:        PropertyFilter.cs
// Author:      Piergiorgio Vagnozzi
// Description: Query filter payload implementing property filter contract for API endpoints.
// Created:     2026-09-13
// Modified:    2026-09-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services.Abstraction.Query;

namespace Chishiki.Web.Server.Payloads.Query;

/// <summary>
/// Property filter payload.
/// </summary>
/// <param name="Name">The property name to filter.</param>
/// <param name="FilterOperator">The filter operator.</param>
/// <param name="Value">The filter value as string.</param>
/// <param name="ValueType">The declared value type.</param>
/// <param name="IgnoreCasing">Whether string comparisons should ignore casing.</param>
/// <param name="TypeValueEnum">The enum type name when <see cref="QueryValueType.Enum"/> is used.</param>
public sealed record PropertyFilter(
    string Name,
    QueryOperator FilterOperator,
    string? Value,
    QueryValueType ValueType = QueryValueType.String,
    bool IgnoreCasing = false,
    string? TypeValueEnum = null) : IPropertyFilter
{
    /// <summary>
    /// Gets the serialized filter value.
    /// </summary>
    /// <returns>The filter value.</returns>
    public string? GetValue() => Value;
}
