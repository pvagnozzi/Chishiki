// -----------------------------------------------------------------------------
// File:        MacOsSerialConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: macOS-specific ISerialConnection backed by System.IO.Ports.
// Created:     2026-07-14
// Modified:    2026-07-15
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.MacOs;

/// <summary>
/// macOS-specific serial connection backed by <see cref="System.IO.Ports.SerialPort"/>.
/// Supports native UART ports (/dev/tty.*) and USB-serial adapters presented as
/// /dev/cu.* or /dev/tty.* device nodes by IOKit.
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed class MacOsSerialConnection : UnixSerialPortConnection
{
    /// <summary>Initialises a new instance of <see cref="MacOsSerialConnection"/>.</summary>
    /// <param name="portName">The macOS port name (e.g. "/dev/tty.usbserial-A10KKNUU").</param>
    /// <param name="options">Options used to configure the serial connection.</param>
    /// <param name="logger">Logger instance for diagnostic output.</param>
    internal MacOsSerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
        : base(portName, options, logger)
    {
    }
}
