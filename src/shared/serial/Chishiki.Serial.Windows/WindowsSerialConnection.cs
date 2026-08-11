// -----------------------------------------------------------------------------
// File:        WindowsSerialConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Windows-specific ISerialConnection implementation backed by System.IO.Ports.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Windows;

/// <summary>
/// Windows-specific serial connection backed by <see cref="System.IO.Ports.SerialPort"/>.
/// Supports COM ports (COM1–COM256) and virtual COM ports presented by USB-serial adapters.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsSerialConnection : SerialPortConnection
{
    /// <summary>Initialises a new instance of <see cref="WindowsSerialConnection"/>.</summary>
    /// <param name="portName">The Windows COM port name (e.g. "COM1", "COM10").</param>
    /// <param name="options">Options used to configure the serial connection.</param>
    /// <param name="logger">Logger instance for diagnostic output.</param>
    internal WindowsSerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
        : base(portName, options, logger)
    {
    }
}
