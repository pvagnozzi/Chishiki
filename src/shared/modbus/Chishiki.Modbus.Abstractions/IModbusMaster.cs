// -----------------------------------------------------------------------------
// File:        IModbusMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus master (client) interface for all standard function codes.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>
/// Modbus master (client) that can send requests to one or more slaves.
/// Supports both serial (RTU/ASCII) and TCP transports through the
/// underlying <see cref="IModbusTransport"/>.
/// </summary>
public interface IModbusMaster : IDisposable
{
    #region Connection

    /// <summary>Gets a value indicating whether the transport is connected.</summary>
    bool IsConnected { get; }

    /// <summary>Gets the framing mode used by the underlying transport.</summary>
    ModbusTransportMode TransportMode { get; }

    /// <summary>Asynchronously connects to the Modbus network.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>Asynchronously disconnects from the Modbus network.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task DisconnectAsync(CancellationToken cancellationToken = default);

    #endregion

    #region Read Coils / Discrete Inputs

    /// <summary>FC01 — Reads <paramref name="count"/> coil output states (max 2000 per request).</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247).</param>
    /// <param name="startAddress">Zero-based address of the first coil.</param>
    /// <param name="count">Number of coils to read (1–2000).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Array of <paramref name="count"/> coil states.</returns>
    Task<bool[]> ReadCoilsAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default);

    /// <summary>FC02 — Reads <paramref name="count"/> discrete input states (max 2000 per request).</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247).</param>
    /// <param name="startAddress">Zero-based address of the first discrete input.</param>
    /// <param name="count">Number of discrete inputs to read (1–2000).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Array of <paramref name="count"/> discrete input states.</returns>
    Task<bool[]> ReadDiscreteInputsAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default);

    #endregion

    #region Read Registers

    /// <summary>FC03 — Reads <paramref name="count"/> holding register values (max 125 per request).</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247).</param>
    /// <param name="startAddress">Zero-based address of the first register.</param>
    /// <param name="count">Number of registers to read (1–125).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Array of <paramref name="count"/> 16-bit register values.</returns>
    Task<ushort[]> ReadHoldingRegistersAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default);

    /// <summary>FC04 — Reads <paramref name="count"/> input register values (max 125 per request).</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247).</param>
    /// <param name="startAddress">Zero-based address of the first input register.</param>
    /// <param name="count">Number of input registers to read (1–125).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Array of <paramref name="count"/> 16-bit input register values.</returns>
    Task<ushort[]> ReadInputRegistersAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken = default);

    #endregion

    #region Write Operations

    /// <summary>FC05 — Writes a single coil output (ON = <c>true</c>, OFF = <c>false</c>).</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247; 0 = broadcast).</param>
    /// <param name="coilAddress">Zero-based coil address.</param>
    /// <param name="value"><c>true</c> to set the coil ON; <c>false</c> for OFF.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task WriteSingleCoilAsync(
        byte slaveAddress,
        ushort coilAddress,
        bool value,
        CancellationToken cancellationToken = default);

    /// <summary>FC06 — Writes a single 16-bit holding register.</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247; 0 = broadcast).</param>
    /// <param name="registerAddress">Zero-based register address.</param>
    /// <param name="value">16-bit value to write.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task WriteSingleRegisterAsync(
        byte slaveAddress,
        ushort registerAddress,
        ushort value,
        CancellationToken cancellationToken = default);

    /// <summary>FC15 — Writes 1–1968 coil outputs starting at <paramref name="startAddress"/>.</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247; 0 = broadcast).</param>
    /// <param name="startAddress">Zero-based address of the first coil.</param>
    /// <param name="values">Coil values to write.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task WriteMultipleCoilsAsync(
        byte slaveAddress,
        ushort startAddress,
        bool[] values,
        CancellationToken cancellationToken = default);

    /// <summary>FC16 — Writes 1–123 holding registers starting at <paramref name="startAddress"/>.</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247; 0 = broadcast).</param>
    /// <param name="startAddress">Zero-based address of the first register.</param>
    /// <param name="values">Register values to write.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task WriteMultipleRegistersAsync(
        byte slaveAddress,
        ushort startAddress,
        ushort[] values,
        CancellationToken cancellationToken = default);

    #endregion

    #region Advanced Operations

    /// <summary>FC22 — Applies AND/OR masks to a single holding register.</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247).</param>
    /// <param name="registerAddress">Zero-based register address.</param>
    /// <param name="andMask">AND mask applied before the OR mask.</param>
    /// <param name="orMask">OR mask applied after the AND mask.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task MaskWriteRegisterAsync(
        byte slaveAddress,
        ushort registerAddress,
        ushort andMask,
        ushort orMask,
        CancellationToken cancellationToken = default);

    /// <summary>FC23 — Reads and writes holding registers in a single transaction.</summary>
    /// <param name="slaveAddress">Slave unit identifier (1–247).</param>
    /// <param name="readStartAddress">Zero-based read starting address.</param>
    /// <param name="readCount">Number of registers to read (1–125).</param>
    /// <param name="writeStartAddress">Zero-based write starting address.</param>
    /// <param name="writeValues">Register values to write (1–121).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Array of <paramref name="readCount"/> register values read before the write.</returns>
    Task<ushort[]> ReadWriteMultipleRegistersAsync(
        byte slaveAddress,
        ushort readStartAddress,
        ushort readCount,
        ushort writeStartAddress,
        ushort[] writeValues,
        CancellationToken cancellationToken = default);

    #endregion
}
