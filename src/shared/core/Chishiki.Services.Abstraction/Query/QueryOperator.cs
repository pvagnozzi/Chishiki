// -----------------------------------------------------------------------------
// File:        QueryOperator.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for QueryOperator.
// Created:     2026-09-27
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// Represents operators used to build query filters.
/// </summary>
public enum QueryOperator : byte
{
    /// <summary>
    /// Checks whether a value is null.
    /// </summary>
    IsNull = 0,

    /// <summary>
    /// Checks whether a value is not null.
    /// </summary>
    IsNotNull = 1,

    /// <summary>
    /// Checks whether two values are equal.
    /// </summary>
    Equal = 2,

    /// <summary>
    /// Checks whether two values are not equal (&lt;&gt;).
    /// </summary>
    NotEqual = 3,

    /// <summary>
    /// Checks whether a value is less than another value (&lt;).
    /// </summary>
    Lesser = 4,

    /// <summary>
    /// Checks whether a value is less than or equal to another value (&lt;=).
    /// </summary>
    LesserEqual = 5,

    /// <summary>
    /// Checks whether a value is greater than another value (&gt;).
    /// </summary>
    Greater = 6,

    /// <summary>
    /// Checks whether a value is greater than or equal to another value (&gt;=).
    /// </summary>
    GreaterEqual = 7,

    /// <summary>
    /// Checks whether a string starts with another string.
    /// </summary>
    StartsWith = 8,

    /// <summary>
    /// Checks whether a string ends with another string.
    /// </summary>
    EndsWith = 9,

    /// <summary>
    /// Checks whether a string contains another string.
    /// </summary>
    Contains = 10,

    /// <summary>
    /// Checks whether a string does not contain another string.
    /// </summary>
    NotContains = 11,

    /// <summary>
    /// Checks whether a string does not start with another string.
    /// </summary>
    NotStartsWith = 12,

    /// <summary>
    /// Checks whether a string does not end with another string.
    /// </summary>
    NotEndsWith = 13,

    /// <summary>
    /// Checks whether a value is in a set.
    /// </summary>
    In = 14,

    /// <summary>
    /// Checks whether a value is not in a set.
    /// </summary>
    NotIn = 15,
}

