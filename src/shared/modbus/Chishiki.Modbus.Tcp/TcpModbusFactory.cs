// -----------------------------------------------------------------------------
// File:        TcpModbusFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory for creating Modbus TCP masters and slaves.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Tcp;

/// <summary>
/// <see cref="IModbusFactory"/> that creates Modbus TCP masters, slaves, and
/// multi-client slave networks.
/// </summary>
public sealed class TcpModbusFactory : ModbusFactory
{
    /// <summary>Stores logger factory for this type's operations.</summary>
    private readonly ILoggerFactory? _loggerFactory;

    /// <summary>Initialises a new <see cref="TcpModbusFactory"/>.</summary>
    /// <param name="loggerFactory">Optional logger factory for diagnostic output.</param>
    public TcpModbusFactory(ILoggerFactory? loggerFactory = null)
        : base(loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc/>
    public override IModbusTransport CreateTcpTransport(TcpClient client, ModbusOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        return new ModbusTcpTransport(client);
    }

    /// <summary>Creates a TCP transport from host/port connection options.</summary>
    /// <param name="options">Connection options including <see cref="ModbusTcpOptions.Host"/> and <see cref="ModbusTcpOptions.Port"/>.</param>
    /// <returns>A new <see cref="ModbusTcpTransport"/> (not yet connected).</returns>
    public static IModbusTransport CreateTcpTransport(ModbusTcpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new ModbusTcpTransport(options);
    }

    /// <summary>
    /// Convenience method: creates a TCP transport and wraps it in a master.
    /// </summary>
    /// <param name="options">TCP connection options.</param>
    /// <returns>A new <see cref="IModbusMaster"/> using TCP framing.</returns>
    public IModbusMaster CreateTcpMaster(ModbusTcpOptions? options = null)
    {
        var transport = new ModbusTcpTransport(options);
        return CreateMaster(transport, options?.MasterOptions);
    }

    /// <summary>
    /// Creates a Modbus TCP slave network that accepts multiple client connections.
    /// </summary>
    /// <param name="options">Network options (port, timeouts).</param>
    /// <returns>A new <see cref="TcpModbusSlaveNetwork"/>.</returns>
    public TcpModbusSlaveNetwork CreateSlaveNetwork(ModbusTcpOptions? options = null) =>
        new(_loggerFactory is not null ? options : options, _loggerFactory);
}
