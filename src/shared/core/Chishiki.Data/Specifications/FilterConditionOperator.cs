// -----------------------------------------------------------------------------
// File:        FilterConditionOperator.cs
// Author:      Piergiorgio Vagnozzi
// Description: Enumeration of filter condition operators for query specifications.
// Created:     2024-04-15
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
namespace Chishiki.Data.Specifications;

/// <summary>Specifies the operators available for filter conditions.</summary>
public enum FilterConditionOperator
{
    /// <summary>Checks whether a value is null.</summary>
    IsNull,

    /// <summary>Checks whether a value is not null.</summary>
    IsNotNull,

    /// <summary>Checks whether two values are equal.</summary>
    Equal,

    /// <summary>Checks whether two values are not equal (&lt;&gt;).</summary>
    NotEqual,

    /// <summary>Checks whether a value is less than another value (&lt;).</summary>
    Lesser,

    /// <summary>Checks whether a value is less than or equal to another value (&lt;=).</summary>
    LesserEqual,

    /// <summary>Checks whether a value is greater than another value (&gt;).</summary>
    Greater,

    /// <summary>Checks whether a value is greater than or equal to another value (&gt;=).</summary>
    GreaterEqual,

    /// <summary>Checks whether a string starts with another string.</summary>
    StartsWith,

    /// <summary>Checks whether a string ends with another string.</summary>
    EndsWith,

    /// <summary>Checks whether a string contains another string.</summary>
    Contains,

    /// <summary>Checks whether a string does not contain another string.</summary>
    NotContains,

    /// <summary>Checks whether a string does not start with another string.</summary>
    NotStartsWith,

    /// <summary>Checks whether a string does not end with another string.</summary>
    NotEndsWith,

    /// <summary>Checks whether a value is in a set.</summary>
    In,

    /// <summary>Checks whether a value is not in a set.</summary>
    NotIn,
}


