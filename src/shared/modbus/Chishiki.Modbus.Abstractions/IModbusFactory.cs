// -----------------------------------------------------------------------------
// File:        IModbusFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory interface for creating Modbus masters and slaves.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net.Sockets;

namespace Chishiki.Modbus.Abstractions;

/// <summary>
/// Factory for creating platform-agnostic Modbus master and slave instances.
/// </summary>
public interface IModbusFactory
{
    #region Transport creation

    /// <summary>Creates an RTU transport over an already-open raw stream (e.g. SerialPort.BaseStream).</summary>
    /// <param name="stream">The raw byte stream.</param>
    /// <param name="options">Optional master options.</param>
    IModbusTransport CreateRtuTransport(Stream stream, ModbusOptions? options = null);

    /// <summary>Creates a TCP transport using a connected <see cref="TcpClient"/>.</summary>
    /// <param name="client">An already-connected TCP client.</param>
    /// <param name="options">Optional master options.</param>
    IModbusTransport CreateTcpTransport(TcpClient client, ModbusOptions? options = null);

    #endregion

    #region Master creation

    /// <summary>Creates a Modbus master that communicates over the supplied <paramref name="transport"/>.</summary>
    /// <param name="transport">The transport (RTU or TCP).</param>
    /// <param name="options">Optional master options.</param>
    IModbusMaster CreateMaster(IModbusTransport transport, ModbusOptions? options = null);

    #endregion

    #region Slave creation

    /// <summary>Creates a default in-memory <see cref="IModbusSlaveDataStore"/>.</summary>
    /// <param name="size">Number of addressable entries per table (applies to all four tables).</param>
    IModbusSlaveDataStore CreateDefaultDataStore(ushort size = 65535);

    /// <summary>Creates a Modbus slave that responds over the supplied <paramref name="transport"/>.</summary>
    /// <param name="unitId">Slave unit identifier (1–247).</param>
    /// <param name="transport">The transport (RTU or TCP).</param>
    /// <param name="dataStore">Optional data store; a new default store is created when <c>null</c>.</param>
    IModbusSlave CreateSlave(byte unitId, IModbusTransport transport, IModbusSlaveDataStore? dataStore = null);

    #endregion
}
