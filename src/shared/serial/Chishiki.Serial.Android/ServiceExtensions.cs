// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI extensions registering the Android serial implementation.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Android.Hardware.Usb;
using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chishiki.Serial.Android;

/// <summary>
/// Provides <see cref="IServiceCollection"/> extension methods for the Android serial library.
/// </summary>
[SupportedOSPlatform("android21.0")]
public static class ServiceExtensions
{
    /// <summary>
    /// Registers the Android serial implementation so that <see cref="ISerialConnectionFactory"/>
    /// resolves to <see cref="AndroidSerialConnectionFactory"/>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="usbManager">
    /// The <see cref="UsbManager"/> obtained from the Android application context.
    /// This is typically resolved from the Activity or Application before calling this method.
    /// </param>
    /// <returns>The same <paramref name="services"/> for call chaining.</returns>
    public static IServiceCollection AddAndroidSerial(
        this IServiceCollection services,
        UsbManager usbManager)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(usbManager);

        services.TryAddSingleton<ISerialConnectionFactory>(
            provider => new AndroidSerialConnectionFactory(
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>(),
                usbManager));

        return services;
    }
}
