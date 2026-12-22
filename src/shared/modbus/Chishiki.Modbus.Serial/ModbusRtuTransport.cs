// -----------------------------------------------------------------------------
// File:        ModbusRtuTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus RTU transport over ISerialConnection.
// Created:     2026-07-14
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Protocol;
using Chishiki.Serial.Abstractions;

namespace Chishiki.Modbus.Serial;

/// <summary>
/// Modbus RTU transport implemented over an <see cref="ISerialConnection"/>.
/// Handles CRC-16 framing, inter-frame delay detection, and broadcast suppression.
/// </summary>
public sealed class ModbusRtuTransport : Disposable, IModbusTransport
{
    #region Fields

    /// <summary>Stores serial for this type's operations.</summary>
    private readonly ISerialConnection _serial;
    /// <summary>Stores options for this type's operations.</summary>
    private readonly ModbusRtuOptions _options;
    /// <summary>Stores lock for this type's operations.</summary>
    private readonly SemaphoreSlim _lock = new(1, 1);

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="ModbusRtuTransport"/>.</summary>
    /// <param name="serial">An already-configured serial connection (may be open or closed).</param>
    /// <param name="options">RTU-specific transport options.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="serial"/> is <c>null</c>.</exception>
    public ModbusRtuTransport(ISerialConnection serial, ModbusRtuOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(serial);
        _serial = serial;
        _options = options ?? new ModbusRtuOptions();
    }

    #endregion

    #region IModbusTransport

    /// <inheritdoc/>
    public ModbusTransportMode Mode => ModbusTransportMode.Rtu;

    /// <inheritdoc/>
    public bool IsConnected => _serial.IsOpen;

    /// <inheritdoc/>
    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (!_serial.IsOpen)
        {
            await _serial.OpenAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        if (_serial.IsOpen)
        {
            await _serial.CloseAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public async Task<byte[]> SendAsync(
        byte slaveAddress,
        ReadOnlyMemory<byte> pdu,
        CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Build the RTU request frame.
            var frame = ModbusRtuFrame.Build(slaveAddress, pdu.Span);
            _serial.DiscardInBuffer();
            await _serial.WriteAsync(frame, 0, frame.Length, cancellationToken).ConfigureAwait(false);

            // Broadcast (address 0) — no response expected.
            if (slaveAddress == 0)
            {
                return [];
            }

            // Read the response frame.
            var responseFrame = await ReadFrameAsync(cancellationToken).ConfigureAwait(false);
            return ModbusRtuFrame.UnwrapResponse(responseFrame, slaveAddress);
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
        var frame = await ReadFrameAsync(cancellationToken).ConfigureAwait(false);

        if (!Crc16.IsValid(frame))
        {
            throw new ModbusException("RTU request CRC-16 validation failed.");
        }

        var slaveAddress = frame[0];
        var pdu = frame[1..^2].ToArray();
        return (slaveAddress, pdu);
    }

    /// <inheritdoc/>
    public async Task SendResponseAsync(
        byte slaveAddress,
        ReadOnlyMemory<byte> responsePdu,
        CancellationToken cancellationToken = default)
    {
        var frame = ModbusRtuFrame.Build(slaveAddress, responsePdu.Span);
        await _serial.WriteAsync(frame, 0, frame.Length, cancellationToken).ConfigureAwait(false);
    }

    #endregion

    #region IDisposable

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        _lock.Dispose();
        _serial.Dispose();
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Reads bytes from the serial port until the inter-frame silence delay elapses
    /// after the last byte, indicating the end of a Modbus RTU frame.
    /// </summary>
    private async Task<byte[]> ReadFrameAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.ResponseTimeout);

        var buffer = new byte[_options.MaxFrameSize];
        var bytesRead = 0;

        // Wait for the first byte of the response.
        var firstByte = new byte[1];
        var n = await _serial
            .ReadAsync(firstByte, 0, 1, timeout.Token)
            .ConfigureAwait(false);

        if (n == 0)
        {
            throw new ModbusException("RTU response timed out (no bytes received).");
        }

        buffer[bytesRead++] = firstByte[0];

        // Continue reading until inter-frame silence.
        while (bytesRead < buffer.Length)
        {
            // Allow up to one inter-frame delay to receive additional bytes.
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(_options.InterFrameDelay);

            try
            {
                n = await _serial
                    .ReadAsync(buffer, bytesRead, buffer.Length - bytesRead, cts.Token)
                    .ConfigureAwait(false);

                if (n == 0)
                {
                    break;
                }

                bytesRead += n;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Inter-frame silence elapsed — frame is complete.
                break;
            }
        }

        if (bytesRead < ModbusRtuFrame.MinFrameLength)
        {
            throw new ModbusException($"RTU frame too short ({bytesRead} bytes).");
        }

        return buffer[..bytesRead];
    }

    #endregion
}
