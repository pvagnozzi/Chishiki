// -----------------------------------------------------------------------------
// File:        UnixSerialPortConnectionTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests Unix serial connection signal polling and type hierarchy.
// Created:     2026-07-16
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Chishiki.Serial.Common.Tests;

/// <summary>
/// Tests for <see cref="UnixSerialPortConnection"/> and its signal-polling lifecycle.
/// </summary>
/// <remarks>
/// Hardware-dependent tests (verifying that <see cref="ISerialConnection.SignalChanged"/>
/// fires when CTS/DSR/CD actually change) are not included here; they require a physical
/// loopback cable and run only in hardware integration suites.
/// </remarks>
[TestFixture]
public sealed class UnixSerialPortConnectionTests
{
    #region Type Hierarchy

    /// <summary>Verifies the expected behavior for the “Unix Serial Port Connection Is Abstract” scenario.</summary>
    [Test]
    public void UnixSerialPortConnectionIsAbstract()
    {
        Assert.That(typeof(UnixSerialPortConnection).IsAbstract, Is.True);
    }

    /// <summary>Verifies the expected behavior for the “Unix Serial Port Connection Inherits From Serial Port Connection” scenario.</summary>
    [Test]
    public void UnixSerialPortConnectionInheritsFromSerialPortConnection()
    {
        Assert.That(
            typeof(UnixSerialPortConnection).BaseType,
            Is.EqualTo(typeof(SerialPortConnection)));
    }

    #endregion

    #region Constructor and Dispose

    /// <summary>Verifies the expected behavior for the “Constructor Does Not Open Port” scenario.</summary>
    [Test]
    public void ConstructorDoesNotOpenPort()
    {
        // Polling must only start when the port is opened, not on construction.
        using var conn = new StubUnixConnection();
        Assert.That(conn.IsOpen, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Dispose Before Open Does Not Throw” scenario.</summary>
    [Test]
    public void DisposeBeforeOpenDoesNotThrow()
    {
        // StopSignalPolling() must be a no-op when _pollCts is null.
        Assert.DoesNotThrow(() =>
        {
            using var conn = new StubUnixConnection();
        });
    }

    /// <summary>Verifies the expected behavior for the “Multiple Dispose Calls Do Not Throw” scenario.</summary>
    [Test]
    public void MultipleDisposeCallsDoNotThrow()
    {
        // Disposable.Dispose() is an explicit interface implementation — cast required.
        var conn = new StubUnixConnection();
        var disposable = (IDisposable)conn;

        disposable.Dispose();
        Assert.DoesNotThrow(disposable.Dispose);
    }

    #endregion

    #region Signal-Polling Lifecycle

    /// <summary>Verifies the expected behavior for the “Signal Changed Is Not Raised Before Open” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task SignalChangedIsNotRaisedBeforeOpen()
    {
        // Baseline: no events should arrive on a connection that was never opened.
        using var conn = new StubUnixConnection();
        var raised = false;
        conn.SignalChanged += (_, _) => raised = true;

        await Task.Delay(150).ConfigureAwait(false);

        Assert.That(raised, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Dispose Stops Polling Without Hanging” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DisposeStopsPollingWithoutHanging()
    {
        // Dispose (including StopSignalPolling) must complete well within a safety window.
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));

        await Task.Run(() =>
        {
            var conn = new StubUnixConnection();
            ((IDisposable)conn).Dispose();
        }, cts.Token).ConfigureAwait(false);

        Assert.That(cts.IsCancellationRequested, Is.False,
            "Dispose hung beyond the 3-second safety timeout.");
    }

    #endregion

    #region Stub

    /// <summary>
    /// Minimal concrete <see cref="UnixSerialPortConnection"/> for unit testing.
    /// Constructs a closed, never-opened serial port using a dummy device path.
    /// The underlying <see cref="System.IO.Ports.SerialPort"/> is not opened so
    /// no real hardware access occurs.
    /// </summary>
    private sealed class StubUnixConnection()
        : UnixSerialPortConnection(
              "/dev/stub0",
              new SerialConnectionOptions { PortName = "/dev/stub0" },
              NullLogger<SerialConnection>.Instance);

    #endregion
}
