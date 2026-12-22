// -----------------------------------------------------------------------------
// File:        SerialTextReceivedEventArgs.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for SerialTextReceivedEventArgs.
// Created:     2026-06-11
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Serial.Abstractions;

/// <summary>Testo ricevuto.</summary>
/// <remarks>Crea un nuovo evento.</remarks>
public class SerialTextReceivedEventArgs(string text) : EventArgs
{
    /// <summary>Testo.</summary>
    public string Text { get; } = text;
}
