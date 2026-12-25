// -----------------------------------------------------------------------------
// File:        LinuxSerialConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Linux-specific ISerialConnection backed by System.IO.Ports.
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

namespace Chishiki.Serial.Linux;

/// <summary>
/// Linux-specific serial connection backed by <see cref="System.IO.Ports.SerialPort"/>.
/// Supports standard UART ports (/dev/ttyS*), USB-serial adapters (/dev/ttyUSB*),
/// and CDC ACM devices (/dev/ttyACM*).
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class LinuxSerialConnection : UnixSerialPortConnection
{
    /// <summary>Initialises a new instance of <see cref="LinuxSerialConnection"/>.</summary>
    /// <param name="portName">The Linux port name (e.g. "/dev/ttyUSB0", "/dev/ttyACM0").</param>
    /// <param name="options">Options used to configure the serial connection.</param>
    /// <param name="logger">Logger instance for diagnostic output.</param>
    internal LinuxSerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
        : base(portName, options, logger)
    {
    }
}
