// -----------------------------------------------------------------------------
// File:        IosSerialConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: iOS serial connection implementation using the External Accessory framework.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using System.Text;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using ExternalAccessory;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Ios;

/// <summary>
/// iOS serial connection implemented via the <c>ExternalAccessory</c> framework.
/// </summary>
/// <remarks>
/// <para>
/// iOS does not expose traditional serial ports. Instead, serial communication is
/// achieved through one of three mechanisms:
/// <list type="bullet">
///   <item><description>
///     <b>MFi External Accessories</b> — physical accessories that communicate via the
///     Lightning/USB-C connector using the <c>ExternalAccessory</c> framework. The
///     accessory must declare a supported protocol string that matches the app's
///     <c>UISupportedExternalAccessoryProtocols</c> Info.plist entry.
///   </description></item>
///   <item><description>
///     <b>Bluetooth Classic (SPP)</b> — accessories paired via Bluetooth using the
///     Serial Port Profile. Also uses <c>ExternalAccessory</c>.
///   </description></item>
///   <item><description>
///     <b>BLE (Bluetooth Low Energy)</b> — requires the <c>CoreBluetooth</c> framework
///     and a custom characteristic UUID. Not covered by this implementation.
///   </description></item>
/// </list>
/// </para>
/// <para>
/// Hardware signals (DTR, RTS, CTS, DSR, CD) are not supported on iOS and behave as
/// no-ops or return <c>false</c>.
/// </para>
/// </remarks>
[SupportedOSPlatform("ios")]
internal sealed class IosSerialConnection : SerialConnection
{
    #region Fields

    /// <summary>Stores accessory for this type's operations.</summary>
    private EAAccessory? _accessory;
    /// <summary>Stores session for this type's operations.</summary>
    private EASession? _session;
    /// <summary>Stores operation lock for this type's operations.</summary>
    private readonly SemaphoreSlim _operationLock = new(1, 1);
    /// <summary>Stores receive buffer for this type's operations.</summary>
    private readonly List<byte> _receiveBuffer = [];
    /// <summary>Stores is open for this type's operations.</summary>
    private bool _isOpen;

    #endregion

    #region Constructor

    /// <summary>Initialises a new instance of <see cref="IosSerialConnection"/>.</summary>
    /// <param name="portName">
    /// The accessory protocol string (e.g. "com.example.device.protocol").
    /// Maps to the <c>protocolString</c> of the connected <see cref="EAAccessory"/>.
    /// </param>
    /// <param name="options">Options used to configure the serial connection.</param>
    /// <param name="logger">Logger instance for diagnostic output.</param>
    internal IosSerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
        : base(portName, options, logger)
    {
    }

    #endregion

    #region Properties

    /// <inheritdoc/>
    public override bool IsOpen => _isOpen;

    /// <inheritdoc/>
    /// <remarks>Not supported on iOS. The setter is a no-op.</remarks>
    public override bool DtrEnable { get => false; set { } }

    /// <inheritdoc/>
    /// <remarks>Not supported on iOS. The setter is a no-op.</remarks>
    public override bool RtsEnable { get => false; set { } }

    /// <inheritdoc/>
    /// <remarks>Always <c>false</c> on iOS — hardware signals are not exposed.</remarks>
    public override bool CtsHolding => false;

    /// <inheritdoc/>
    /// <remarks>Always <c>false</c> on iOS — hardware signals are not exposed.</remarks>
    public override bool DsrHolding => false;

    /// <inheritdoc/>
    /// <remarks>Always <c>false</c> on iOS — hardware signals are not exposed.</remarks>
    public override bool CdHolding => false;

    /// <inheritdoc/>
    public override int BytesToRead
    {
        get
        {
            lock (_receiveBuffer)
            {
                return _receiveBuffer.Count;
            }
        }
    }

    /// <inheritdoc/>
    /// <remarks>Always <c>0</c> — the output stream is unbuffered.</remarks>
    public override int BytesToWrite => 0;

    #endregion

    #region Core Operations

    /// <inheritdoc/>
    protected override void OpenCore()
    {
        _accessory = FindAccessory(Options.PortName)
            ?? throw new InvalidOperationException(
                $"No connected EAAccessory supports the protocol '{Options.PortName}'. " +
                "Ensure the accessory is connected and the protocol is declared in Info.plist.");

        _session = new EASession(_accessory, Options.PortName);

        // Assign the delegate before scheduling so HasBytesAvailable events that arrive
        // in the window between schedule and open are not lost.
        _session!.InputStream!.Delegate = new InputStreamDelegate(this);

        // NSStream requires scheduling on a run loop before it can deliver events.
        // Without this, HasBytesAvailable never fires and DataReceived is never raised.
        _session!.InputStream!.Schedule(NSRunLoop.Main, NSRunLoopMode.Default);
        _session!.OutputStream!.Schedule(NSRunLoop.Main, NSRunLoopMode.Default);

        _session!.InputStream!.Open();
        _session!.OutputStream!.Open();
        _isOpen = true;
    }

    /// <inheritdoc/>
    protected override Task OpenCoreAsync(CancellationToken cancellationToken) =>
        Task.Run(OpenCore, cancellationToken);

    /// <inheritdoc/>
    protected override void CloseCore()
    {
        if (!_isOpen)
        {
            return;
        }

        // Unschedule before closing to prevent late-arriving events after teardown.
        _session?.InputStream?.Unschedule(NSRunLoop.Main, NSRunLoopMode.Default);
        _session?.OutputStream?.Unschedule(NSRunLoop.Main, NSRunLoopMode.Default);
        _session?.InputStream?.Close();
        _session?.OutputStream?.Close();
        _session?.Dispose();
        _session = null;
        _accessory = null;
        _isOpen = false;
    }

    /// <inheritdoc/>
    protected override Task CloseCoreAsync(CancellationToken cancellationToken) =>
        Task.Run(CloseCore, cancellationToken);

    /// <inheritdoc/>
    protected override int ReadCore(byte[] buffer, int offset, int count)
    {
        EnsureOpen();
        lock (_receiveBuffer)
        {
            var available = Math.Min(_receiveBuffer.Count, count);
            if (available == 0)
            {
                return 0;
            }

            _receiveBuffer.CopyTo(0, buffer, offset, available);
            _receiveBuffer.RemoveRange(0, available);
            return available;
        }
    }

    /// <inheritdoc/>
    protected override async Task<int> ReadCoreAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken)
    {
        EnsureOpen();

        // Poll until data is available or cancelled.
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (_receiveBuffer)
            {
                if (_receiveBuffer.Count > 0)
                {
                    return ReadCore(buffer, offset, count);
                }
            }

            await Task.Delay(10, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    protected override string ReadExistingCore()
    {
        EnsureOpen();
        lock (_receiveBuffer)
        {
            if (_receiveBuffer.Count == 0)
            {
                return string.Empty;
            }

            var bytes = _receiveBuffer.ToArray();
            _receiveBuffer.Clear();
            return (Options.TextEncoding ?? Encoding.UTF8).GetString(bytes);
        }
    }

    /// <inheritdoc/>
    protected override Task<string> ReadExistingCoreAsync(CancellationToken cancellationToken) =>
        Task.FromResult(ReadExistingCore());

    /// <inheritdoc/>
    protected override string ReadLineCore()
    {
        EnsureOpen();
        var sb = new StringBuilder();
        var newLine = Options.NewLine ?? "\n";
        var encoding = Options.TextEncoding ?? Encoding.UTF8;

        // Blocking poll
        while (true)
        {
            string partial;
            lock (_receiveBuffer)
            {
                if (_receiveBuffer.Count > 0)
                {
                    partial = encoding.GetString([.. _receiveBuffer]);
                    if (partial.Contains(newLine, StringComparison.Ordinal))
                    {
                        var idx = partial.IndexOf(newLine, StringComparison.Ordinal);
                        var line = partial[..idx];
                        var remaining = partial[(idx + newLine.Length)..];
                        _receiveBuffer.Clear();
                        _receiveBuffer.AddRange(encoding.GetBytes(remaining));
                        return line;
                    }

                    _ = sb.Append(partial);
                    _receiveBuffer.Clear();
                }
            }

            Thread.Sleep(10);
        }
    }

    /// <inheritdoc/>
    protected override async Task<string> ReadLineCoreAsync(CancellationToken cancellationToken)
    {
        EnsureOpen();
        var sb = new StringBuilder();
        var newLine = Options.NewLine ?? "\n";
        var encoding = Options.TextEncoding ?? Encoding.UTF8;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (_receiveBuffer)
            {
                if (_receiveBuffer.Count > 0)
                {
                    var current = sb.ToString() + encoding.GetString([.. _receiveBuffer]);
                    if (current.Contains(newLine, StringComparison.Ordinal))
                    {
                        var idx = current.IndexOf(newLine, StringComparison.Ordinal);
                        var line = current[..idx];
                        var remaining = current[(idx + newLine.Length)..];
                        _receiveBuffer.Clear();
                        _receiveBuffer.AddRange(encoding.GetBytes(remaining));
                        return line;
                    }

                    _ = sb.Append(encoding.GetString([.. _receiveBuffer]));
                    _receiveBuffer.Clear();
                }
            }

            await Task.Delay(10, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    protected override void WriteCore(byte[] buffer, int offset, int count)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(buffer);
        WriteToOutputStream(buffer, offset, count);
    }

    /// <inheritdoc/>
    protected override async Task WriteCoreAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken)
    {
        EnsureOpen();
        await _operationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            WriteToOutputStream(buffer, offset, count);
        }
        finally
        {
            _ = _operationLock.Release();
        }
    }

    /// <inheritdoc/>
    protected override void WriteTextCore(string text)
    {
        EnsureOpen();
        var bytes = (Options.TextEncoding ?? Encoding.UTF8).GetBytes(text);
        WriteToOutputStream(bytes, 0, bytes.Length);
    }

    /// <inheritdoc/>
    protected override Task WriteTextCoreAsync(string text, CancellationToken cancellationToken) =>
        Task.Run(() => WriteTextCore(text), cancellationToken);

    /// <inheritdoc/>
    protected override void WriteLineCore(string text) => WriteTextCore(text + (Options.NewLine ?? "\n"));

    /// <inheritdoc/>
    protected override Task WriteLineCoreAsync(string text, CancellationToken cancellationToken) =>
        Task.Run(() => WriteLineCore(text), cancellationToken);

    /// <inheritdoc/>
    protected override void FlushCore()
    {
        // EASession output stream flushes automatically.
    }

    /// <inheritdoc/>
    protected override Task FlushCoreAsync(CancellationToken cancellationToken) =>
        Task.CompletedTask;

    /// <inheritdoc/>
    protected override void DiscardInBufferCore()
    {
        lock (_receiveBuffer)
        {
            _receiveBuffer.Clear();
        }
    }

    /// <inheritdoc/>
    protected override void DiscardOutBufferCore()
    {
        // Output stream is unbuffered on iOS.
    }

    /// <inheritdoc/>
    protected override void CancelPendingOperationsCore()
    {
        DiscardInBufferCore();
        DiscardOutBufferCore();
    }

    #endregion

    #region Dispose

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        CloseCore();
        _operationLock.Dispose();
    }

    #endregion

    #region Private Helpers

    /// <summary>Performs the ensure open operation using the supplied arguments.</summary>
    private void EnsureOpen()
    {
        if (!_isOpen)
        {
            throw new InvalidOperationException("The serial connection is not open.");
        }
    }

    /// <summary>Searches connected accessories for one that supports <paramref name="protocolString"/>.</summary>
    private static EAAccessory? FindAccessory(string protocolString) =>
        EAAccessoryManager.SharedAccessoryManager
            .ConnectedAccessories
            .FirstOrDefault(a => a.ProtocolStrings.Contains(protocolString, StringComparer.Ordinal));

    /// <summary>Performs the write to output stream operation using the supplied arguments.</summary>
    /// <param name="buffer">The buffer argument.</param>
    /// <param name="offset">The offset argument.</param>
    /// <param name="count">The count argument.</param>
    private void WriteToOutputStream(byte[] buffer, int offset, int count)
    {
        if (_session?.OutputStream is not { } outputStream)
        {
            throw new InvalidOperationException("Output stream is not available.");
        }

        var remaining = count;
        var currentOffset = offset;

        while (remaining > 0)
        {
            // NSOutputStream.Write requires a byte[] (not a Span), so we copy the chunk.
            var chunkSize = Math.Min(remaining, 4096);
            var chunk = new byte[chunkSize];
            Buffer.BlockCopy(buffer, currentOffset, chunk, 0, chunkSize);

            var written = outputStream.Write(chunk, (nuint)chunkSize);
            if (written < 0)
            {
                throw new IOException("Failed to write to the EASession output stream.");
            }

            currentOffset += (int)written;
            remaining -= (int)written;
        }
    }

    /// <summary>
    /// Receives data from the EASession input stream and raises the appropriate events.
    /// </summary>
    internal void OnInputStreamDataAvailable(NSInputStream inputStream)
    {
        var buffer = new byte[4096];
        int bytesRead;

        while ((bytesRead = (int)inputStream.Read(buffer, (nuint)buffer.Length)) > 0)
        {
            var data = buffer[..bytesRead];

            lock (_receiveBuffer)
            {
                _receiveBuffer.AddRange(data);
            }

            RaiseDataReceived(data);

            try
            {
                var text = (Options.TextEncoding ?? Encoding.UTF8).GetString(data);
                RaiseTextReceived(text);
            }
            catch (DecoderFallbackException)
            {
                // Binary-only data — DataReceived was raised.
            }
        }
    }

    #endregion

    #region Nested Types

    /// <summary>Delegates input-stream events to the owning <see cref="IosSerialConnection"/>.</summary>
    private sealed class InputStreamDelegate(IosSerialConnection owner) : NSObject, INSStreamDelegate
    {
        /// <summary>Performs the handle event operation using the supplied arguments.</summary>
        /// <param name="theStream">The the stream argument.</param>
        /// <param name="streamEvent">The stream event argument.</param>
        internal void HandleEvent(NSStream theStream, NSStreamEvent streamEvent)
        {
            if (streamEvent == NSStreamEvent.HasBytesAvailable && theStream is NSInputStream inputStream)
            {
                owner.OnInputStreamDataAvailable(inputStream);
            }
        }
    }

    #endregion
}
