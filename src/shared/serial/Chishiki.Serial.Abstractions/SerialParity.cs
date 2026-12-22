// -----------------------------------------------------------------------------
// File:        SerialParity.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for SerialParity.
// Created:     2026-06-11
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Serial.Abstractions;

/// <summary>Parita supportate.</summary>
public enum SerialParity
{
    /// <summary>Nessuna.</summary>
    None,

    /// <summary>Dispari.</summary>
    Odd,

    /// <summary>Pari.</summary>
    Even,

    /// <summary>Mark.</summary>
    Mark,

    /// <summary>Space.</summary>
    Space
}
