// -----------------------------------------------------------------------------
// File:        SerialDataReceivedEventArgs.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for SerialDataReceivedEventArgs.
// Created:     2026-06-11
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Serial.Abstractions;

/// <summary>Dati ricevuti.</summary>
/// <remarks>Crea un nuovo evento.</remarks>
public sealed class SerialDataReceivedEventArgs(byte[] data) : EventArgs
{
    /// <summary>Dati.</summary>
    public byte[] Data { get; } = data;
}
