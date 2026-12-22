// -----------------------------------------------------------------------------
// File:        SerialHandshake.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for SerialHandshake.
// Created:     2026-06-11
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Serial.Abstractions;

/// <summary>Handshake supportati.</summary>
public enum SerialHandshake
{
    /// <summary>Nessuno.</summary>
    None,

    /// <summary>XOn/XOff.</summary>
    XOnXOff,

    /// <summary>Request To Send.</summary>
    RequestToSend,

    /// <summary>Request To Send con XOn/XOff.</summary>
    RequestToSendXOnXOff
}
