// -----------------------------------------------------------------------------
// File:        SerialModbusFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory for creating Modbus RTU masters and slaves over serial connections.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Common;
using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Serial;

/// <summary>
/// <see cref="IModbusFactory"/> that creates Modbus RTU masters and slaves over
/// <see cref="ISerialConnection"/> instances.
/// </summary>
public sealed class SerialModbusFactory : ModbusFactory
{
    /// <summary>Stores logger factory for this type's operations.</summary>
    private readonly ILoggerFactory? _loggerFactory;

    /// <summary>Initialises a new <see cref="SerialModbusFactory"/>.</summary>
    /// <param name="loggerFactory">Optional logger factory for diagnostic output.</param>
    public SerialModbusFactory(ILoggerFactory? loggerFactory = null)
        : base(loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }

    /// <summary>
    /// Creates an RTU transport wrapping an existing serial connection.
    /// </summary>
    /// <param name="serial">An already-configured (not necessarily open) serial connection.</param>
    /// <param name="options">Optional RTU transport options.</param>
    /// <returns>A new <see cref="ModbusRtuTransport"/>.</returns>
    public static IModbusTransport CreateRtuTransport(ISerialConnection serial, ModbusRtuOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(serial);
        return new ModbusRtuTransport(serial, options);
    }

    /// <inheritdoc/>
    public override IModbusTransport CreateRtuTransport(Stream stream, ModbusOptions? options = null)
    {
        // Not used for serial-specific factory; use the ISerialConnection overload.
        throw new NotSupportedException(
            "Use CreateRtuTransport(ISerialConnection, ModbusRtuOptions) for RTU over serial port.");
    }

    /// <inheritdoc/>
    public override IModbusTransport CreateTcpTransport(TcpClient client, ModbusOptions? options = null)
    {
        throw new NotSupportedException(
            "TCP transport is provided by SerialModbusFactory. " +
            "Use TcpModbusFactory for TCP connections.");
    }

    /// <summary>
    /// Convenience method: creates an RTU transport and wraps it in a master.
    /// </summary>
    /// <param name="serial">An already-configured serial connection.</param>
    /// <param name="rtuOptions">Optional RTU options.</param>
    /// <returns>A new <see cref="IModbusMaster"/> using RTU framing.</returns>
    public IModbusMaster CreateRtuMaster(ISerialConnection serial, ModbusRtuOptions? rtuOptions = null)
    {
        var transport = CreateRtuTransport(serial, rtuOptions);
        return CreateMaster(transport, rtuOptions?.MasterOptions);
    }

    /// <summary>
    /// Convenience method: creates an RTU transport and wraps it in a slave.
    /// </summary>
    /// <param name="unitId">Slave unit identifier (1–247).</param>
    /// <param name="serial">An already-configured serial connection.</param>
    /// <param name="dataStore">Optional data store.</param>
    /// <param name="rtuOptions">Optional RTU options.</param>
    /// <returns>A new <see cref="IModbusSlave"/> using RTU framing.</returns>
    public IModbusSlave CreateRtuSlave(
        byte unitId,
        ISerialConnection serial,
        IModbusSlaveDataStore? dataStore = null,
        ModbusRtuOptions? rtuOptions = null)
    {
        var transport = CreateRtuTransport(serial, rtuOptions);
        return CreateSlave(unitId, transport, dataStore);
    }
}
