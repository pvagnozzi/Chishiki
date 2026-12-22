// -----------------------------------------------------------------------------
// File:        SerialPortConnectionTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for SerialPortConnection option-mapping and closed-port guard behaviour.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.IO.Ports;
using System.Reflection;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Chishiki.Serial.Common.Tests;

/// <summary>
/// Tests for <see cref="SerialPortConnection"/> configuration helpers and closed-port guard paths.
/// Uses reflection to reach internal members and to construct the abstract class concretely.
/// </summary>
[TestFixture]
public sealed class SerialPortConnectionTests
{
    #region Configuration Mapping

    /// <summary>Verifies the expected behavior for the “Create And Configure Serial Port Maps All Options To System Serial Port” scenario.</summary>
    [Test]
    public void CreateAndConfigureSerialPortMapsAllOptionsToSystemSerialPort()
    {
        var options = new SerialConnectionOptions
        {
            PortName = "COM42",
            BaudRate = 57600,
            DataBits = 7,
            Parity = SerialParity.Even,
            StopBits = SerialStopBits.Two,
            Handshake = SerialHandshake.RequestToSend,
            ReadTimeout = 123,
            WriteTimeout = 456,
            DtrEnable = true,
            RtsEnable = true,
            NewLine = "\r\n",
            TextEncoding = System.Text.Encoding.ASCII,
        };

        using var port = InvokeCreateAndConfigure("COM42", options);

        Assert.Multiple(() =>
        {
            Assert.That(port.PortName, Is.EqualTo("COM42"));
            Assert.That(port.BaudRate, Is.EqualTo(57600));
            Assert.That(port.DataBits, Is.EqualTo(7));
            Assert.That(port.Parity, Is.EqualTo(Parity.Even));
            Assert.That(port.StopBits, Is.EqualTo(StopBits.Two));
            Assert.That(port.Handshake, Is.EqualTo(Handshake.RequestToSend));
            Assert.That(port.ReadTimeout, Is.EqualTo(123));
            Assert.That(port.WriteTimeout, Is.EqualTo(456));
            Assert.That(port.DtrEnable, Is.True);
            Assert.That(port.RtsEnable, Is.True);
            Assert.That(port.NewLine, Is.EqualTo("\r\n"));
            Assert.That(port.Encoding.WebName, Is.EqualTo(System.Text.Encoding.ASCII.WebName));
        });
    }

    /// <summary>Verifies the expected behavior for the “Create And Configure Serial Port Maps Parity Correctly” scenario.</summary>
    /// <param name="expectedParity">The expected platform parity value.</param>
    /// <param name="serialParity">The serial parity setting.</param>
    [Test]
    [TestCase(SerialParity.None, Parity.None)]
    [TestCase(SerialParity.Odd, Parity.Odd)]
    [TestCase(SerialParity.Even, Parity.Even)]
    [TestCase(SerialParity.Mark, Parity.Mark)]
    [TestCase(SerialParity.Space, Parity.Space)]
    public void CreateAndConfigureSerialPortMapsParityCorrectly(
        SerialParity serialParity,
        Parity expectedParity)
    {
        var options = new SerialConnectionOptions { PortName = "COM1", Parity = serialParity };

        using var port = InvokeCreateAndConfigure("COM1", options);

        Assert.That(port.Parity, Is.EqualTo(expectedParity));
    }

    /// <summary>Verifies the expected behavior for the “Create And Configure Serial Port Maps Stop Bits Correctly” scenario.</summary>
    /// <param name="serialStopBits">The serial stop-bit setting.</param>
    /// <param name="expectedStopBits">The expected platform stop-bits value.</param>
    [Test]
    [TestCase(SerialStopBits.One, StopBits.One)]
    [TestCase(SerialStopBits.Two, StopBits.Two)]
    [TestCase(SerialStopBits.OnePointFive, StopBits.OnePointFive)]
    public void CreateAndConfigureSerialPortMapsStopBitsCorrectly(
        SerialStopBits serialStopBits,
        StopBits expectedStopBits)
    {
        var options = new SerialConnectionOptions { PortName = "COM1", StopBits = serialStopBits };

        using var port = InvokeCreateAndConfigure("COM1", options);

        Assert.That(port.StopBits, Is.EqualTo(expectedStopBits));
    }

    /// <summary>Verifies the expected behavior for the “Create And Configure Serial Port Maps Handshake Correctly” scenario.</summary>
    /// <param name="expectedHandshake">The expected platform handshake value.</param>
    /// <param name="serialHandshake">The serial handshake setting.</param>
    [Test]
    [TestCase(SerialHandshake.None, Handshake.None)]
    [TestCase(SerialHandshake.XOnXOff, Handshake.XOnXOff)]
    [TestCase(SerialHandshake.RequestToSend, Handshake.RequestToSend)]
    [TestCase(SerialHandshake.RequestToSendXOnXOff, Handshake.RequestToSendXOnXOff)]
    public void CreateAndConfigureSerialPortMapsHandshakeCorrectly(
        SerialHandshake serialHandshake,
        Handshake expectedHandshake)
    {
        var options = new SerialConnectionOptions { PortName = "COM1", Handshake = serialHandshake };

        using var port = InvokeCreateAndConfigure("COM1", options);

        Assert.That(port.Handshake, Is.EqualTo(expectedHandshake));
    }

    /// <summary>Verifies the expected behavior for the “Create And Configure Serial Port Throws For Unsupported Parity” scenario.</summary>
    [Test]
    public void CreateAndConfigureSerialPortThrowsForUnsupportedParity()
    {
        var options = new SerialConnectionOptions { PortName = "COM1", Parity = (SerialParity)999 };

        Assert.That(
            () => InvokeCreateAndConfigure("COM1", options),
            Throws.TypeOf<TargetInvocationException>()
                  .With.InnerException.TypeOf<ArgumentOutOfRangeException>()
                  .With.InnerException.Property("ParamName").EqualTo("options"));
    }

    /// <summary>Verifies the expected behavior for the “Create And Configure Serial Port Throws For Unsupported Stop Bits” scenario.</summary>
    [Test]
    public void CreateAndConfigureSerialPortThrowsForUnsupportedStopBits()
    {
        var options = new SerialConnectionOptions { PortName = "COM1", StopBits = (SerialStopBits)999 };

        Assert.That(
            () => InvokeCreateAndConfigure("COM1", options),
            Throws.TypeOf<TargetInvocationException>()
                  .With.InnerException.TypeOf<ArgumentOutOfRangeException>()
                  .With.InnerException.Property("ParamName").EqualTo("options"));
    }

    /// <summary>Verifies the expected behavior for the “Create And Configure Serial Port Throws For Unsupported Handshake” scenario.</summary>
    [Test]
    public void CreateAndConfigureSerialPortThrowsForUnsupportedHandshake()
    {
        var options = new SerialConnectionOptions { PortName = "COM1", Handshake = (SerialHandshake)999 };

        Assert.That(
            () => InvokeCreateAndConfigure("COM1", options),
            Throws.TypeOf<TargetInvocationException>()
                  .With.InnerException.TypeOf<ArgumentOutOfRangeException>()
                  .With.InnerException.Property("ParamName").EqualTo("options"));
    }

    #endregion

    #region Constructor Guards

    /// <summary>Verifies the expected behavior for the “Serial Connection Constructor With Null Port Name Throws” scenario.</summary>
    [Test]
    public void SerialConnectionConstructorWithNullPortNameThrows()
    {
        var options = new SerialConnectionOptions { PortName = "COM42" };
        var logger = NullLogger<SerialConnection>.Instance;
        var ctor = GetStubConstructor();

        Assert.That(
            () => ctor.Invoke([null!, options, logger]),
            Throws.TypeOf<TargetInvocationException>()
                  .With.InnerException.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the expected behavior for the “Serial Connection Constructor With Null Options Throws” scenario.</summary>
    [Test]
    public void SerialConnectionConstructorWithNullOptionsThrows()
    {
        var logger = NullLogger<SerialConnection>.Instance;
        var ctor = GetStubConstructor();

        Assert.That(
            () => ctor.Invoke(["COM42", null!, logger]),
            Throws.TypeOf<TargetInvocationException>()
                  .With.InnerException.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the expected behavior for the “Serial Connection Constructor With Null Logger Throws” scenario.</summary>
    [Test]
    public void SerialConnectionConstructorWithNullLoggerThrows()
    {
        var options = new SerialConnectionOptions { PortName = "COM42" };
        var ctor = GetStubConstructor();

        Assert.That(
            () => ctor.Invoke(["COM42", options, null!]),
            Throws.TypeOf<TargetInvocationException>()
                  .With.InnerException.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Closed-Port Guards

    /// <summary>Verifies the expected behavior for the “Closed Connection Null Buffer Throws Before Port Access” scenario.</summary>
    [Test]
    public void ClosedConnectionNullBufferThrowsBeforePortAccess()
    {
        using var conn = CreateStubConnection();

        Assert.Multiple(() =>
        {
            Assert.That(() => conn.Read(null!, 0, 1), Throws.ArgumentNullException);
            Assert.That(() => conn.Write(null!, 0, 1), Throws.ArgumentNullException);
            Assert.That(() => conn.WriteText(null!), Throws.ArgumentNullException);
            Assert.That(() => conn.WriteLine(null!), Throws.ArgumentNullException);
        });
    }

    /// <summary>Verifies the expected behavior for the “Closed Connection Properties Are Consistently False” scenario.</summary>
    [Test]
    public void ClosedConnectionPropertiesAreConsistentlyFalse()
    {
        using var conn = CreateStubConnection();

        Assert.Multiple(() =>
        {
            Assert.That(conn.IsOpen, Is.False);
            Assert.That(conn.DtrEnable, Is.False);
            Assert.That(conn.RtsEnable, Is.False);
            Assert.That(conn.CtsHolding, Is.False);
            Assert.That(conn.DsrHolding, Is.False);
            Assert.That(conn.CdHolding, Is.False);
            Assert.That(conn.BytesToRead, Is.EqualTo(0));
            Assert.That(conn.BytesToWrite, Is.EqualTo(0));
        });
    }

    /// <summary>Verifies the expected behavior for the “Options Property Returns Supplied Options” scenario.</summary>
    [Test]
    public void OptionsPropertyReturnsSuppliedOptions()
    {
        var options = new SerialConnectionOptions { PortName = "COM42", BaudRate = 115200 };
        using var conn = CreateStubConnection(options);

        Assert.That(conn.Options, Is.SameAs(options));
    }

    /// <summary>Verifies the expected behavior for the “Event Raisers Fire Expected Events” scenario.</summary>
    [Test]
    public void EventRaisersFireExpectedEvents()
    {
        using var conn = CreateStubConnection();
        var dataArgs = new List<byte[]>();
        var textArgs = new List<string>();
        var errorArgs = new List<string>();
        var signalArgs = new List<SerialSignalChangedEventArgs>();

        conn.DataReceived += (_, e) => dataArgs.Add(e.Data);
        conn.TextReceived += (_, e) => textArgs.Add(e.Text);
        conn.ErrorReceived += (_, e) => errorArgs.Add(e.Message);
        conn.SignalChanged += (_, e) => signalArgs.Add(e);

        conn.FireData([0x01, 0x02]);
        conn.FireText("hello");
        conn.FireError("err");
        conn.FireSignal(true, false, true);

        Assert.Multiple(() =>
        {
            Assert.That(dataArgs, Has.Count.EqualTo(1));
            Assert.That(dataArgs[0], Is.EqualTo(new byte[] { 0x01, 0x02 }));
            Assert.That(textArgs, Has.Count.EqualTo(1));
            Assert.That(textArgs[0], Is.EqualTo("hello"));
            Assert.That(errorArgs, Has.Count.EqualTo(1));
            Assert.That(errorArgs[0], Is.EqualTo("err"));
            Assert.That(signalArgs, Has.Count.EqualTo(1));
            Assert.That(signalArgs[0].CtsHolding, Is.True);
            Assert.That(signalArgs[0].DsrHolding, Is.False);
            Assert.That(signalArgs[0].CdHolding, Is.True);
        });
    }

    #endregion

    #region Reflection Helpers

    /// <summary>Performs the invoke create and configure operation using the supplied arguments.</summary>
    /// <param name="portName">The port name argument.</param>
    /// <param name="options">The options argument.</param>
    /// <returns>The operation result as SerialPort.</returns>
    private static SerialPort InvokeCreateAndConfigure(string portName, SerialConnectionOptions options)
    {
        var method = typeof(SerialPortConnection).GetMethod(
            "CreateAndConfigureSerialPort",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new InvalidOperationException("CreateAndConfigureSerialPort not found.");

        return (SerialPort)method.Invoke(null, [portName, options])!;
    }

    /// <summary>Performs the get stub constructor operation using the supplied arguments.</summary>
    /// <returns>The operation result as ConstructorInfo.</returns>
    private static ConstructorInfo GetStubConstructor() =>
        typeof(StubSerialConnection).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
            null,
            [typeof(string), typeof(SerialConnectionOptions), typeof(Microsoft.Extensions.Logging.ILogger<SerialConnection>)],
            null)
        ?? throw new InvalidOperationException("StubSerialConnection constructor not found.");

    /// <summary>Performs the create stub connection operation using the supplied arguments.</summary>
    /// <param name="options">The options argument.</param>
    /// <returns>The operation result as StubSerialConnection.</returns>
    private static StubSerialConnection CreateStubConnection(SerialConnectionOptions? options = null)
    {
        options ??= new SerialConnectionOptions { PortName = "COM42" };
        return new StubSerialConnection("COM42", options, NullLogger<SerialConnection>.Instance);
    }

    #endregion

    #region Stub Connection

    /// <summary>Minimal in-memory connection for testing the base-class contract.</summary>
    private sealed class StubSerialConnection(
        string portName,
        SerialConnectionOptions options,
        Microsoft.Extensions.Logging.ILogger<SerialConnection> logger)
        : SerialConnection(portName, options, logger)
    {
        /// <summary>Gets is open.</summary>
        public override bool IsOpen => false;
        /// <summary>Gets or sets dtr enable.</summary>
        public override bool DtrEnable { get => false; set { } }
        /// <summary>Gets or sets rts enable.</summary>
        public override bool RtsEnable { get => false; set { } }
        /// <summary>Gets cts holding.</summary>
        public override bool CtsHolding => false;
        /// <summary>Gets dsr holding.</summary>
        public override bool DsrHolding => false;
        /// <summary>Gets cd holding.</summary>
        public override bool CdHolding => false;
        /// <summary>Gets bytes to read.</summary>
        public override int BytesToRead => 0;
        /// <summary>Gets bytes to write.</summary>
        public override int BytesToWrite => 0;

        /// <summary>Performs the fire data operation using the supplied arguments.</summary>
        /// <param name="data">The data argument.</param>
        public void FireData(byte[] data) => RaiseDataReceived(data);
        /// <summary>Performs the fire text operation using the supplied arguments.</summary>
        /// <param name="text">The text argument.</param>
        public void FireText(string text) => RaiseTextReceived(text);
        /// <summary>Performs the fire error operation using the supplied arguments.</summary>
        /// <param name="msg">The msg argument.</param>
        /// <param name="ex">The ex argument.</param>
        public void FireError(string msg, Exception? ex = null) => RaiseErrorReceived(msg, ex);
        /// <summary>Performs the fire signal operation using the supplied arguments.</summary>
        /// <param name="cts">The cts argument.</param>
        /// <param name="dsr">The dsr argument.</param>
        /// <param name="cd">The cd argument.</param>
        public void FireSignal(bool cts, bool dsr, bool cd) => RaiseSignalChanged(cts, dsr, cd);

        /// <inheritdoc />
        protected override void OpenCore() => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task OpenCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        protected override void CloseCore() { }
        /// <inheritdoc />
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task CloseCoreAsync(CancellationToken ct) => Task.CompletedTask;
        /// <inheritdoc />
        /// <param name="b">The b argument.</param>
        /// <param name="o">The o argument.</param>
        /// <param name="c">The c argument.</param>
        /// <returns>The operation result as int.</returns>
        protected override int ReadCore(byte[] b, int o, int c) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="b">The b argument.</param>
        /// <param name="o">The o argument.</param>
        /// <param name="c">The c argument.</param>
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;int&gt;.</returns>
        protected override Task<int> ReadCoreAsync(byte[] b, int o, int c, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <returns>The operation result as string.</returns>
        protected override string ReadExistingCore() => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;string&gt;.</returns>
        protected override Task<string> ReadExistingCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <returns>The operation result as string.</returns>
        protected override string ReadLineCore() => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;string&gt;.</returns>
        protected override Task<string> ReadLineCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="b">The b argument.</param>
        /// <param name="o">The o argument.</param>
        /// <param name="c">The c argument.</param>
        protected override void WriteCore(byte[] b, int o, int c) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="b">The b argument.</param>
        /// <param name="o">The o argument.</param>
        /// <param name="c">The c argument.</param>
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task WriteCoreAsync(byte[] b, int o, int c, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="t">The t argument.</param>
        protected override void WriteTextCore(string t) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="t">The t argument.</param>
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task WriteTextCoreAsync(string t, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="t">The t argument.</param>
        protected override void WriteLineCore(string t) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="t">The t argument.</param>
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task WriteLineCoreAsync(string t, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        protected override void FlushCore() => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task FlushCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        protected override void DiscardInBufferCore() => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        protected override void DiscardOutBufferCore() => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        protected override void CancelPendingOperationsCore() => throw new InvalidOperationException("Stub port.");
    }

    #endregion
}
