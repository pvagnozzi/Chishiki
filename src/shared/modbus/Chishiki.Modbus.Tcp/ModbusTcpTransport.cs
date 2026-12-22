// -----------------------------------------------------------------------------
// File:        ModbusTcpTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus TCP transport using System.Net.Sockets.TcpClient.
// Created:     2026-07-14
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Protocol;

namespace Chishiki.Modbus.Tcp;

/// <summary>
/// Modbus TCP transport that wraps a <see cref="TcpClient"/>.
/// Builds and parses MBAP headers, manages the transaction ID counter, and
/// provides both master-side (<see cref="SendAsync"/>) and slave-side
/// (<see cref="ReceiveRequestAsync"/>, <see cref="SendResponseAsync"/>) operations.
/// </summary>
public sealed class ModbusTcpTransport : Disposable, IModbusTransport
{
    #region Fields

    /// <summary>The active TCP client, if connected.</summary>
    private TcpClient? _client;
    /// <summary>The active network stream, if connected.</summary>
    private NetworkStream? _stream;
    /// <summary>The TCP connection options.</summary>
    private readonly ModbusTcpOptions _options;
    /// <summary>Serializes master-side request and response exchanges.</summary>
    private readonly SemaphoreSlim _lock = new(1, 1);
    /// <summary>The current master transaction identifier or most recently received slave identifier.</summary>
    private ushort _transactionId;

    #endregion

    #region Constructors

    /// <summary>
    /// Initialises a transport that will connect to <see cref="ModbusTcpOptions.Host"/>
    /// on first use (or when <see cref="ConnectAsync"/> is called explicitly).
    /// </summary>
    /// <param name="options">TCP connection options.</param>
    public ModbusTcpTransport(ModbusTcpOptions? options = null)
    {
        _options = options ?? new ModbusTcpOptions();
    }

    /// <summary>
    /// Initialises a transport from an already-connected <see cref="TcpClient"/>.
    /// </summary>
    /// <param name="client">An already-connected TCP client.</param>
    /// <param name="options">TCP options (Host/Port not used when client is pre-connected).</param>
    public ModbusTcpTransport(TcpClient client, ModbusTcpOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
        _stream = client.GetStream();
        _options = options ?? new ModbusTcpOptions();
    }

    #endregion

    #region IModbusTransport

    /// <inheritdoc/>
    public ModbusTransportMode Mode => ModbusTransportMode.Tcp;

    /// <inheritdoc/>
    public bool IsConnected => _client?.Connected == true;

    /// <inheritdoc/>
    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (IsConnected)
        {
            return;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_options.ConnectTimeout);

        _client = new TcpClient();
        await _client.ConnectAsync(_options.Host, _options.Port, cts.Token).ConfigureAwait(false);
        _stream = _client.GetStream();
    }

    /// <inheritdoc/>
    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        _stream?.Dispose();
        _client?.Dispose();
        _stream = null;
        _client = null;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task<byte[]> SendAsync(
        byte slaveAddress,
        ReadOnlyMemory<byte> pdu,
        CancellationToken cancellationToken = default)
    {
        if (!IsConnected)
        {
            await ConnectAsync(cancellationToken).ConfigureAwait(false);
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var txId = ++_transactionId;
            var adu = ModbusTcpFrame.Build(txId, slaveAddress, pdu.Span);

            var stream = _stream ?? throw new ModbusException("TCP stream is not available.");
            await stream.WriteAsync(adu.AsMemory(), cancellationToken).ConfigureAwait(false);

            // Broadcast — no response.
            if (slaveAddress == 0)
            {
                return [];
            }

            return await ReadResponseAsync(stream, txId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<(byte SlaveAddress, byte[] RequestPdu)> ReceiveRequestAsync(
        CancellationToken cancellationToken = default)
    {
        var stream = _stream ?? throw new ModbusException("TCP stream is not available.");

        // Read the 7-byte MBAP header.
        var header = new byte[ModbusTcpFrame.HeaderSize];
        await ReadExactAsync(stream, header, cancellationToken).ConfigureAwait(false);
        var (transactionId, unitId, pduLength) = ModbusTcpFrame.ParseHeader(header, 0);
        _transactionId = transactionId;

        // Read the PDU.
        var pdu = new byte[pduLength];
        await ReadExactAsync(stream, pdu, cancellationToken).ConfigureAwait(false);

        return (unitId, pdu);
    }

    /// <inheritdoc/>
    public async Task SendResponseAsync(
        byte slaveAddress,
        ReadOnlyMemory<byte> responsePdu,
        CancellationToken cancellationToken = default)
    {
        var stream = _stream ?? throw new ModbusException("TCP stream is not available.");

        // Reuse the last transaction ID for the response.
        var adu = ModbusTcpFrame.Build(_transactionId, slaveAddress, responsePdu.Span);
        await stream.WriteAsync(adu.AsMemory(), cancellationToken).ConfigureAwait(false);
    }

    #endregion

    #region IDisposable

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        _lock.Dispose();
        _stream?.Dispose();
        _client?.Dispose();
    }

    #endregion

    #region Private Helpers

    /// <summary>Reads a framed response and verifies its transaction identifier.</summary>
    /// <param name="stream">The network stream to read.</param>
    /// <param name="expectedTxId">The expected transaction identifier.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The response PDU.</returns>
    private async Task<byte[]> ReadResponseAsync(
        NetworkStream stream,
        ushort expectedTxId,
        CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_options.ReceiveTimeout);

        // Read MBAP header.
        var header = new byte[ModbusTcpFrame.HeaderSize];
        await ReadExactAsync(stream, header, cts.Token).ConfigureAwait(false);
        var (_, _, pduLength) = ModbusTcpFrame.ParseHeader(header, expectedTxId);

        // Read PDU.
        var pdu = new byte[pduLength];
        await ReadExactAsync(stream, pdu, cts.Token).ConfigureAwait(false);

        return pdu;
    }

    /// <summary>Reads exactly the requested number of bytes from a stream.</summary>
    /// <param name="stream">The stream to read.</param>
    /// <param name="buffer">The buffer to fill.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    private static async Task ReadExactAsync(
        Stream stream,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var n = await stream
                .ReadAsync(buffer.AsMemory(offset, buffer.Length - offset), cancellationToken)
                .ConfigureAwait(false);

            if (n == 0)
            {
                throw new ModbusException("TCP connection closed unexpectedly by the remote host.");
            }

            offset += n;
        }
    }

    #endregion
}
