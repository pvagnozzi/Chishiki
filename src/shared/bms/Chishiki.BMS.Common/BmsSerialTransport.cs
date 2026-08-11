// -----------------------------------------------------------------------------
// File:        BmsSerialTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: IBmsTransport backed by ISerialConnection — used by all protocol implementations.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.Serial.Abstractions;

namespace Chishiki.BMS.Common;

/// <summary>
/// <see cref="IBmsTransport"/> implementation backed by a <see cref="ISerialConnection"/>.
/// After sending a command frame, reads bytes until the inter-frame silence expires,
/// indicating a complete response.
/// </summary>
public sealed class BmsSerialTransport : IBmsTransport
{
    #region Fields

    private readonly ISerialConnection _serial;
    private readonly BmsOptions _options;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _disposed;

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="BmsSerialTransport"/>.</summary>
    /// <param name="protocol">The BMS protocol this transport encodes.</param>
    /// <param name="serial">An already-configured serial connection.</param>
    /// <param name="options">Transport timing options.</param>
    public BmsSerialTransport(BmsProtocol protocol, ISerialConnection serial, BmsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(serial);
        Protocol = protocol;
        _serial = serial;
        _options = options ?? new BmsOptions();
    }

    #endregion

    #region IBmsTransport

    /// <inheritdoc/>
    public BmsProtocol Protocol { get; }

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
    public async Task<byte[]> ExchangeAsync(byte[] command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _serial.DiscardInBuffer();
            await _serial.WriteAsync(command, 0, command.Length, cancellationToken).ConfigureAwait(false);
            return await ReadResponseAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    #endregion

    #region IDisposable

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lock.Dispose();
        _serial.Dispose();
    }

    #endregion

    #region Private Helpers

    private async Task<byte[]> ReadResponseAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.ResponseTimeout);

        var buffer = new byte[4096];
        var totalRead = 0;

        // Wait for the first byte.
        var single = new byte[1];
        var n = await _serial.ReadAsync(single, 0, 1, timeout.Token).ConfigureAwait(false);
        if (n == 0)
        {
            throw new BmsException(Protocol, "BMS response timed out (no data received).");
        }

        buffer[totalRead++] = single[0];

        // Read remaining bytes until inter-frame silence.
        while (totalRead < buffer.Length)
        {
            using var silenceCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            silenceCts.CancelAfter(_options.InterFrameDelay);

            try
            {
                n = await _serial
                    .ReadAsync(buffer, totalRead, buffer.Length - totalRead, silenceCts.Token)
                    .ConfigureAwait(false);

                if (n == 0) break;
                totalRead += n;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Inter-frame silence elapsed — response is complete.
                break;
            }
        }

        return buffer[..totalRead];
    }

    #endregion
}
