// -----------------------------------------------------------------------------
// File:        BmsException.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exception thrown by BMS master/slave on protocol or communication errors.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>
/// Thrown when a BMS command fails, returns an error code, or the
/// transport encounters a framing/checksum error.
/// </summary>
public sealed class BmsException : IOException
{
    /// <summary>BMS protocol that produced the error.</summary>
    public BmsProtocol Protocol { get; }

    /// <summary>Initialises a communication-level BMS exception.</summary>
    public BmsException(BmsProtocol protocol, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Protocol = protocol;
    }
}
