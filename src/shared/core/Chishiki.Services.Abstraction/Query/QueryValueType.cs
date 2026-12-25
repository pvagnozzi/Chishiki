// -----------------------------------------------------------------------------
// File:        QueryValueType.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for QueryValueType.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// Query Value type.
/// </summary>
[Flags]
public enum QueryValueType : byte
{
    /// <summary>
    /// String type.
    /// </summary>
    String = 1,

    /// <summary>
    /// Integer number type
    /// </summary>
    Integer = 2,

    /// <summary>
    /// Double precision floating point number
    /// </summary>
    Double = 3,

    /// <summary>
    /// Decimal number
    /// </summary>
    Decimal = 4,

    /// <summary>
    /// Date/Time type
    /// </summary>
    DateTimeOffset = 5,

    /// <summary>
    /// Boolean type.
    /// </summary>
    Boolean = 6,

    /// <summary>
    /// Guid type.
    /// </summary>
    Guid = 7,

    /// <summary>
    /// Enum type.
    /// </summary>
    Enum = 8
}
