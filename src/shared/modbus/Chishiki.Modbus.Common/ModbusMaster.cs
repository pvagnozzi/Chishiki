// -----------------------------------------------------------------------------
// File:        ModbusMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Transport-agnostic Modbus master implementing all standard function codes.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Protocol;
using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Common;

/// <summary>
/// Transport-agnostic Modbus master that delegates all framing to the
/// injected <see cref="IModbusTransport"/>. Implements retry logic and logging.
/// </summary>
public sealed class ModbusMaster : Disposable, IModbusMaster
{
    #region Fields

    /// <summary>Stores transport for this type's operations.</summary>
    private readonly IModbusTransport _transport;
    /// <summary>Stores options for this type's operations.</summary>
    private readonly ModbusOptions _options;

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="ModbusMaster"/>.</summary>
    /// <param name="transport">The framing transport (RTU or TCP).</param>
    /// <param name="options">Optional operation options; defaults are used when <c>null</c>.</param>
    /// <param name="logger">Logger for diagnostic output.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="transport"/> is <c>null</c>.</exception>
    public ModbusMaster(
        IModbusTransport transport,
        ModbusOptions? options = null,
        ILogger<ModbusMaster>? logger = null)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(transport);
        _transport = transport;
        _options = options ?? new ModbusOptions();
    }

    #endregion

    #region IModbusMaster — Connection

    /// <inheritdoc/>
    public bool IsConnected => _transport.IsConnected;

    /// <inheritdoc/>
    public ModbusTransportMode TransportMode => _transport.Mode;

    /// <inheritdoc/>
    public Task ConnectAsync(CancellationToken cancellationToken = default) =>
        _transport.ConnectAsync(cancellationToken);

    /// <inheritdoc/>
    public Task DisconnectAsync(CancellationToken cancellationToken = default) =>
        _transport.DisconnectAsync(cancellationToken);

    #endregion

    #region IModbusMaster — Read Coils / Discrete Inputs

    /// <inheritdoc/>
    public async Task<bool[]> ReadCoilsAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default)
    {
        var pdu = ModbusPduEncoder.ReadCoils(startAddress, count);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        return ModbusPduDecoder.ParseReadCoilsOrInputs(response, slaveAddress, count);
    }

    /// <inheritdoc/>
    public async Task<bool[]> ReadDiscreteInputsAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default)
    {
        var pdu = ModbusPduEncoder.ReadDiscreteInputs(startAddress, count);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        return ModbusPduDecoder.ParseReadCoilsOrInputs(response, slaveAddress, count);
    }

    #endregion

    #region IModbusMaster — Read Registers

    /// <inheritdoc/>
    public async Task<ushort[]> ReadHoldingRegistersAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default)
    {
        var pdu = ModbusPduEncoder.ReadHoldingRegisters(startAddress, count);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        return ModbusPduDecoder.ParseReadRegisters(response, slaveAddress, count);
    }

    /// <inheritdoc/>
    public async Task<ushort[]> ReadInputRegistersAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default)
    {
        var pdu = ModbusPduEncoder.ReadInputRegisters(startAddress, count);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        return ModbusPduDecoder.ParseReadRegisters(response, slaveAddress, count);
    }

    #endregion

    #region IModbusMaster — Write Operations

    /// <inheritdoc/>
    public async Task WriteSingleCoilAsync(
        byte slaveAddress,
        ushort coilAddress,
        bool value,
        CancellationToken cancellationToken = default)
    {
        var pdu = ModbusPduEncoder.WriteSingleCoil(coilAddress, value);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        ModbusPduDecoder.ValidateWriteSingleCoilResponse(response, slaveAddress, coilAddress, value);
    }

    /// <inheritdoc/>
    public async Task WriteSingleRegisterAsync(
        byte slaveAddress,
        ushort registerAddress,
        ushort value,
        CancellationToken cancellationToken = default)
    {
        var pdu = ModbusPduEncoder.WriteSingleRegister(registerAddress, value);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        ModbusPduDecoder.ValidateWriteSingleRegisterResponse(response, slaveAddress, registerAddress, value);
    }

    /// <inheritdoc/>
    public async Task WriteMultipleCoilsAsync(
        byte slaveAddress,
        ushort startAddress,
        bool[] values,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        var pdu = ModbusPduEncoder.WriteMultipleCoils(startAddress, values);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        ModbusPduDecoder.ValidateWriteMultipleResponse(response, slaveAddress, startAddress, (ushort)values.Length);
    }

    /// <inheritdoc/>
    public async Task WriteMultipleRegistersAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort[] values,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        var pdu = ModbusPduEncoder.WriteMultipleRegisters(startAddress, values);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        ModbusPduDecoder.ValidateWriteMultipleResponse(response, slaveAddress, startAddress, (ushort)values.Length);
    }

    #endregion

    #region IModbusMaster — Advanced

    /// <inheritdoc/>
    public async Task MaskWriteRegisterAsync(
        byte slaveAddress,
        ushort registerAddress,
        ushort andMask,
        ushort orMask,
        CancellationToken cancellationToken = default)
    {
        var pdu = ModbusPduEncoder.MaskWriteRegister(registerAddress, andMask, orMask);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        ModbusPduDecoder.ValidateMaskWriteResponse(response, slaveAddress, registerAddress, andMask, orMask);
    }

    /// <inheritdoc/>
    public async Task<ushort[]> ReadWriteMultipleRegistersAsync(
        byte slaveAddress,
        ushort readStartAddress,
        ushort readCount,
        ushort writeStartAddress,
        ushort[] writeValues,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(writeValues);
        var pdu = ModbusPduEncoder.ReadWriteMultipleRegisters(
            readStartAddress, readCount, writeStartAddress, writeValues);
        var response = await ExecuteAsync(slaveAddress, pdu, cancellationToken).ConfigureAwait(false);
        return ModbusPduDecoder.ParseReadRegisters(response, slaveAddress, readCount);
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

    /// <summary>Sends <paramref name="pdu"/> with retry logic and structured logging.</summary>
    private async Task<byte[]> ExecuteAsync(
        byte slaveAddress,
        byte[] pdu,
        CancellationToken cancellationToken)
    {
        var attempts = _options.Retries + 1;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                ModbusMasterLogging.LogSendingRequest(Logger, slaveAddress, pdu[0], pdu.Length);
                var response = await _transport
                    .SendAsync(slaveAddress, pdu.AsMemory(), cancellationToken)
                    .ConfigureAwait(false);
                ModbusMasterLogging.LogReceivedResponse(Logger, slaveAddress, response.Length);
                return response;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (attempt < attempts)
            {
                ModbusMasterLogging.LogRetrying(Logger, slaveAddress, attempt, _options.Retries, ex);
                await Task.Delay(_options.RetryDelay, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                ModbusMasterLogging.LogTransactionFailed(Logger, slaveAddress, ex);
                throw;
            }
        }

        // Unreachable — satisfies compiler.
        throw new ModbusException("Unexpected retry loop exit.");
    }

    #endregion
}
