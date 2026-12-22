// -----------------------------------------------------------------------------
// File:        BmsSerialTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: IBmsTransport backed by ISerialConnection — used by all protocol implementations.
// Created:     2026-07-14
// Modified:    2026-12-19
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
public sealed class BmsSerialTransport : Disposable, IBmsTransport, IBmsListenerTransport
{
    #region Fields

    /// <summary>Stores serial for this type's operations.</summary>
    private readonly ISerialConnection _serial;
    /// <summary>Stores options for this type's operations.</summary>
    private readonly BmsOptions _options;
    /// <summary>Stores lock for this type's operations.</summary>
    private readonly SemaphoreSlim _lock = new(1, 1);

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

    /// <inheritdoc/>
    public async Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadResponseAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc/>
    public async Task SendAsync(byte[] response, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _serial.WriteAsync(response, 0, response.Length, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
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

    /// <summary>Reads a response until the inter-frame silence or response deadline.</summary>
    private async Task<byte[]> ReadResponseAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.ResponseTimeout);

        var buffer = new byte[4096];
        var totalRead = 0;

        // Wait for the first byte.
        var single = new byte[1];
        int n;
        try
        {
            n = await _serial.ReadAsync(single, 0, 1, timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BmsException(Protocol, "BMS response timed out (no data received).", ex);
        }
        if (n == 0)
        {
            throw new BmsException(Protocol, "BMS response timed out (no data received).");
        }

        buffer[totalRead++] = single[0];

        // Read remaining bytes until inter-frame silence.
        while (totalRead < buffer.Length)
        {
            using var silenceCts = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
            silenceCts.CancelAfter(_options.InterFrameDelay);

            try
            {
                n = await _serial
                    .ReadAsync(buffer, totalRead, buffer.Length - totalRead, silenceCts.Token)
                    .ConfigureAwait(false);

                if (n == 0)
                    break;
                totalRead += n;
            }
            catch (OperationCanceledException ex) when (
                timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new BmsException(Protocol, "BMS response timed out before completion.", ex);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Inter-frame silence elapsed — response is complete.
                break;
            }
        }

        if (totalRead == buffer.Length)
        {
            throw new BmsException(Protocol, "BMS response exceeds the maximum supported size.");
        }

        return buffer[..totalRead];
    }

    #endregion
}
