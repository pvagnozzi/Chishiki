// -----------------------------------------------------------------------------
// File:        IosSerialConnectionFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: iOS-specific ISerialConnectionFactory using External Accessory protocols.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using ExternalAccessory;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Ios;

/// <summary>
/// Factory that creates <see cref="IosSerialConnection"/> instances and enumerates
/// available serial ports as MFi accessory protocol strings.
/// </summary>
/// <remarks>Initialises a new instance of <see cref="IosSerialConnectionFactory"/>.</remarks>
/// <param name="loggerFactory">Logger factory for diagnostic output.</param>
/// <exception cref="ArgumentNullException">Thrown when <paramref name="loggerFactory"/> is <c>null</c>.</exception>
[SupportedOSPlatform("ios")]
public sealed class IosSerialConnectionFactory(ILoggerFactory loggerFactory) : SerialConnectionFactory(loggerFactory)
{
    /// <inheritdoc/>
    /// <remarks>
    /// Returns the union of all protocol strings declared by currently connected
    /// <see cref="EAAccessory"/> objects. Each protocol string acts as a logical
    /// "port name" on iOS.
    /// </remarks>
    public override IReadOnlyList<string> GetAvailablePorts() =>
        [.. EAAccessoryManager.SharedAccessoryManager
            .ConnectedAccessories
            .SelectMany(static a => a.ProtocolStrings)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.OrdinalIgnoreCase)];

    /// <inheritdoc/>
    protected override ISerialConnection CreateConnectionCore(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger) =>
        new IosSerialConnection(portName, options, logger);
}
