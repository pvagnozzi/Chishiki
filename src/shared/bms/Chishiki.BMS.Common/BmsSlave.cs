// -----------------------------------------------------------------------------
// File:        BmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base class for BMS slave implementations.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Common;

/// <summary>
/// Abstract BMS slave base class. Listens on a transport for requests from an inverter
/// or energy-management system and responds using the subclass-specific protocol.
/// </summary>
public abstract class BmsSlave : Disposable, IBmsSlave
{
    #region Fields

    /// <summary>Gets the underlying byte-exchange transport.</summary>
    protected IBmsTransport Transport { get; }

    /// <summary>Stores data for this type's operations.</summary>
    private BmsSnapshot _data = new();
    /// <summary>Stores is listening for this type's operations.</summary>
    private bool _isListening;

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="BmsSlave"/>.</summary>
    /// <param name="transport">Transport to listen on.</param>
    /// <param name="initialData">Initial BMS data to expose to requestors.</param>
    /// <param name="logger">Optional logger.</param>
    protected BmsSlave(
        IBmsTransport transport,
        BmsSnapshot? initialData = null,
        ILogger? logger = null)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(transport);
        Transport = transport;
        _data = initialData ?? new BmsSnapshot();
    }

    #endregion

    #region IBmsSlave

    /// <inheritdoc/>
    public BmsProtocol Protocol => Transport.Protocol;

    /// <inheritdoc/>
    public bool IsListening => _isListening;

    /// <inheritdoc/>
    public BmsSnapshot Data
    {
        get => _data;
        set => Interlocked.Exchange(ref _data, value ?? new BmsSnapshot());
    }

    /// <inheritdoc/>
    public async Task ListenAsync(CancellationToken cancellationToken = default)
    {
        if (Transport is not IBmsListenerTransport)
        {
            throw new NotSupportedException("The transport does not support BMS slave operations.");
        }

        _isListening = true;
        try
        {
            if (!Transport.IsConnected)
            {
                await Transport.ConnectAsync(cancellationToken).ConfigureAwait(false);
            }

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessOneRequestAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    BmsSlaveLogging.LogRequestError(Logger, ex);
                }
            }
        }
        finally
        {
            _isListening = false;
        }
    }

    #endregion

    #region Abstract Template Method

    /// <summary>
    /// Receives one request from the transport, builds the appropriate response from
    /// the current <see cref="Data"/> snapshot, and sends the response.
    /// </summary>
    protected abstract Task ProcessOneRequestAsync(CancellationToken cancellationToken);

    /// <summary>Receives a request from the listener transport.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The received request bytes.</returns>
    protected Task<byte[]> ReceiveRequestAsync(CancellationToken cancellationToken) =>
        ((IBmsListenerTransport)Transport).ReceiveAsync(cancellationToken);

    /// <summary>Sends a response through the listener transport.</summary>
    /// <param name="response">The response bytes.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    protected Task SendResponseAsync(byte[] response, CancellationToken cancellationToken) =>
        ((IBmsListenerTransport)Transport).SendAsync(response, cancellationToken);

    #endregion

    #region Dispose

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        Transport.Dispose();
    }

    #endregion
}
