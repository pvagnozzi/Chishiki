// -----------------------------------------------------------------------------
// File:        UnixSerialPortConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Adds Unix modem-signal polling to a serial port connection.
// Created:     2026-07-15
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Common;

/// <summary>
/// Intermediate abstract class for Unix platforms (Linux, macOS) that extends
/// <see cref="SerialPortConnection"/> with a background signal-polling loop.
/// </summary>
/// <remarks>
/// <para>
/// On non-Windows platforms <see cref="System.IO.Ports.SerialPort"/> does not raise
/// the <c>PinChanged</c> or <c>ErrorReceived</c> events (a known .NET runtime limitation).
/// This class compensates by running a lightweight background task that polls the
/// CTS, DSR, and CD modem-status lines and raises <see cref="SerialConnection.SignalChanged"/>
/// whenever any of them change state.
/// </para>
/// <para>
/// Hardware error events (framing error, overrun, parity) are unavailable via
/// <see cref="System.IO.Ports.SerialPort"/> on Unix and are not emitted by this class.
/// </para>
/// </remarks>
/// <remarks>Initialises a new instance of <see cref="UnixSerialPortConnection"/>.</remarks>
/// <param name="portName">The Unix device path (e.g. "/dev/ttyUSB0").</param>
/// <param name="options">Options used to configure the serial connection.</param>
/// <param name="logger">Logger instance for diagnostic output.</param>
public abstract class UnixSerialPortConnection(
    string portName,
    SerialConnectionOptions options,
    ILogger<SerialConnection> logger) : SerialPortConnection(portName, options, logger)
{
    #region Constants

    /// <summary>Interval between modem-signal polls in milliseconds.</summary>
    private const int SignalPollIntervalMs = 100;

    #endregion

    #region Fields

    /// <summary>Stores poll cts for this type's operations.</summary>
    private CancellationTokenSource? _pollCts;
    /// <summary>Stores poll task for this type's operations.</summary>
    private Task? _pollTask;

    #endregion

    #region Core Overrides

    /// <inheritdoc/>
    protected override void OpenCore()
    {
        base.OpenCore();
        StartSignalPolling();
    }

    /// <inheritdoc/>
    protected override async Task OpenCoreAsync(CancellationToken cancellationToken)
    {
        await base.OpenCoreAsync(cancellationToken).ConfigureAwait(false);
        StartSignalPolling();
    }

    /// <inheritdoc/>
    protected override void CloseCore()
    {
        StopSignalPolling();
        base.CloseCore();
    }

    /// <inheritdoc/>
    protected override async Task CloseCoreAsync(CancellationToken cancellationToken)
    {
        StopSignalPolling();
        await base.CloseCoreAsync(cancellationToken).ConfigureAwait(false);
    }

    #endregion

    #region Dispose

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        StopSignalPolling();
        base.DisposeManaged();
    }

    #endregion

    #region Signal Polling

    /// <summary>Performs the start signal polling operation using the supplied arguments.</summary>
    private void StartSignalPolling()
    {
        _pollCts = new CancellationTokenSource();
        _pollTask = Task.Run(() => PollSignalsAsync(_pollCts.Token), _pollCts.Token);
    }

    /// <summary>Performs the stop signal polling operation using the supplied arguments.</summary>
    private void StopSignalPolling()
    {
        _pollCts?.Cancel();
        _pollCts?.Dispose();
        _pollCts = null;
        _pollTask?.Wait();
        _pollTask = null;
    }

    /// <summary>Performs the poll signals async operation using the supplied arguments.</summary>
    /// <param name="cancellationToken">Token observed to cancel the operation.</param>
    /// <returns>The operation result as Task.</returns>
    private async Task PollSignalsAsync(CancellationToken cancellationToken)
    {
        bool? prevCts = null;
        bool? prevDsr = null;
        bool? prevCd = null;

        // PeriodicTimer avoids allocating a new Task on every iteration and handles
        // cancellation by returning false rather than throwing OperationCanceledException.
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(SignalPollIntervalMs));

        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
        {
            try
            {
                if (!Port.IsOpen)
                {
                    continue;
                }

                var cts = Port.CtsHolding;
                var dsr = Port.DsrHolding;
                var cd = Port.CDHolding;

                if (cts != prevCts || dsr != prevDsr || cd != prevCd)
                {
                    prevCts = cts;
                    prevDsr = dsr;
                    prevCd = cd;
                    RaiseSignalChanged(cts, dsr, cd);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException)
            {
                // Port was closed concurrently; the polling loop exits cleanly.
                break;
            }
        }
    }

    #endregion
}
