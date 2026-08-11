// -----------------------------------------------------------------------------
// File:        MacOsSerialConnectionFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: macOS-specific ISerialConnectionFactory that discovers /dev/tty.* ports.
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

namespace Chishiki.Serial.MacOs;

/// <summary>
/// Factory that creates <see cref="MacOsSerialConnection"/> instances and enumerates
/// available serial ports by scanning <c>/dev</c> for IOKit-registered tty nodes.
/// </summary>
/// <remarks>Initialises a new instance of <see cref="MacOsSerialConnectionFactory"/>.</remarks>
/// <param name="loggerFactory">Logger factory for diagnostic output.</param>
/// <exception cref="ArgumentNullException">Thrown when <paramref name="loggerFactory"/> is <c>null</c>.</exception>
[SupportedOSPlatform("macos")]
public sealed class MacOsSerialConnectionFactory(ILoggerFactory loggerFactory) : SerialConnectionFactory(loggerFactory)
{
    /// <summary>
    /// Glob patterns used when scanning <c>/dev</c> for serial ports on macOS.
    /// The <c>cu.*</c> prefix represents call-up (outgoing) devices which are preferred
    /// for serial communication; <c>tty.*</c> represents the corresponding dial-in device.
    /// </summary>
    private static readonly string[] PortPatterns =
    [
        "/dev/cu.usbserial*",   // FTDI, CH340, CP210x USB-serial adapters
        "/dev/cu.usbmodem*",    // CDC ACM (Arduino, STM32, …)
        "/dev/cu.SLAB_USBtoUART*", // Silicon Labs adapters
        "/dev/cu.*",            // All other call-up devices
        "/dev/tty.usbserial*",
        "/dev/tty.usbmodem*",
    ];

    /// <inheritdoc/>
    /// <remarks>
    /// Scans <c>/dev</c> using IOKit-style naming patterns. Duplicate entries from
    /// overlapping patterns are removed. The result is sorted alphabetically.
    /// </remarks>
    public override IReadOnlyList<string> GetAvailablePorts()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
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
                foreach (var file in Directory.EnumerateFiles(directory, searchPattern))
                {
                    if (seen.Add(file))
                    {
                        ports.Add(file);
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Skip entries we cannot enumerate.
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
        new MacOsSerialConnection(portName, options, logger);
}
