// -----------------------------------------------------------------------------
// File:        AndroidSerialConnectionFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Android-specific ISerialConnectionFactory using USB Host API.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Android.Hardware.Usb;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Android;

/// <summary>
/// Factory that creates <see cref="AndroidSerialConnection"/> instances and enumerates
/// available USB serial devices via <see cref="UsbManager"/>.
/// </summary>
[SupportedOSPlatform("android21.0")]
public sealed class AndroidSerialConnectionFactory : SerialConnectionFactory
{
    /// <summary>Stores usb manager for this type's operations.</summary>
    private readonly UsbManager _usbManager;

    /// <summary>Initialises a new instance of <see cref="AndroidSerialConnectionFactory"/>.</summary>
    /// <param name="loggerFactory">Logger factory for diagnostic output.</param>
    /// <param name="usbManager">The Android USB manager used to enumerate and open USB devices.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="loggerFactory"/> or <paramref name="usbManager"/> is <c>null</c>.
    /// </exception>
    public AndroidSerialConnectionFactory(ILoggerFactory loggerFactory, UsbManager usbManager)
        : base(loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(usbManager);
        _usbManager = usbManager;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Returns the <see cref="UsbDevice.DeviceName"/> of each device currently enumerated by
    /// <see cref="UsbManager"/>. Device names take the form "/dev/bus/usb/NNN/MMM" and act
    /// as port identifiers on Android. Only devices for which USB Host permission has been
    /// granted are included.
    /// </remarks>
    public override IReadOnlyList<string> GetAvailablePorts()
    {
        if (_usbManager.DeviceList is not { } list)
        {
            return [];
        }

        return list.Values
            .OfType<UsbDevice>()
            .Where(d => _usbManager.HasPermission(d))
            .Select(static d => d.DeviceName ?? string.Empty)
            .Where(static n => !string.IsNullOrEmpty(n))
            .OrderBy(static n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <inheritdoc/>
    protected override ISerialConnection CreateConnectionCore(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger) =>
        new AndroidSerialConnection(portName, options, logger, _usbManager);
}
