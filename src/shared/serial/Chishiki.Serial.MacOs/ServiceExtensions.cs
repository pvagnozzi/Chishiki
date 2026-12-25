// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI extensions registering the macOS serial implementation.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chishiki.Serial.MacOs;

/// <summary>
/// Provides <see cref="IServiceCollection"/> extension methods for the macOS serial library.
/// </summary>
[SupportedOSPlatform("macos")]
public static class ServiceExtensions
{
    /// <summary>
    /// Registers the macOS serial implementation so that <see cref="ISerialConnectionFactory"/>
    /// resolves to <see cref="MacOsSerialConnectionFactory"/>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> for call chaining.</returns>
    public static IServiceCollection AddMacOsSerial(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<ISerialConnectionFactory, MacOsSerialConnectionFactory>();

        return services;
    }
}
