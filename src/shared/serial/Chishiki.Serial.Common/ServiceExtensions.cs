// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Dependency-injection extensions for the serial-common library.
// Created:     2026-04-26
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chishiki.Serial.Common;

/// <summary>
/// Provides <see cref="IServiceCollection"/> extension methods for the serial-common library.
/// </summary>
public static class ServiceExtensions
{
    /// <summary>
    /// Registers the serial-common infrastructure.
    /// Platform projects should call their own <c>AddXxxSerial</c> extension instead of
    /// this method, which only registers the shared options infrastructure.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> for call chaining.</returns>
    public static IServiceCollection AddSerialCommon(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Reserve a place for the platform factory so callers can resolve ISerialConnectionFactory
        // without coupling to a specific platform type. The actual registration is provided by
        // each platform package's AddXxxSerial() extension.
        services.TryAddSingleton<ISerialConnectionFactory>(
            _ => throw new InvalidOperationException(
                "No platform-specific ISerialConnectionFactory was registered. " +
                "Call AddWindowsSerial(), AddLinuxSerial(), AddMacOsSerial(), " +
                "AddIosSerial(), or AddAndroidSerial() before resolving ISerialConnectionFactory."));

        return services;
    }
}
