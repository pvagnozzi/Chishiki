// -----------------------------------------------------------------------------
// File:        SerialSignalChangedEventArgs.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for SerialSignalChangedEventArgs.
// Created:     2026-06-11
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Serial.Abstractions;

/// <summary>Stato dei segnali hardware della seriale.</summary>
/// <remarks>Crea un nuovo snapshot dei segnali.</remarks>
public class SerialSignalChangedEventArgs(bool ctsHolding, bool dsrHolding, bool cdHolding) : EventArgs
{
    /// <summary>Stato del segnale CTS.</summary>
    public bool CtsHolding { get; } = ctsHolding;

    /// <summary>Stato del segnale DSR.</summary>
    public bool DsrHolding { get; } = dsrHolding;

    /// <summary>Stato del segnale CD.</summary>
    public bool CdHolding { get; } = cdHolding;
}
