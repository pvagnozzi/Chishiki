// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI extensions for Chishiki.Modbus.Common.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chishiki.Modbus.Common;

/// <summary>
/// <see cref="IServiceCollection"/> extensions for the Modbus common library.
/// </summary>
public static class ServiceExtensions
{
    /// <summary>
    /// Registers common Modbus infrastructure (data store, factory base).
    /// Transport-specific registrations are provided by <c>AddModbusSerial()</c>
    /// and <c>AddModbusTcp()</c>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> for call chaining.</returns>
    public static IServiceCollection AddModbusCommon(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IModbusFactory, ModbusFactory>();

        return services;
    }
}
