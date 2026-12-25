// -----------------------------------------------------------------------------
// File:        SerialPortConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Implements desktop serial connections using System.IO.Ports.SerialPort.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.IO.Ports;
using System.Text;
using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Common;

/// <summary>
/// Concrete <see cref="SerialConnection"/> backed by <see cref="SerialPort"/> for desktop
/// platforms (Windows, Linux, macOS). Platform subclasses may further specialise port
/// discovery while inheriting the full I/O implementation.
/// </summary>
public abstract class SerialPortConnection : SerialConnection
{
    #region Fields
    /// <summary>Gets the underlying <see cref="SerialPort"/> for use by subclasses.</summary>
    protected SerialPort Port { get; }

    #endregion

    #region Constructor

    /// <summary>Initialises a new instance of <see cref="SerialPortConnection"/>.</summary>
    /// <param name="portName">The serial port name (e.g. "COM1", "/dev/ttyUSB0").</param>
    /// <param name="options">Options used to configure the serial connection.</param>
    /// <param name="logger">Logger instance for diagnostic output.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="portName"/>, <paramref name="options"/>, or <paramref name="logger"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="options"/> contains an unsupported parity, stop-bits, or handshake value.
    /// </exception>
    protected SerialPortConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
        : base(portName, options, logger)
    {
        Port = CreateAndConfigureSerialPort(portName, options);
        Port.DataReceived += OnPortDataReceived;
        Port.ErrorReceived += OnPortErrorReceived;
        Port.PinChanged += OnPortPinChanged;
    }

    #endregion

    #region Properties

    /// <inheritdoc/>
    public override bool IsOpen => Port.IsOpen;

    /// <inheritdoc/>
    public override bool DtrEnable
    {
        get => Port.DtrEnable;
        set => Port.DtrEnable = value;
    }

    /// <inheritdoc/>
    public override bool RtsEnable
    {
        get => Port.RtsEnable;
        set => Port.RtsEnable = value;
    }

    /// <inheritdoc/>
    public override bool CtsHolding => Port.CtsHolding;

    /// <inheritdoc/>
    public override bool DsrHolding => Port.DsrHolding;

    /// <inheritdoc/>
    public override bool CdHolding => Port.CDHolding;

    /// <inheritdoc/>
    public override int BytesToRead => Port.BytesToRead;

    /// <inheritdoc/>
    public override int BytesToWrite => Port.BytesToWrite;

    #endregion

    #region Core Operations

    /// <inheritdoc/>
    protected override void OpenCore() => Port.Open();

    /// <inheritdoc/>
    protected override Task OpenCoreAsync(CancellationToken cancellationToken) =>
        Task.Run(Port.Open, cancellationToken);

    /// <inheritdoc/>
    protected override void CloseCore() => Port.Close();

    /// <inheritdoc/>
    protected override Task CloseCoreAsync(CancellationToken cancellationToken) =>
        Task.Run(Port.Close, cancellationToken);

    /// <inheritdoc/>
    protected override int ReadCore(byte[] buffer, int offset, int count) =>
        Port.Read(buffer, offset, count);

    /// <inheritdoc/>
    protected override async Task<int> ReadCoreAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken) =>
        await Port.BaseStream.ReadAsync(buffer.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    protected override string ReadExistingCore() => Port.ReadExisting();

    /// <inheritdoc/>
    protected override Task<string> ReadExistingCoreAsync(CancellationToken cancellationToken) =>
        Task.Run(Port.ReadExisting, cancellationToken);

    /// <inheritdoc/>
    protected override string ReadLineCore() => Port.ReadLine();

    /// <inheritdoc/>
    protected override Task<string> ReadLineCoreAsync(CancellationToken cancellationToken) =>
        Task.Run(Port.ReadLine, cancellationToken);

    /// <inheritdoc/>
    protected override void WriteCore(byte[] buffer, int offset, int count) =>
        Port.Write(buffer, offset, count);

    /// <inheritdoc/>
    protected override async Task WriteCoreAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken) =>
        await Port.BaseStream.WriteAsync(buffer.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    protected override void WriteTextCore(string text) => Port.Write(text);

    /// <inheritdoc/>
    protected override Task WriteTextCoreAsync(string text, CancellationToken cancellationToken) =>
        Task.Run(() => Port.Write(text), cancellationToken);

    /// <inheritdoc/>
    protected override void WriteLineCore(string text) => Port.WriteLine(text);

    /// <inheritdoc/>
    protected override Task WriteLineCoreAsync(string text, CancellationToken cancellationToken) =>
        Task.Run(() => Port.WriteLine(text), cancellationToken);

    /// <inheritdoc/>
    protected override void FlushCore() => Port.BaseStream.Flush();

    /// <inheritdoc/>
    protected override async Task FlushCoreAsync(CancellationToken cancellationToken) =>
        await Port.BaseStream.FlushAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    protected override void DiscardInBufferCore() => Port.DiscardInBuffer();

    /// <inheritdoc/>
    protected override void DiscardOutBufferCore() => Port.DiscardOutBuffer();

    /// <inheritdoc/>
    protected override void CancelPendingOperationsCore()
    {
        Port.DiscardInBuffer();
        Port.DiscardOutBuffer();
    }

    #endregion

    #region Dispose

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        Port.DataReceived -= OnPortDataReceived;
        Port.ErrorReceived -= OnPortErrorReceived;
        Port.PinChanged -= OnPortPinChanged;

        if (Port.IsOpen)
        {
            Port.Close();
        }

        Port.Dispose();
    }

    #endregion

    #region Private Helpers

    /// <summary>Creates and configures a <see cref="SerialPort"/> from the provided port name and options.</summary>
    /// <param name="portName">The serial port name.</param>
    /// <param name="options">The serial connection options.</param>
    /// <returns>A configured and ready-to-open <see cref="SerialPort"/> instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="options"/> contains an unsupported parity, stop-bits, or handshake value.
    /// </exception>
    internal static SerialPort CreateAndConfigureSerialPort(string portName, SerialConnectionOptions options) =>
        new(portName)
        {
            BaudRate = options.BaudRate,
            DataBits = options.DataBits,
            Parity = options.Parity switch
            {
                SerialParity.None => Parity.None,
                SerialParity.Odd => Parity.Odd,
                SerialParity.Even => Parity.Even,
                SerialParity.Mark => Parity.Mark,
                SerialParity.Space => Parity.Space,
                _ => throw new ArgumentOutOfRangeException(nameof(options), options.Parity, "Unsupported parity value.")
            },
            StopBits = options.StopBits switch
            {
                SerialStopBits.None => StopBits.None,
                SerialStopBits.One => StopBits.One,
                SerialStopBits.Two => StopBits.Two,
                SerialStopBits.OnePointFive => StopBits.OnePointFive,
                _ => throw new ArgumentOutOfRangeException(nameof(options), options.StopBits, "Unsupported stop-bits value.")
            },
            Handshake = options.Handshake switch
            {
                SerialHandshake.None => Handshake.None,
                SerialHandshake.XOnXOff => Handshake.XOnXOff,
                SerialHandshake.RequestToSend => Handshake.RequestToSend,
                SerialHandshake.RequestToSendXOnXOff => Handshake.RequestToSendXOnXOff,
                _ => throw new ArgumentOutOfRangeException(nameof(options), options.Handshake, "Unsupported handshake value.")
            },
            ReadTimeout = options.ReadTimeout,
            WriteTimeout = options.WriteTimeout,
            DtrEnable = options.DtrEnable,
            RtsEnable = options.RtsEnable,
            Encoding = options.TextEncoding,
            NewLine = options.NewLine
        };

    /// <summary>Performs the on port data received operation using the supplied arguments.</summary>
    /// <param name="sender">The sender argument.</param>
    /// <param name="e">The e argument.</param>
    private void OnPortDataReceived(object? sender, System.IO.Ports.SerialDataReceivedEventArgs e)
    {
        if (e.EventType == SerialData.Eof)
        {
            return;
        }

        try
        {
            var available = Port.BytesToRead;
            if (available <= 0)
            {
                return;
            }

            var buffer = new byte[available];
            var bytesRead = Port.Read(buffer, 0, available);

            if (bytesRead > 0)
            {
                var data = bytesRead == available ? buffer : buffer[..bytesRead];
                RaiseDataReceived(data);

                try
                {
                    var text = (Options.TextEncoding ?? Encoding.UTF8).GetString(data);
                    RaiseTextReceived(text);
                }
                catch (DecoderFallbackException)
                {
                    // Binary data that cannot be decoded — only DataReceived was raised.
                }
            }
        }
        catch (Exception ex)
        {
            RaiseErrorReceived($"Error handling DataReceived event: {ex.Message}", ex);
        }
    }

    /// <summary>Performs the on port error received operation using the supplied arguments.</summary>
    /// <param name="sender">The sender argument.</param>
    /// <param name="e">The e argument.</param>
    private void OnPortErrorReceived(object? sender, SerialErrorReceivedEventArgs e)
    {
        var message = e.EventType.ToString();
        RaiseErrorReceived(message);
    }

    /// <summary>Performs the on port pin changed operation using the supplied arguments.</summary>
    /// <param name="sender">The sender argument.</param>
    /// <param name="e">The e argument.</param>
    private void OnPortPinChanged(object? sender, SerialPinChangedEventArgs e)
    {
        try
        {
            RaiseSignalChanged(Port.CtsHolding, Port.DsrHolding, Port.CDHolding);
        }
        catch (Exception ex)
        {
            RaiseErrorReceived($"Error handling PinChanged event: {ex.Message}", ex);
        }
    }

    #endregion
}
