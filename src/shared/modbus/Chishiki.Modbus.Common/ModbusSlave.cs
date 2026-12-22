// -----------------------------------------------------------------------------
// File:        ModbusSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus slave that serves requests from a single transport channel.
// Created:     2026-07-14
// Modified:    2026-11-22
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

    /// <summary>The transport used to receive requests and send responses.</summary>
    private readonly IModbusTransport _transport;
    /// <summary>Indicates whether the slave is listening for requests.</summary>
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

    #region Request Processing

    /// <summary>Receives and processes one request addressed to this slave or broadcast.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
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

        var responsePdu = ProcessRequest(requestPdu, DataStore);

        // Do not respond to broadcast requests (address == 0).
        if (address != 0)
        {
            await _transport
                .SendResponseAsync(UnitId, responsePdu.AsMemory(), cancellationToken)
                .ConfigureAwait(false);
        }
    }

    /// <summary>Processes a request PDU against a slave data store.</summary>
    /// <param name="requestPdu">The request PDU beginning with the function code.</param>
    /// <param name="dataStore">The data store to read or update.</param>
    /// <returns>The response PDU, including any Modbus exception response.</returns>
    /// <exception cref="ArgumentNullException">The request or data store is null.</exception>
    public static byte[] ProcessRequest(byte[] requestPdu, IModbusSlaveDataStore dataStore)
    {
        ArgumentNullException.ThrowIfNull(requestPdu);
        ArgumentNullException.ThrowIfNull(dataStore);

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
                    HandleReadBits(requestPdu, dataStore.Coils),
                ModbusFunctionCode.ReadDiscreteInputs =>
                    HandleReadBits(requestPdu, dataStore.DiscreteInputs),
                ModbusFunctionCode.ReadHoldingRegisters =>
                    HandleReadRegisters(requestPdu, dataStore.HoldingRegisters),
                ModbusFunctionCode.ReadInputRegisters =>
                    HandleReadRegisters(requestPdu, dataStore.InputRegisters),
                ModbusFunctionCode.WriteSingleCoil =>
                    HandleWriteSingleCoil(requestPdu, dataStore),
                ModbusFunctionCode.WriteSingleRegister =>
                    HandleWriteSingleRegister(requestPdu, dataStore),
                ModbusFunctionCode.WriteMultipleCoils =>
                    HandleWriteMultipleCoils(requestPdu, dataStore),
                ModbusFunctionCode.WriteMultipleRegisters =>
                    HandleWriteMultipleRegisters(requestPdu, dataStore),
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

    /// <summary>Reads and packs coil or discrete-input values.</summary>
    /// <param name="request">The request PDU.</param>
    /// <param name="collection">The collection to read.</param>
    /// <returns>The response PDU.</returns>
    private static byte[] HandleReadBits(byte[] request, IModbusDataCollection<bool> collection)
    {
        if (request.Length != 5)
            throw new ArgumentException("Read request has invalid length.", nameof(request));

        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);
        if (count is 0 or > 2000)
            throw new ArgumentException("Read request has invalid quantity.", nameof(request));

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

    /// <summary>Reads registers and encodes them in network byte order.</summary>
    /// <param name="request">The request PDU.</param>
    /// <param name="collection">The collection to read.</param>
    /// <returns>The response PDU.</returns>
    private static byte[] HandleReadRegisters(byte[] request, IModbusDataCollection<ushort> collection)
    {
        if (request.Length != 5)
            throw new ArgumentException("Read request has invalid length.", nameof(request));

        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);
        if (count is 0 or > 125)
            throw new ArgumentException("Read request has invalid quantity.", nameof(request));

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

    /// <summary>Writes a single coil and returns the request as acknowledgement.</summary>
    /// <param name="request">The request PDU.</param>
    /// <param name="dataStore">The data store to update.</param>
    /// <returns>The response PDU.</returns>
    private static byte[] HandleWriteSingleCoil(byte[] request, IModbusSlaveDataStore dataStore)
    {
        if (request.Length != 5 || request[4] != 0 || request[3] is not (0 or 0xFF))
            throw new ArgumentException("Single-coil request has invalid value or length.", nameof(request));

        var address = (ushort)((request[1] << 8) | request[2]);
        var value = request[3] == 0xFF;
        dataStore.Coils[address] = value;
        // Echo back the request as response
        return request;
    }

    /// <summary>Writes a single register and returns the request as acknowledgement.</summary>
    /// <param name="request">The request PDU.</param>
    /// <param name="dataStore">The data store to update.</param>
    /// <returns>The response PDU.</returns>
    private static byte[] HandleWriteSingleRegister(byte[] request, IModbusSlaveDataStore dataStore)
    {
        if (request.Length != 5)
            throw new ArgumentException("Single-register request has invalid length.", nameof(request));

        var address = (ushort)((request[1] << 8) | request[2]);
        var value = (ushort)((request[3] << 8) | request[4]);
        dataStore.HoldingRegisters[address] = value;
        return request;
    }

    /// <summary>Validates and writes a contiguous range of coils.</summary>
    /// <param name="request">The request PDU.</param>
    /// <param name="dataStore">The data store to update.</param>
    /// <returns>The response PDU.</returns>
    private static byte[] HandleWriteMultipleCoils(byte[] request, IModbusSlaveDataStore dataStore)
    {
        if (request.Length < 6)
            throw new ArgumentException("Multiple-coil request is truncated.", nameof(request));

        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);
        var byteCount = (count + 7) / 8;
        if (count is 0 or > 1968 || request[5] != byteCount || request.Length != 6 + byteCount)
            throw new ArgumentException("Multiple-coil request has invalid quantity or length.", nameof(request));

        var values = new bool[count];
        for (var i = 0; i < count; i++)
        {
            var byteIndex = 6 + i / 8;
            var bitIndex = i % 8;
            values[i] = (request[byteIndex] & (1 << bitIndex)) != 0;
        }

        dataStore.Coils.SetValues(startAddress, values);
        return [request[0], request[1], request[2], request[3], request[4]];
    }

    /// <summary>Validates and writes a contiguous range of registers.</summary>
    /// <param name="request">The request PDU.</param>
    /// <param name="dataStore">The data store to update.</param>
    /// <returns>The response PDU.</returns>
    private static byte[] HandleWriteMultipleRegisters(byte[] request, IModbusSlaveDataStore dataStore)
    {
        if (request.Length < 6)
            throw new ArgumentException("Multiple-register request is truncated.", nameof(request));

        var startAddress = (ushort)((request[1] << 8) | request[2]);
        var count = (ushort)((request[3] << 8) | request[4]);
        var byteCount = count * 2;
        if (count is 0 or > 123 || request[5] != byteCount || request.Length != 6 + byteCount)
            throw new ArgumentException("Multiple-register request has invalid quantity or length.", nameof(request));

        var values = new ushort[count];
        for (var i = 0; i < count; i++)
        {
            values[i] = (ushort)((request[6 + i * 2] << 8) | request[7 + i * 2]);
        }

        dataStore.HoldingRegisters.SetValues(startAddress, values);
        return [request[0], request[1], request[2], request[3], request[4]];
    }

    /// <summary>Constructs an exception response for a function code.</summary>
    /// <param name="fc">The request function code.</param>
    /// <param name="code">The exception code.</param>
    /// <returns>The exception response PDU.</returns>
    private static byte[] BuildException(byte fc, ModbusExceptionCode code) =>
        [(byte)(fc | 0x80), (byte)code];

    #endregion
}
