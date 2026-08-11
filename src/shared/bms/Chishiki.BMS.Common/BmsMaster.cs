// -----------------------------------------------------------------------------
// File:        BmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base class for all BMS master implementations.
// Created:     2026-07-14
// Modified:    2026-08-10
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Common;

/// <summary>
/// Abstract BMS master base class. Manages the transport lifecycle, retry logic, and
/// structured logging. Subclasses implement the protocol-specific read/write operations
/// through the abstract template methods.
/// </summary>
public abstract class BmsMaster : Disposable, IBmsMaster
{
    #region Properties

    /// <summary>Gets the underlying byte-exchange transport.</summary>
    protected IBmsTransport Transport { get; }

    /// <summary>Gets the active options for this master.</summary>
    protected BmsOptions Options { get; }

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="BmsMaster"/>.</summary>
    /// <param name="transport">The protocol transport.</param>
    /// <param name="options">Optional polling options.</param>
    /// <param name="logger">Optional logger.</param>
    protected BmsMaster(
        IBmsTransport transport,
        BmsOptions? options = null,
        ILogger? logger = null)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(transport);
        Transport = transport;
        Options = options ?? new BmsOptions();
    }

    #endregion

    #region IBmsMaster — Connection

    /// <inheritdoc/>
    public BmsProtocol Protocol => Transport.Protocol;

    /// <inheritdoc/>
    public bool IsConnected => Transport.IsConnected;

    /// <inheritdoc/>
    public Task ConnectAsync(CancellationToken cancellationToken = default) =>
        Transport.ConnectAsync(cancellationToken);

    /// <inheritdoc/>
    public Task DisconnectAsync(CancellationToken cancellationToken = default) =>
        Transport.DisconnectAsync(cancellationToken);

    #endregion

    #region IBmsMaster — Data Reads (abstract template methods)

    /// <inheritdoc/>
    public abstract Task<BmsSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<IReadOnlyList<float>> ReadCellVoltagesAsync(CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<IReadOnlyList<float>> ReadTemperaturesAsync(CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<(BmsAlarmFlags Alarms, BmsProtectionFlags Protections)> ReadAlarmsAsync(CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default);

    #endregion

    #region Protected Helpers

    /// <summary>
    /// Sends a command with retry logic. On failure after all attempts, throws the last exception.
    /// </summary>
    protected async Task<byte[]> SendWithRetryAsync(byte[] command, CancellationToken cancellationToken)
    {
        Exception? last = null;

        for (var attempt = 0; attempt <= Options.Retries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return await Transport.ExchangeAsync(command, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (attempt < Options.Retries)
            {
                last = ex;
                await Task.Delay(Options.RetryDelay, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }

        throw last ?? new BmsException(Protocol, "BMS command failed after all retries.");
    }

    #endregion

    #region Dispose

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        Transport.Dispose();
    }

    #endregion
}
