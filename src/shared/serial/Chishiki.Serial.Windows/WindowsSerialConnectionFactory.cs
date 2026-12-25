// -----------------------------------------------------------------------------
// File:        WindowsSerialConnectionFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Windows-specific ISerialConnectionFactory that enumerates COM ports.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.IO.Ports;
using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Windows;

/// <summary>
/// Factory that creates <see cref="WindowsSerialConnection"/> instances and enumerates
/// available COM ports via the Windows registry.
/// </summary>
/// <remarks>Initialises a new instance of <see cref="WindowsSerialConnectionFactory"/>.</remarks>
/// <param name="loggerFactory">Logger factory for diagnostic output.</param>
/// <exception cref="ArgumentNullException">Thrown when <paramref name="loggerFactory"/> is <c>null</c>.</exception>
[SupportedOSPlatform("windows")]
public sealed class WindowsSerialConnectionFactory(ILoggerFactory loggerFactory) : SerialConnectionFactory(loggerFactory)
{
    /// <inheritdoc/>
    /// <remarks>
    /// Returns COM port names enumerated via <see cref="SerialPort.GetPortNames"/>, which reads
    /// the Windows registry under <c>HKLM\HARDWARE\DEVICEMAP\SERIALCOMM</c>.
    /// </remarks>
    public override IReadOnlyList<string> GetAvailablePorts() =>
        [.. SerialPort.GetPortNames().OrderBy(static p => p, StringComparer.OrdinalIgnoreCase)];

    /// <inheritdoc/>
    protected override ISerialConnection CreateConnectionCore(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger) =>
        new WindowsSerialConnection(portName, options, logger);
}
