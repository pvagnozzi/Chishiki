// -----------------------------------------------------------------------------
// File:        SerialConnectionFactoryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Deterministic tests for SerialConnectionFactory and SerialPortConnection.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Serial.Common.Tests;

/// <summary>Provides deterministic tests for the abstract <see cref="SerialConnectionFactory"/>.</summary>
[TestFixture]
public sealed class SerialConnectionFactoryTests
{
    /// <summary>Stores logger factory for this type's operations.</summary>
    private ILoggerFactory _loggerFactory = null!;

    /// <summary>Initializes a logger factory for each test.</summary>
    [SetUp]
    public void SetUp()
    {
        _loggerFactory = Substitute.For<ILoggerFactory>();
        _loggerFactory.CreateLogger(Arg.Any<string>()).Returns(NullLogger.Instance);
    }

    /// <summary>Verifies the expected behavior for the “Create Connection Returns Closed Connection With Supplied Options” scenario.</summary>
    [Test]
    public void CreateConnectionReturnsClosedConnectionWithSuppliedOptions()
    {
        var factory = new StubSerialConnectionFactory(_loggerFactory);
        var options = new SerialConnectionOptions
        {
            PortName = "STUB",
            BaudRate = 115200,
            ReadTimeout = 250,
            WriteTimeout = 500
        };

        using var connection = factory.CreateConnection(options.PortName, options);

        Assert.That(connection.Options, Is.SameAs(options));
        Assert.That(connection.IsOpen, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Create Connection With Null Port Name Throws” scenario.</summary>
    [Test]
    public void CreateConnectionWithNullPortNameThrows()
    {
        var factory = new StubSerialConnectionFactory(_loggerFactory);
        var options = new SerialConnectionOptions { PortName = "STUB" };

        Assert.That(() => factory.CreateConnection(null!, options), Throws.InstanceOf<ArgumentException>());
    }

    /// <summary>Verifies the expected behavior for the “Create Connection With Null Options Throws” scenario.</summary>
    [Test]
    public void CreateConnectionWithNullOptionsThrows()
    {
        var factory = new StubSerialConnectionFactory(_loggerFactory);

        Assert.That(() => factory.CreateConnection("STUB", null!), Throws.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the expected behavior for the “Get Available Ports Returns Non Null List” scenario.</summary>
    [Test]
    public void GetAvailablePortsReturnsNonNullList()
    {
        var factory = new StubSerialConnectionFactory(_loggerFactory);

        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
    }

    /// <summary>Verifies the expected behavior for the “Add Serial Common Registers Placeholder Factory” scenario.</summary>
    [Test]
    public void AddSerialCommonRegistersPlaceholderFactory()
    {
        var services = new ServiceCollection();

        services.AddSerialCommon();

        var provider = services.BuildServiceProvider();
        var ex = Assert.Throws<InvalidOperationException>(() =>
            _ = provider.GetRequiredService<ISerialConnectionFactory>());
        Assert.That(ex, Is.Not.Null);
        Assert.That(ex!.Message, Does.Contain("No platform-specific"));
    }

    /// <summary>Verifies the expected behavior for the “Add Serial Common Does Not Throw On Registration” scenario.</summary>
    [Test]
    public void AddSerialCommonDoesNotThrowOnRegistration()
    {
        var services = new ServiceCollection();

        Assert.DoesNotThrow(() => services.AddSerialCommon());
    }

    // ── Stub factory that produces a test-only closed connection ─────────────

    /// <summary>Defines the stub serial connection factory contract and implementation members.</summary>
    /// <param name="loggerFactory">The logger factory argument.</param>
    private sealed class StubSerialConnectionFactory(ILoggerFactory loggerFactory)
        : SerialConnectionFactory(loggerFactory)
    {
        /// <inheritdoc />
        /// <returns>The operation result as IReadOnlyList&lt;string&gt;.</returns>
        public override IReadOnlyList<string> GetAvailablePorts() => ["STUB"];

        /// <inheritdoc />
        /// <param name="portName">The port name argument.</param>
        /// <param name="options">The options argument.</param>
        /// <param name="logger">The logger argument.</param>
        /// <returns>The operation result as ISerialConnection.</returns>
        protected override ISerialConnection CreateConnectionCore(
            string portName,
            SerialConnectionOptions options,
            ILogger<SerialConnection> logger) =>
            new StubSerialConnection(portName, options, logger);
    }

    /// <summary>Defines the stub serial connection contract and implementation members.</summary>
    /// <param name="portName">The port name argument.</param>
    /// <param name="options">The options argument.</param>
    /// <param name="logger">The logger argument.</param>
    private sealed class StubSerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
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
        /// <param name="buffer">The buffer argument.</param>
        /// <param name="offset">The offset argument.</param>
        /// <param name="count">The count argument.</param>
        /// <returns>The operation result as int.</returns>
        protected override int ReadCore(byte[] buffer, int offset, int count) => throw new InvalidOperationException("Stub port.");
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
        /// <param name="buffer">The buffer argument.</param>
        /// <param name="offset">The offset argument.</param>
        /// <param name="count">The count argument.</param>
        protected override void WriteCore(byte[] buffer, int offset, int count) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="b">The b argument.</param>
        /// <param name="o">The o argument.</param>
        /// <param name="c">The c argument.</param>
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task WriteCoreAsync(byte[] b, int o, int c, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="text">The text argument.</param>
        protected override void WriteTextCore(string text) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="text">The text argument.</param>
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task WriteTextCoreAsync(string text, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="text">The text argument.</param>
        protected override void WriteLineCore(string text) => throw new InvalidOperationException("Stub port.");
        /// <inheritdoc />
        /// <param name="text">The text argument.</param>
        /// <param name="ct">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task WriteLineCoreAsync(string text, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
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
}
