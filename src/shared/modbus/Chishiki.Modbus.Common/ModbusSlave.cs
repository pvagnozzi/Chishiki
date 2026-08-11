// -----------------------------------------------------------------------------
// File:        ModbusSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus slave that serves requests from a single transport channel.
// Created:     2026-07-14
// Modified:    2026-08-10
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Protocol;
using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Common;

/// <summary>
/// Modbus slave implementation that processes requests received via an <see cref="IModbusTransport"/>
/// and responds using a local <see cref="IModbusSlaveDataStore"/>.
/// </summary>
public sealed class ModbusSlave : Disposable, IModbusSlave
{
    #region Fields

    private readonly IModbusTransport _transport;
    private bool _isListening;

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="ModbusSlave"/>.</summary>
    /// <param name="unitId">Slave unit identifier (1–247).</param>
    /// <param name="transport">Transport to listen on.</param>
    /// <param name="dataStore">Data store; a default store is created when <c>null</c>.</param>
    /// <param name="logger">Logger for diagnostic output.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="transport"/> is <c>null</c>.</exception>
    public ModbusSlave(
        byte unitId,
        IModbusTransport transport,
        IModbusSlaveDataStore? dataStore = null,
        ILogger<ModbusSlave>? logger = null)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(transport);
        UnitId = unitId;
        _transport = transport;
        DataStore = dataStore ?? new ModbusSlaveDataStore();
    }

    #endregion

    #region IModbusSlave

    /// <inheritdoc/>
    public byte UnitId { get; }

    /// <inheritdoc/>
    public IModbusSlaveDataStore DataStore { get; }

    /// <inheritdoc/>
    public bool IsListening => _isListening;

    /// <inheritdoc/>
    public async Task ListenAsync(CancellationToken cancellationToken = default)
    {
        _isListening = true;

        try
        {
            if (!_transport.IsConnected)
            {
                await _transport.ConnectAsync(cancellationToken).ConfigureAwait(false);
            }

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // The transport sends us the request PDU and expects us to send the response PDU back.
                    // For slave operation, we intercept at the frame level via the transport's listen path.
                    // This basic implementation processes one request at a time.
                    await ProcessOneRequestAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    ModbusSlaveLogging.LogRequestError(Logger, UnitId, ex);
                }
            }
        }
        finally
        {
            _isListening = false;
        }
    }

    #endregion

    #region Dispose

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        _transport.Dispose();
    }

    #endregion

    #region Private Helpers

    private async Task ProcessOneRequestAsync(CancellationToken cancellationToken)
    {
        var (address, requestPdu) = await _transport
            .ReceiveRequestAsync(cancellationToken)
            .ConfigureAwait(false);

        // Only process requests addressed to this unit or broadcasts (address == 0).
        if (address != UnitId && address != 0)
        {
            return;
        }

        if (requestPdu.Length == 0)
        {
            return;
        }

        ModbusSlaveLogging.LogRequestProcessed(Logger, UnitId, requestPdu[0]);

        var responsePdu = BuildResponse(requestPdu);

        // Do not respond to broadcast requests (address == 0).
        if (address != 0)
        {
            await _transport
                .SendResponseAsync(UnitId, responsePdu.AsMemory(), cancellationToken)
                .ConfigureAwait(false);
        }
    }

    // Kept for backward-compat — no longer used directly.
    private static Task<byte[]> ReceiveRequestAsync(CancellationToken cancellationToken)
        => throw new NotSupportedException("Use ProcessOneRequestAsync instead.");

    private static Task SendResponseAsync(byte[] responsePdu, CancellationToken cancellationToken)
        => throw new NotSupportedException("Use ProcessOneRequestAsync instead.");

    private byte[] BuildResponse(byte[] requestPdu)
    {
        if (requestPdu.Length < 1)
        {
            return BuildException(0, ModbusExceptionCode.IllegalFunction);
        }

        var fc = (ModbusFunctionCode)requestPdu[0];

        try
        {
            return fc switch
            {
                ModbusFunctionCode.ReadCoils =>
                    HandleReadBits(requestPdu, DataStore.Coils),
                ModbusFunctionCode.ReadDiscreteInputs =>
                    HandleReadBits(requestPdu, DataStore.DiscreteInputs),
                ModbusFunctionCode.ReadHoldingRegisters =>
                    HandleReadRegisters(requestPdu, DataStore.HoldingRegisters),
                ModbusFunctionCode.ReadInputRegisters =>
                    HandleReadRegisters(requestPdu, DataStore.InputRegisters),
                ModbusFunctionCode.WriteSingleCoil =>
                    HandleWriteSingleCoil(requestPdu),
                ModbusFunctionCode.WriteSingleRegister =>
                    HandleWriteSingleRegister(requestPdu),
                ModbusFunctionCode.WriteMultipleCoils =>
                    HandleWriteMultipleCoils(requestPdu),
                ModbusFunctionCode.WriteMultipleRegisters =>
                    HandleWriteMultipleRegisters(requestPdu),
                _ => BuildException(requestPdu[0], ModbusExceptionCode.IllegalFunction),
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            return BuildException(requestPdu[0], ModbusExceptionCode.IllegalDataAddress);
        }
        catch (ArgumentException)
        {
            return BuildException(requestPdu[0], ModbusExceptionCode.IllegalDataValue);
        }
        catch
        {
            return BuildException(requestPdu[0], ModbusExceptionCode.SlaveDeviceFailure);
        }
    }

    private byte[] HandleReadBits(byte[] request, IModbusDataCollection<bool> collection)
    {
        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);
        var values = collection.GetValues(startAddress, count);

        var byteCount = (byte)((count + 7) / 8);
        var response = new byte[2 + byteCount];
        response[0] = request[0];
        response[1] = byteCount;

        for (var i = 0; i < count; i++)
        {
            if (values[i])
            {
                response[2 + i / 8] |= (byte)(1 << (i % 8));
            }
        }

        return response;
    }

    private byte[] HandleReadRegisters(byte[] request, IModbusDataCollection<ushort> collection)
    {
        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);
        var values = collection.GetValues(startAddress, count);

        var byteCount = (byte)(count * 2);
        var response = new byte[2 + byteCount];
        response[0] = request[0];
        response[1] = byteCount;

        for (var i = 0; i < count; i++)
        {
            response[2 + i * 2] = (byte)(values[i] >> 8);
            response[3 + i * 2] = (byte)(values[i] & 0xFF);
        }

        return response;
    }

    private byte[] HandleWriteSingleCoil(byte[] request)
    {
        var address = (ushort)((request[1] << 8) | request[2]);
        var value = request[3] == 0xFF;
        DataStore.Coils[address] = value;
        // Echo back the request as response
        return request;
    }

    private byte[] HandleWriteSingleRegister(byte[] request)
    {
        var address = (ushort)((request[1] << 8) | request[2]);
        var value = (ushort)((request[3] << 8) | request[4]);
        DataStore.HoldingRegisters[address] = value;
        return request;
    }

    private byte[] HandleWriteMultipleCoils(byte[] request)
    {
        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);

        for (var i = 0; i < count; i++)
        {
            var byteIndex = 6 + i / 8;
            var bitIndex = i % 8;
            DataStore.Coils[(ushort)(startAddress + i)] = (request[byteIndex] & (1 << bitIndex)) != 0;
        }

        return [request[0], request[1], request[2], request[3], request[4]];
    }

    private byte[] HandleWriteMultipleRegisters(byte[] request)
    {
        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);

        for (var i = 0; i < count; i++)
        {
            var value = (ushort)((request[6 + i * 2] << 8) | request[7 + i * 2]);
            DataStore.HoldingRegisters[(ushort)(startAddress + i)] = value;
        }

        return [request[0], request[1], request[2], request[3], request[4]];
    }

    private static byte[] BuildException(byte fc, ModbusExceptionCode code) =>
        [(byte)(fc | 0x80), (byte)code];

    #endregion
}
