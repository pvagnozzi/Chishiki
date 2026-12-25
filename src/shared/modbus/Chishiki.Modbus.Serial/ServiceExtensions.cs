// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI extensions for Chishiki.Modbus.Serial.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chishiki.Modbus.Serial;

/// <summary>
/// <see cref="IServiceCollection"/> extensions for the Modbus serial (RTU) library.
/// </summary>
public static class ServiceExtensions
{
    /// <summary>
    /// Registers the Modbus RTU serial implementation, making <see cref="IModbusFactory"/>
    /// resolve to <see cref="SerialModbusFactory"/>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same <paramref name="services"/> for call chaining.</returns>
    public static IServiceCollection AddModbusSerial(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        _ = services.AddModbusCommon();
        _ = services.Replace(ServiceDescriptor.Singleton<IModbusFactory, SerialModbusFactory>());

        return services;
    }
}
