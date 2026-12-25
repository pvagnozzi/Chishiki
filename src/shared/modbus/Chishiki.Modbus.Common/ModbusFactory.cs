// -----------------------------------------------------------------------------
// File:        ModbusFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Default IModbusFactory implementation that creates transport-agnostic masters/slaves.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Common;

/// <summary>
/// Default implementation of <see cref="IModbusFactory"/>.
/// The RTU/TCP transports are created by the platform-specific sub-factories
/// (<c>Chishiki.Modbus.Serial</c> and <c>Chishiki.Modbus.Tcp</c>); this class
/// wires them into protocol-level masters and slaves.
/// </summary>
public class ModbusFactory : IModbusFactory
{
    /// <summary>Stores logger factory for this type's operations.</summary>
    private readonly ILoggerFactory? _loggerFactory;

    /// <summary>Initialises a new <see cref="ModbusFactory"/>.</summary>
    /// <param name="loggerFactory">Optional logger factory for diagnostic output.</param>
    public ModbusFactory(ILoggerFactory? loggerFactory = null)
    {
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc/>
    public virtual IModbusTransport CreateRtuTransport(Stream stream, ModbusOptions? options = null)
    {
        throw new NotSupportedException(
            "RTU transport creation is provided by Chishiki.Modbus.Serial. " +
            "Use SerialModbusFactory or register AddModbusSerial() in your DI container.");
    }

    /// <inheritdoc/>
    public virtual IModbusTransport CreateTcpTransport(TcpClient client, ModbusOptions? options = null)
    {
        throw new NotSupportedException(
            "TCP transport creation is provided by Chishiki.Modbus.Tcp. " +
            "Use TcpModbusFactory or register AddModbusTcp() in your DI container.");
    }

    /// <inheritdoc/>
    public IModbusMaster CreateMaster(IModbusTransport transport, ModbusOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(transport);

        return new ModbusMaster(
            transport,
            options,
            _loggerFactory?.CreateLogger<ModbusMaster>());
    }

    /// <inheritdoc/>
    public IModbusSlaveDataStore CreateDefaultDataStore(ushort size = 65535) =>
        new ModbusSlaveDataStore(size);

    /// <inheritdoc/>
    public IModbusSlave CreateSlave(
        byte unitId,
        IModbusTransport transport,
        IModbusSlaveDataStore? dataStore = null)
    {
        ArgumentNullException.ThrowIfNull(transport);

        return new ModbusSlave(
            unitId,
            transport,
            dataStore,
            _loggerFactory?.CreateLogger<ModbusSlave>());
    }
}
