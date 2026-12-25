// -----------------------------------------------------------------------------
// File:        LinuxSerialConnectionFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Linux-specific ISerialConnectionFactory that discovers /dev/tty* ports.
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

namespace Chishiki.Serial.Linux;

/// <summary>
/// Factory that creates <see cref="LinuxSerialConnection"/> instances and enumerates
/// available serial ports by scanning the <c>/dev</c> filesystem.
/// </summary>
/// <remarks>Initialises a new instance of <see cref="LinuxSerialConnectionFactory"/>.</remarks>
/// <param name="loggerFactory">Logger factory for diagnostic output.</param>
/// <exception cref="ArgumentNullException">Thrown when <paramref name="loggerFactory"/> is <c>null</c>.</exception>
[SupportedOSPlatform("linux")]
public sealed class LinuxSerialConnectionFactory(ILoggerFactory loggerFactory) : SerialConnectionFactory(loggerFactory)
{
    /// <summary>
    /// Glob patterns used when scanning <c>/dev</c> for serial ports.
    /// Covers standard UART, USB-serial, CDC ACM, and Bluetooth serial devices.
    /// </summary>
    private static readonly string[] PortPatterns =
    [
        "/dev/ttyS*",      // Standard UART
        "/dev/ttyUSB*",    // USB-to-serial adapters (FTDI, CP210x, CH340, PL2303, …)
        "/dev/ttyACM*",    // CDC ACM (Arduino, Modem, …)
        "/dev/ttyAMA*",    // Raspberry Pi / ARM UART
        "/dev/rfcomm*",    // Bluetooth SPP
    ];

    /// <inheritdoc/>
    /// <remarks>
    /// Scans <c>/dev</c> using common tty patterns. Ports are sorted alphabetically.
    /// Requires read permission on the matching device nodes (typically achieved via
    /// membership of the <c>dialout</c> group).
    /// </remarks>
    public override IReadOnlyList<string> GetAvailablePorts()
    {
        var ports = new List<string>();

        foreach (var pattern in PortPatterns)
        {
            var directory = Path.GetDirectoryName(pattern) ?? "/dev";
            var searchPattern = Path.GetFileName(pattern);

            if (!Directory.Exists(directory))
            {
                continue;
            }

            try
            {
                ports.AddRange(Directory.EnumerateFiles(directory, searchPattern));
            }
            catch (UnauthorizedAccessException)
            {
                // Skip directories we cannot read.
            }
        }

        ports.Sort(StringComparer.OrdinalIgnoreCase);
        return ports;
    }

    /// <inheritdoc/>
    protected override ISerialConnection CreateConnectionCore(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger) =>
        new LinuxSerialConnection(portName, options, logger);
}
