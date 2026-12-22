// -----------------------------------------------------------------------------
// File:        AndroidSerialConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Android serial connection via USB Host API (UsbManager).
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using System.Text;
using Android.Hardware.Usb;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Android;

/// <summary>
/// Android serial connection implemented via the <c>Android.Hardware.Usb</c> API.
/// </summary>
/// <remarks>
/// <para>
/// Android exposes serial-over-USB through the USB Host API (<see cref="UsbManager"/>).
/// Common USB-serial chips (FTDI FT232, Silicon Labs CP210x, WCH CH340/CH341,
/// Prolific PL2303) use vendor-specific protocols at the USB transfer level.
/// </para>
/// <para>
/// This implementation performs <b>raw bulk-endpoint I/O</b> and does not emulate
/// the chip-specific control sequences needed for full UART configuration (baud rate,
/// parity, stop bits) on FTDI/CP210x adapters. For production use, a chip-specific
/// driver library (such as <em>felHR85/UsbSerial</em>) should be preferred.
/// </para>
/// <para>
/// Hardware signals (DTR, RTS, CTS, DSR, CD) are not supported by raw bulk I/O and
/// behave as no-ops or return <c>false</c>.
/// </para>
/// <para>
/// The <c>portName</c> accepted by the factory is the device name returned by
/// <see cref="UsbDevice.DeviceName"/> (e.g. "/dev/bus/usb/001/002").
/// </para>
/// </remarks>
[SupportedOSPlatform("android21.0")]
internal sealed class AndroidSerialConnection : SerialConnection
{
    #region Constants

    /// <summary>USB bulk-transfer timeout in milliseconds.</summary>
    private const int BulkTransferTimeoutMs = 1000;

    /// <summary>Maximum size of a single bulk-transfer chunk.</summary>
    private const int BulkBufferSize = 4096;

    #endregion

    #region Fields

    /// <summary>Stores usb manager for this type's operations.</summary>
    private readonly UsbManager _usbManager;
    /// <summary>Stores device for this type's operations.</summary>
    private UsbDevice? _device;
    /// <summary>Stores connection for this type's operations.</summary>
    private UsbDeviceConnection? _connection;
    /// <summary>Stores in endpoint for this type's operations.</summary>
    private UsbEndpoint? _inEndpoint;
    /// <summary>Stores out endpoint for this type's operations.</summary>
    private UsbEndpoint? _outEndpoint;
    /// <summary>Stores read cts for this type's operations.</summary>
    private CancellationTokenSource? _readCts;
    /// <summary>Stores receive buffer for this type's operations.</summary>
    private readonly List<byte> _receiveBuffer = [];
    /// <summary>Stores claimed interface for this type's operations.</summary>
    private UsbInterface? _claimedInterface;
    /// <summary>Stores write lock for this type's operations.</summary>
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    /// <summary>Stores is open for this type's operations.</summary>
    private bool _isOpen;

    #endregion

    #region Constructor

    /// <summary>Initialises a new instance of <see cref="AndroidSerialConnection"/>.</summary>
    /// <param name="portName">The USB device name (e.g. "/dev/bus/usb/001/002").</param>
    /// <param name="options">Options used to configure the serial connection.</param>
    /// <param name="logger">Logger instance for diagnostic output.</param>
    /// <param name="usbManager">The Android <see cref="UsbManager"/> used to enumerate and open USB devices.</param>
    internal AndroidSerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger,
        UsbManager usbManager)
        : base(portName, options, logger)
    {
        ArgumentNullException.ThrowIfNull(usbManager);
        _usbManager = usbManager;
    }

    #endregion

    #region Properties

    /// <inheritdoc/>
    public override bool IsOpen => _isOpen;

    /// <inheritdoc/>
    /// <remarks>Not supported via raw USB bulk I/O. The setter is a no-op.</remarks>
    public override bool DtrEnable { get => false; set { } }

    /// <inheritdoc/>
    /// <remarks>Not supported via raw USB bulk I/O. The setter is a no-op.</remarks>
    public override bool RtsEnable { get => false; set { } }

    /// <inheritdoc/>
    /// <remarks>Always <c>false</c> — hardware signals are not exposed by raw bulk I/O.</remarks>
    public override bool CtsHolding => false;

    /// <inheritdoc/>
    /// <remarks>Always <c>false</c> — hardware signals are not exposed by raw bulk I/O.</remarks>
    public override bool DsrHolding => false;

    /// <inheritdoc/>
    /// <remarks>Always <c>false</c> — hardware signals are not exposed by raw bulk I/O.</remarks>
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
    /// <remarks>Always <c>0</c> — output is unbuffered.</remarks>
    public override int BytesToWrite => 0;

    #endregion

    #region Core Operations

    /// <inheritdoc/>
    protected override void OpenCore()
    {
        _device = FindDevice(_usbManager, Options.PortName)
            ?? throw new InvalidOperationException(
                $"USB device '{Options.PortName}' was not found. " +
                "Ensure the device is connected and USB permission has been granted.");

        _connection = _usbManager.OpenDevice(_device)
            ?? throw new InvalidOperationException(
                $"Failed to open USB device '{Options.PortName}'. " +
                "Check that the app has USB host permission in the manifest.");

        (_inEndpoint, _outEndpoint, var usbInterface) = FindBulkEndpoints(_device);

        if (usbInterface is not null)
        {
            _claimedInterface = usbInterface;
            _connection.ClaimInterface(_claimedInterface, true);
            UsbUartConfigurator.Configure(_connection, _device, _claimedInterface, Options);
        }

        _readCts = new CancellationTokenSource();
        _ = Task.Run(() => ReadLoopAsync(_readCts.Token), _readCts.Token);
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

        _readCts?.Cancel();
        _readCts?.Dispose();
        _readCts = null;

        if (_claimedInterface is not null)
        {
            _connection?.ReleaseInterface(_claimedInterface);
            _claimedInterface = null;
        }

        _connection?.Close();
        _connection = null;
        _device = null;
        _inEndpoint = null;
        _outEndpoint = null;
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
        var newLine = Options.NewLine ?? "\n";
        var encoding = Options.TextEncoding ?? Encoding.UTF8;
        var accumulated = new StringBuilder();

        while (true)
        {
            lock (_receiveBuffer)
            {
                if (_receiveBuffer.Count > 0)
                {
                    accumulated.Append(encoding.GetString([.. _receiveBuffer]));
                    _receiveBuffer.Clear();
                    var text = accumulated.ToString();
                    var idx = text.IndexOf(newLine, StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        var line = text[..idx];
                        var remaining = text[(idx + newLine.Length)..];
                        _receiveBuffer.AddRange(encoding.GetBytes(remaining));
                        return line;
                    }
                }
            }

            Thread.Sleep(10);
        }
    }

    /// <inheritdoc/>
    protected override async Task<string> ReadLineCoreAsync(CancellationToken cancellationToken)
    {
        EnsureOpen();
        var newLine = Options.NewLine ?? "\n";
        var encoding = Options.TextEncoding ?? Encoding.UTF8;
        var accumulated = new StringBuilder();

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (_receiveBuffer)
            {
                if (_receiveBuffer.Count > 0)
                {
                    accumulated.Append(encoding.GetString([.. _receiveBuffer]));
                    _receiveBuffer.Clear();
                    var text = accumulated.ToString();
                    var idx = text.IndexOf(newLine, StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        var line = text[..idx];
                        var remaining = text[(idx + newLine.Length)..];
                        _receiveBuffer.AddRange(encoding.GetBytes(remaining));
                        return line;
                    }
                }
            }

            await Task.Delay(10, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    protected override void WriteCore(byte[] buffer, int offset, int count)
    {
        EnsureOpen();
        WriteBulk(buffer, offset, count);
    }

    /// <inheritdoc/>
    protected override async Task WriteCoreAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken)
    {
        EnsureOpen();
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            WriteBulk(buffer, offset, count);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <inheritdoc/>
    protected override void WriteTextCore(string text)
    {
        var bytes = (Options.TextEncoding ?? Encoding.UTF8).GetBytes(text);
        WriteCore(bytes, 0, bytes.Length);
    }

    /// <inheritdoc/>
    protected override Task WriteTextCoreAsync(string text, CancellationToken cancellationToken) =>
        Task.Run(() => WriteTextCore(text), cancellationToken);

    /// <inheritdoc/>
    protected override void WriteLineCore(string text) =>
        WriteTextCore(text + (Options.NewLine ?? "\n"));

    /// <inheritdoc/>
    protected override Task WriteLineCoreAsync(string text, CancellationToken cancellationToken) =>
        Task.Run(() => WriteLineCore(text), cancellationToken);

    /// <inheritdoc/>
    protected override void FlushCore()
    {
        // USB bulk transfers are synchronous — no explicit flush needed.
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
        // Output is unbuffered.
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
        _writeLock.Dispose();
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

    /// <summary>Performs the find device operation using the supplied arguments.</summary>
    /// <param name="usbManager">The usb manager argument.</param>
    /// <param name="deviceName">The device name argument.</param>
    /// <returns>The operation result as UsbDevice?.</returns>
    private static UsbDevice? FindDevice(UsbManager usbManager, string deviceName)
    {
        if (usbManager.DeviceList is not { } list)
        {
            return null;
        }

        return list.Values
            .OfType<UsbDevice>()
            .FirstOrDefault(d => d.DeviceName == deviceName);
    }

    /// <summary>Performs the find bulk endpoints operation using the supplied arguments.</summary>
    /// <param name="device">The device argument.</param>
    /// <returns>The operation result as (UsbEndpoint? inEndpoint, UsbEndpoint? outEndpoint, UsbInterface? iface).</returns>
    private static (UsbEndpoint? inEndpoint, UsbEndpoint? outEndpoint, UsbInterface? iface) FindBulkEndpoints(UsbDevice device)
    {
        UsbEndpoint? inEndpoint = null;
        UsbEndpoint? outEndpoint = null;
        UsbInterface? foundInterface = null;

        for (var i = 0; i < device.InterfaceCount; i++)
        {
            var usbInterface = device.GetInterface(i);
            if (usbInterface is null)
            {
                continue;
            }

            for (var j = 0; j < usbInterface.EndpointCount; j++)
            {
                var endpoint = usbInterface.GetEndpoint(j);
                if (endpoint?.Type != UsbAddressing.XferBulk)
                {
                    continue;
                }

                if (endpoint.Direction == UsbAddressing.In)
                {
                    inEndpoint = endpoint;
                }
                else
                {
                    outEndpoint = endpoint;
                }
            }

            if (inEndpoint is not null && outEndpoint is not null)
            {
                foundInterface = usbInterface;
                break;
            }
        }

        return (inEndpoint, outEndpoint, foundInterface);
    }

    /// <summary>Performs the write bulk operation using the supplied arguments.</summary>
    /// <param name="buffer">The buffer argument.</param>
    /// <param name="offset">The offset argument.</param>
    /// <param name="count">The count argument.</param>
    private void WriteBulk(byte[] buffer, int offset, int count)
    {
        if (_connection is null || _outEndpoint is null)
        {
            throw new InvalidOperationException("USB connection or output endpoint is not available.");
        }

        var remaining = count;
        var currentOffset = offset;

        while (remaining > 0)
        {
            var chunkSize = Math.Min(remaining, BulkBufferSize);
            var chunk = new byte[chunkSize];
            Buffer.BlockCopy(buffer, currentOffset, chunk, 0, chunkSize);

            var transferred = _connection.BulkTransfer(_outEndpoint, chunk, chunkSize, BulkTransferTimeoutMs);
            if (transferred < 0)
            {
                throw new IOException($"USB bulk transfer failed with result {transferred}.");
            }

            currentOffset += transferred;
            remaining -= transferred;
        }
    }

    /// <summary>Performs the read loop async operation using the supplied arguments.</summary>
    /// <param name="cancellationToken">Token observed to cancel the operation.</param>
    /// <returns>The operation result as Task.</returns>
    private async Task ReadLoopAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[BulkBufferSize];

        while (!cancellationToken.IsCancellationRequested)
        {
            if (_connection is null || _inEndpoint is null)
            {
                break;
            }

            int bytesRead;
            try
            {
                bytesRead = _connection.BulkTransfer(_inEndpoint, buffer, buffer.Length, BulkTransferTimeoutMs);
            }
            catch (Exception ex)
            {
                RaiseErrorReceived($"USB read error: {ex.Message}", ex);
                break;
            }

            if (bytesRead > 0)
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

            // Brief yield to prevent a tight loop when no data arrives.
            await Task.Delay(1, cancellationToken).ConfigureAwait(false);
        }
    }

    #endregion
}
