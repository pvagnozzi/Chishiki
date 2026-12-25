// -----------------------------------------------------------------------------
// File:        SerialConnection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base class implementing ISerialConnection with logging and template-method pattern.
// Created:     2026-04-26
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Common;

/// <summary>
/// Abstract base class for cross-platform serial connections.
/// Implements guard logic, structured logging, and the template-method pattern
/// so that platform subclasses only implement the core I/O operations.
/// </summary>
public abstract class SerialConnection : Disposable, ISerialConnection
{
    #region Constructor

    /// <summary>Initializes a new instance of the <see cref="SerialConnection"/> class.</summary>
    /// <param name="portName">The serial port name (e.g., "COM1", "/dev/ttyUSB0").</param>
    /// <param name="options">Options used to configure the serial connection.</param>
    /// <param name="logger">Logger instance for diagnostic output.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="portName"/>, <paramref name="options"/>, or <paramref name="logger"/> is <c>null</c>.
    /// </exception>
    protected SerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(portName);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        Options = options;
        SerialConnectionLogging.LogConstructorInitializing(logger, portName);
        SerialConnectionLogging.LogConstructorCompleted(logger, portName);
    }

    #endregion

    #region Events

    /// <inheritdoc/>
    public event EventHandler<SerialDataReceivedEventArgs>? DataReceived;

    /// <inheritdoc/>
    public event EventHandler<SerialTextReceivedEventArgs>? TextReceived;

    /// <inheritdoc/>
    public event EventHandler<SerialErrorEventArgs>? ErrorReceived;

    /// <inheritdoc/>
    public event EventHandler<SerialSignalChangedEventArgs>? SignalChanged;

    #endregion

    #region Properties

    /// <inheritdoc/>
    public SerialConnectionOptions Options { get; }

    /// <inheritdoc/>
    public abstract bool IsOpen { get; }

    /// <inheritdoc/>
    public abstract bool DtrEnable { get; set; }

    /// <inheritdoc/>
    public abstract bool RtsEnable { get; set; }

    /// <inheritdoc/>
    public abstract bool CtsHolding { get; }

    /// <inheritdoc/>
    public abstract bool DsrHolding { get; }

    /// <inheritdoc/>
    public abstract bool CdHolding { get; }

    /// <inheritdoc/>
    public abstract int BytesToRead { get; }

    /// <inheritdoc/>
    public abstract int BytesToWrite { get; }

    #endregion

    #region Abstract Core Operations

    /// <summary>Platform-specific port-open implementation.</summary>
    protected abstract void OpenCore();

    /// <summary>Platform-specific asynchronous port-open implementation.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    protected abstract Task OpenCoreAsync(CancellationToken cancellationToken);

    /// <summary>Platform-specific port-close implementation.</summary>
    protected abstract void CloseCore();

    /// <summary>Platform-specific asynchronous port-close implementation.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    protected abstract Task CloseCoreAsync(CancellationToken cancellationToken);

    /// <summary>Platform-specific binary read implementation.</summary>
    /// <param name="buffer">Buffer to fill.</param>
    /// <param name="offset">Byte offset in <paramref name="buffer"/> at which to begin writing.</param>
    /// <param name="count">Maximum number of bytes to read.</param>
    /// <returns>Number of bytes actually read.</returns>
    protected abstract int ReadCore(byte[] buffer, int offset, int count);

    /// <summary>Platform-specific asynchronous binary read implementation.</summary>
    /// <param name="buffer">Buffer to fill.</param>
    /// <param name="offset">Byte offset in <paramref name="buffer"/> at which to begin writing.</param>
    /// <param name="count">Maximum number of bytes to read.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Number of bytes actually read.</returns>
    protected abstract Task<int> ReadCoreAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken);

    /// <summary>Platform-specific implementation to read all currently buffered text.</summary>
    /// <returns>All text currently available in the receive buffer.</returns>
    protected abstract string ReadExistingCore();

    /// <summary>Platform-specific asynchronous implementation to read all currently buffered text.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>All text currently available in the receive buffer.</returns>
    protected abstract Task<string> ReadExistingCoreAsync(CancellationToken cancellationToken);

    /// <summary>Platform-specific implementation to read one line of text.</summary>
    /// <returns>A line of text without the line terminator.</returns>
    protected abstract string ReadLineCore();

    /// <summary>Platform-specific asynchronous implementation to read one line of text.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A line of text without the line terminator.</returns>
    protected abstract Task<string> ReadLineCoreAsync(CancellationToken cancellationToken);

    /// <summary>Platform-specific binary write implementation.</summary>
    /// <param name="buffer">Source buffer.</param>
    /// <param name="offset">Byte offset in <paramref name="buffer"/> at which to begin reading.</param>
    /// <param name="count">Number of bytes to write.</param>
    protected abstract void WriteCore(byte[] buffer, int offset, int count);

    /// <summary>Platform-specific asynchronous binary write implementation.</summary>
    /// <param name="buffer">Source buffer.</param>
    /// <param name="offset">Byte offset in <paramref name="buffer"/> at which to begin reading.</param>
    /// <param name="count">Number of bytes to write.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    protected abstract Task WriteCoreAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken);

    /// <summary>Platform-specific text-write implementation (no line terminator).</summary>
    /// <param name="text">Text to write.</param>
    protected abstract void WriteTextCore(string text);

    /// <summary>Platform-specific asynchronous text-write implementation (no line terminator).</summary>
    /// <param name="text">Text to write.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    protected abstract Task WriteTextCoreAsync(string text, CancellationToken cancellationToken);

    /// <summary>Platform-specific line-write implementation (appends line terminator).</summary>
    /// <param name="text">Text to write before the line terminator.</param>
    protected abstract void WriteLineCore(string text);

    /// <summary>Platform-specific asynchronous line-write implementation (appends line terminator).</summary>
    /// <param name="text">Text to write before the line terminator.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    protected abstract Task WriteLineCoreAsync(string text, CancellationToken cancellationToken);

    /// <summary>Platform-specific flush implementation.</summary>
    protected abstract void FlushCore();

    /// <summary>Platform-specific asynchronous flush implementation.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    protected abstract Task FlushCoreAsync(CancellationToken cancellationToken);

    /// <summary>Platform-specific input-buffer discard implementation.</summary>
    protected abstract void DiscardInBufferCore();

    /// <summary>Platform-specific output-buffer discard implementation.</summary>
    protected abstract void DiscardOutBufferCore();

    /// <summary>Platform-specific pending-operations cancellation implementation.</summary>
    protected abstract void CancelPendingOperationsCore();

    #endregion

    #region Protected Event Raisers

    /// <summary>Raises the <see cref="DataReceived"/> event.</summary>
    /// <param name="data">The binary data received.</param>
    protected void RaiseDataReceived(byte[] data) =>
        DataReceived?.Invoke(this, new SerialDataReceivedEventArgs(data));

    /// <summary>Raises the <see cref="TextReceived"/> event.</summary>
    /// <param name="text">The text decoded from the received bytes.</param>
    protected void RaiseTextReceived(string text) =>
        TextReceived?.Invoke(this, new SerialTextReceivedEventArgs(text));

    /// <summary>Raises the <see cref="ErrorReceived"/> event.</summary>
    /// <param name="message">Human-readable error description.</param>
    /// <param name="exception">Optional underlying exception.</param>
    protected void RaiseErrorReceived(string message, Exception? exception = null) =>
        ErrorReceived?.Invoke(this, new SerialErrorEventArgs(message, exception));

    /// <summary>Raises the <see cref="SignalChanged"/> event.</summary>
    /// <param name="ctsHolding">Current CTS state.</param>
    /// <param name="dsrHolding">Current DSR state.</param>
    /// <param name="cdHolding">Current CD state.</param>
    protected void RaiseSignalChanged(bool ctsHolding, bool dsrHolding, bool cdHolding) =>
        SignalChanged?.Invoke(this, new SerialSignalChangedEventArgs(ctsHolding, dsrHolding, cdHolding));

    #endregion

    #region Public Interface Methods

    /// <inheritdoc/>
    public void Open()
    {
        SerialConnectionLogging.LogOpenRequested(Logger);
        try
        {
            OpenCore();
            SerialConnectionLogging.LogOpenSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogOpenFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        SerialConnectionLogging.LogOpenAsyncRequested(Logger);
        try
        {
            await OpenCoreAsync(cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogOpenAsyncSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogOpenAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void Close()
    {
        SerialConnectionLogging.LogCloseRequested(Logger);
        try
        {
            CloseCore();
            SerialConnectionLogging.LogCloseSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogCloseFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        SerialConnectionLogging.LogCloseAsyncRequested(Logger);
        try
        {
            await CloseCoreAsync(cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogCloseAsyncSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogCloseAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        SerialConnectionLogging.LogReadRequested(Logger, offset, count);
        try
        {
            var bytesRead = ReadCore(buffer, offset, count);
            SerialConnectionLogging.LogReadSuccess(Logger, bytesRead);
            return bytesRead;
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogReadFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        SerialConnectionLogging.LogReadAsyncRequested(Logger, offset, count);
        try
        {
            var bytesRead = await ReadCoreAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogReadAsyncSuccess(Logger, bytesRead);
            return bytesRead;
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogReadAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public string ReadExistingText()
    {
        SerialConnectionLogging.LogReadExistingTextRequested(Logger);
        try
        {
            var text = ReadExistingCore();
            SerialConnectionLogging.LogReadExistingTextSuccess(Logger, text.Length);
            return text;
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogReadExistingTextFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<string> ReadExistingTextAsync(CancellationToken cancellationToken = default)
    {
        SerialConnectionLogging.LogReadExistingTextAsyncRequested(Logger);
        try
        {
            var text = await ReadExistingCoreAsync(cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogReadExistingTextAsyncSuccess(Logger, text.Length);
            return text;
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogReadExistingTextAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public string ReadLine()
    {
        SerialConnectionLogging.LogReadLineRequested(Logger);
        try
        {
            var line = ReadLineCore();
            SerialConnectionLogging.LogReadLineSuccess(Logger, line.Length);
            return line;
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogReadLineFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<string> ReadLineAsync(CancellationToken cancellationToken = default)
    {
        SerialConnectionLogging.LogReadLineAsyncRequested(Logger);
        try
        {
            var line = await ReadLineCoreAsync(cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogReadLineAsyncSuccess(Logger, line.Length);
            return line;
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogReadLineAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void Write(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        SerialConnectionLogging.LogWriteRequested(Logger, count);
        try
        {
            WriteCore(buffer, offset, count);
            SerialConnectionLogging.LogWriteSuccess(Logger, count);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogWriteFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        SerialConnectionLogging.LogWriteAsyncRequested(Logger, count);
        try
        {
            await WriteCoreAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogWriteAsyncSuccess(Logger, count);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogWriteAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void WriteText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        SerialConnectionLogging.LogWriteTextRequested(Logger, text.Length);
        try
        {
            WriteTextCore(text);
            SerialConnectionLogging.LogWriteTextSuccess(Logger, text.Length);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogWriteTextFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task WriteTextAsync(string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        SerialConnectionLogging.LogWriteTextAsyncRequested(Logger, text.Length);
        try
        {
            await WriteTextCoreAsync(text, cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogWriteTextAsyncSuccess(Logger, text.Length);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogWriteTextAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void WriteLine(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        SerialConnectionLogging.LogWriteLineRequested(Logger, text.Length);
        try
        {
            WriteLineCore(text);
            SerialConnectionLogging.LogWriteLineSuccess(Logger, text.Length);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogWriteLineFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task WriteLineAsync(string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        SerialConnectionLogging.LogWriteLineAsyncRequested(Logger, text.Length);
        try
        {
            await WriteLineCoreAsync(text, cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogWriteLineAsyncSuccess(Logger, text.Length);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogWriteLineAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void Flush()
    {
        SerialConnectionLogging.LogFlushRequested(Logger);
        try
        {
            FlushCore();
            SerialConnectionLogging.LogFlushSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogFlushFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        SerialConnectionLogging.LogFlushAsyncRequested(Logger);
        try
        {
            await FlushCoreAsync(cancellationToken).ConfigureAwait(false);
            SerialConnectionLogging.LogFlushAsyncSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogFlushAsyncFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void DiscardInBuffer()
    {
        SerialConnectionLogging.LogDiscardInBufferRequested(Logger);
        try
        {
            DiscardInBufferCore();
            SerialConnectionLogging.LogDiscardInBufferSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogDiscardInBufferFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void DiscardOutBuffer()
    {
        SerialConnectionLogging.LogDiscardOutBufferRequested(Logger);
        try
        {
            DiscardOutBufferCore();
            SerialConnectionLogging.LogDiscardOutBufferSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogDiscardOutBufferFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public void CancelPendingOperations()
    {
        SerialConnectionLogging.LogCancelPendingOperationsRequested(Logger);
        try
        {
            CancelPendingOperationsCore();
            SerialConnectionLogging.LogCancelPendingOperationsSuccess(Logger);
        }
        catch (Exception ex)
        {
            SerialConnectionLogging.LogCancelPendingOperationsFailed(Logger, ex);
            throw;
        }
    }

    #endregion
}
