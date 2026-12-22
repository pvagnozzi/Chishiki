// -----------------------------------------------------------------------------
// File:        SerialStopBits.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for SerialStopBits.
// Created:     2026-06-11
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Serial.Abstractions;

/// <summary>Bit di stop supportati.</summary>
public enum SerialStopBits
{
    /// <summary>Nessuno.</summary>
    None,

    /// <summary>Uno.</summary>
    One,

    /// <summary>Due.</summary>
    Two,

    /// <summary>Uno e mezzo.</summary>
    OnePointFive
}
