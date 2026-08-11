// -----------------------------------------------------------------------------
// File:        TcpModbusSlaveNetwork.cs
// Author:      Piergiorgio Vagnozzi
// Description: Multi-client Modbus TCP slave network that listens for connections.
// Created:     2026-07-14
// Modified:    2026-08-10
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Tcp;

/// <summary>
/// Modbus TCP slave network that listens on a TCP endpoint and dispatches incoming
/// connections to registered <see cref="IModbusSlave"/> instances.
/// Each accepted connection runs its own slave loop on a dedicated <see cref="Task"/>.
/// </summary>
public sealed class TcpModbusSlaveNetwork : IDisposable
{
    #region Fields

    private readonly Dictionary<byte, IModbusSlaveDataStore> _stores = [];
    private readonly ModbusTcpOptions _options;
    private readonly ILoggerFactory? _loggerFactory;
    private readonly ILogger _logger;
    private TcpListener? _listener;
    private bool _disposed;

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="TcpModbusSlaveNetwork"/>.</summary>
    /// <param name="options">TCP listener options. The <see cref="ModbusTcpOptions.Port"/> is used.</param>
    /// <param name="loggerFactory">Optional logger factory.</param>
    public TcpModbusSlaveNetwork(
        ModbusTcpOptions? options = null,
        ILoggerFactory? loggerFactory = null)
    {
        _options = options ?? new ModbusTcpOptions();
        _loggerFactory = loggerFactory;
        _logger = loggerFactory?.CreateLogger<TcpModbusSlaveNetwork>() ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<TcpModbusSlaveNetwork>.Instance;
    }

    #endregion

    #region Public API

    /// <summary>Registers a slave with the given unit ID and data store.</summary>
    /// <param name="unitId">Slave unit identifier (1–247).</param>
    /// <param name="dataStore">
    /// Optional data store. A default store is created automatically when <c>null</c>.
    /// </param>
    public void AddSlave(byte unitId, IModbusSlaveDataStore? dataStore = null)
    {
        _stores[unitId] = dataStore ?? new ModbusSlaveDataStore();
    }

    /// <summary>
    /// Starts listening for TCP connections and processes incoming Modbus requests
    /// until <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <param name="cancellationToken">Token to signal the network to stop.</param>
    public async Task ListenAsync(CancellationToken cancellationToken = default)
    {
        _listener = new TcpListener(IPAddress.Any, _options.Port);
        _listener.Start();

        TcpModbusSlaveNetworkLogging.LogListening(_logger, _options.Port);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                TcpModbusSlaveNetworkLogging.LogClientConnected(_logger, client.Client.RemoteEndPoint);
                _ = Task.Run(() => HandleClientAsync(client, cancellationToken), cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        finally
        {
            _listener.Stop();
        }
    }

    #endregion

    #region Dispose

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _listener?.Stop();
    }

    #endregion

    #region Private Helpers

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using var transport = new ModbusTcpTransport(client, _options);

        try
        {
            while (!cancellationToken.IsCancellationRequested && client.Connected)
            {
                var (unitId, requestPdu) = await transport
                    .ReceiveRequestAsync(cancellationToken)
                    .ConfigureAwait(false);

                if (!_stores.TryGetValue(unitId, out var store) && unitId != 0)
                {
                    TcpModbusSlaveNetworkLogging.LogUnknownUnit(_logger, unitId);
                    continue;
                }

                // Use a broadcast slave (if registered) or skip non-addressed requests.
                if (store is null && unitId == 0)
                {
                    continue;
                }

                store ??= new ModbusSlaveDataStore();
                var slave = new ModbusSlave(
                    unitId,
                    transport,
                    store,
                    _loggerFactory?.CreateLogger<ModbusSlave>());

                // Process this single request directly (we already have the PDU).
                _ = slave;
                var responsePdu = BuildResponse(unitId, requestPdu, store);
                await transport.SendResponseAsync(unitId, responsePdu.AsMemory(), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            TcpModbusSlaveNetworkLogging.LogClientError(_logger, ex);
        }
        finally
        {
            client.Dispose();
        }
    }

    // Inline PDU dispatcher (avoids instantiating a full ModbusSlave per request).
    private static byte[] BuildResponse(byte unitId, byte[] requestPdu, IModbusSlaveDataStore store)
    {
        if (requestPdu.Length < 1)
        {
            return [(byte)(0 | 0x80), (byte)ModbusExceptionCode.IllegalFunction];
        }

        var fc = (ModbusFunctionCode)requestPdu[0];

        try
        {
            return fc switch
            {
                ModbusFunctionCode.ReadHoldingRegisters => ReadRegisters(requestPdu, store.HoldingRegisters),
                ModbusFunctionCode.ReadInputRegisters => ReadRegisters(requestPdu, store.InputRegisters),
                ModbusFunctionCode.ReadCoils => ReadBits(requestPdu, store.Coils),
                ModbusFunctionCode.ReadDiscreteInputs => ReadBits(requestPdu, store.DiscreteInputs),
                ModbusFunctionCode.WriteSingleRegister => WriteSingleRegister(requestPdu, store),
                ModbusFunctionCode.WriteMultipleRegisters => WriteMultipleRegisters(requestPdu, store),
                ModbusFunctionCode.WriteSingleCoil => WriteSingleCoil(requestPdu, store),
                ModbusFunctionCode.WriteMultipleCoils => WriteMultipleCoils(requestPdu, store),
                _ => [(byte)(requestPdu[0] | 0x80), (byte)ModbusExceptionCode.IllegalFunction],
            };
        }
        catch
        {
            return [(byte)(requestPdu[0] | 0x80), (byte)ModbusExceptionCode.SlaveDeviceFailure];
        }
    }

    private static byte[] ReadRegisters(byte[] req, IModbusDataCollection<ushort> col)
    {
        var start = (ushort)((req[1] << 8) | req[2]);
        var count = (ushort)((req[3] << 8) | req[4]);
        var vals = col.GetValues(start, count);
        var bc = (byte)(count * 2);
        var r = new byte[2 + bc];
        r[0] = req[0]; r[1] = bc;
        for (var i = 0; i < count; i++) { r[2 + i * 2] = (byte)(vals[i] >> 8); r[3 + i * 2] = (byte)(vals[i] & 0xFF); }
        return r;
    }

    private static byte[] ReadBits(byte[] req, IModbusDataCollection<bool> col)
    {
        var start = (ushort)((req[1] << 8) | req[2]);
        var count = (ushort)((req[3] << 8) | req[4]);
        var vals = col.GetValues(start, count);
        var bc = (byte)((count + 7) / 8);
        var r = new byte[2 + bc];
        r[0] = req[0]; r[1] = bc;
        for (var i = 0; i < count; i++) { if (vals[i]) r[2 + i / 8] |= (byte)(1 << (i % 8)); }
        return r;
    }

    private static byte[] WriteSingleRegister(byte[] req, IModbusSlaveDataStore store)
    {
        var addr = (ushort)((req[1] << 8) | req[2]);
        store.HoldingRegisters[addr] = (ushort)((req[3] << 8) | req[4]);
        return req;
    }

    private static byte[] WriteMultipleRegisters(byte[] req, IModbusSlaveDataStore store)
    {
        var start = (ushort)((req[1] << 8) | req[2]);
        var count = (ushort)((req[3] << 8) | req[4]);
        for (var i = 0; i < count; i++) store.HoldingRegisters[(ushort)(start + i)] = (ushort)((req[6 + i * 2] << 8) | req[7 + i * 2]);
        return [req[0], req[1], req[2], req[3], req[4]];
    }

    private static byte[] WriteSingleCoil(byte[] req, IModbusSlaveDataStore store)
    {
        var addr = (ushort)((req[1] << 8) | req[2]);
        store.Coils[addr] = req[3] == 0xFF;
        return req;
    }

    private static byte[] WriteMultipleCoils(byte[] req, IModbusSlaveDataStore store)
    {
        var start = (ushort)((req[1] << 8) | req[2]);
        var count = (ushort)((req[3] << 8) | req[4]);
        for (var i = 0; i < count; i++) store.Coils[(ushort)(start + i)] = (req[6 + i / 8] & (1 << (i % 8))) != 0;
        return [req[0], req[1], req[2], req[3], req[4]];
    }

    #endregion
}
