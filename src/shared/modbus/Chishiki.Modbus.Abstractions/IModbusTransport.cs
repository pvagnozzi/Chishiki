// -----------------------------------------------------------------------------
// File:        IModbusTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstraction for the physical/framing transport layer of a Modbus connection.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>
/// Represents the physical transport and framing layer of a Modbus connection.
/// Implementations handle RTU framing (CRC-16), TCP MBAP headers, or ASCII LRC.
/// </summary>
public interface IModbusTransport : IDisposable
{
    /// <summary>Gets the framing mode used by this transport.</summary>
    ModbusTransportMode Mode { get; }

    /// <summary>Gets a value indicating whether the transport is currently connected.</summary>
    bool IsConnected { get; }

    /// <summary>Asynchronously establishes the transport connection.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>Asynchronously closes the transport connection.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task DisconnectAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a Modbus PDU for the specified slave and returns the response PDU bytes.
    /// The transport is responsible for all framing (address, CRC, MBAP header).
    /// </summary>
    /// <param name="slaveAddress">Modbus slave unit identifier (1–247; 0 = broadcast).</param>
    /// <param name="pdu">The PDU to send (starts with function code byte).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The response PDU bytes (starts with function code byte, without framing).</returns>
    /// <exception cref="ModbusException">Thrown on CRC errors, MBAP faults, or slave exception responses.</exception>
    Task<byte[]> SendAsync(byte slaveAddress, ReadOnlyMemory<byte> pdu, CancellationToken cancellationToken = default);

    /// <summary>
    /// <b>(Slave use)</b> Waits for and returns the next incoming request frame.
    /// The transport strips all framing and delivers the raw PDU.
    /// Throws <see cref="NotSupportedException"/> when the transport does not support slave mode.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Tuple of (SlaveAddress, RequestPdu).</returns>
    Task<(byte SlaveAddress, byte[] RequestPdu)> ReceiveRequestAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// <b>(Slave use)</b> Sends a response PDU back to the master.
    /// Throws <see cref="NotSupportedException"/> when the transport does not support slave mode.
    /// </summary>
    /// <param name="slaveAddress">Unit identifier to include in the response frame.</param>
    /// <param name="responsePdu">Response PDU (starts with function code byte).</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task SendResponseAsync(byte slaveAddress, ReadOnlyMemory<byte> responsePdu, CancellationToken cancellationToken = default);
}
