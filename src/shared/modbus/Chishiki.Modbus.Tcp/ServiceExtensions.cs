// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI extensions for Chishiki.Modbus.Tcp.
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

namespace Chishiki.Modbus.Tcp;

/// <summary>
/// <see cref="IServiceCollection"/> extensions for the Modbus TCP library.
/// </summary>
public static class ServiceExtensions
{
    /// <summary>
    /// Registers the Modbus TCP implementation, making <see cref="IModbusFactory"/>
    /// resolve to <see cref="TcpModbusFactory"/>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="options">Optional TCP connection options registered as a singleton.</param>
    /// <returns>The same <paramref name="services"/> for call chaining.</returns>
    public static IServiceCollection AddModbusTcp(
        this IServiceCollection services,
        ModbusTcpOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        _ = services.AddModbusCommon();
        _ = services.Replace(ServiceDescriptor.Singleton<IModbusFactory, TcpModbusFactory>());

        if (options is not null)
        {
            services.TryAddSingleton(options);
        }

        return services;
    }
}
