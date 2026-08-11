// -----------------------------------------------------------------------------
// File:        SerialConnectionFactoryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Deterministic tests for SerialConnectionFactory and SerialPortConnection.
// Created:     2026-06-10
// Modified:    2026-07-14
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
    private ILoggerFactory _loggerFactory = null!;

    [SetUp]
    public void SetUp()
    {
        _loggerFactory = Substitute.For<ILoggerFactory>();
        _loggerFactory.CreateLogger(Arg.Any<string>()).Returns(NullLogger.Instance);
    }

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

    [Test]
    public void CreateConnectionWithNullPortNameThrows()
    {
        var factory = new StubSerialConnectionFactory(_loggerFactory);
        var options = new SerialConnectionOptions { PortName = "STUB" };

        Assert.That(() => factory.CreateConnection(null!, options), Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    public void CreateConnectionWithNullOptionsThrows()
    {
        var factory = new StubSerialConnectionFactory(_loggerFactory);

        Assert.That(() => factory.CreateConnection("STUB", null!), Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void GetAvailablePortsReturnsNonNullList()
    {
        var factory = new StubSerialConnectionFactory(_loggerFactory);

        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
    }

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

    [Test]
    public void AddSerialCommonDoesNotThrowOnRegistration()
    {
        var services = new ServiceCollection();

        Assert.DoesNotThrow(() => services.AddSerialCommon());
    }

    // ── Stub factory that produces a test-only closed connection ─────────────

    private sealed class StubSerialConnectionFactory(ILoggerFactory loggerFactory)
        : SerialConnectionFactory(loggerFactory)
    {
        public override IReadOnlyList<string> GetAvailablePorts() => ["STUB"];

        protected override ISerialConnection CreateConnectionCore(
            string portName,
            SerialConnectionOptions options,
            ILogger<SerialConnection> logger) =>
            new StubSerialConnection(portName, options, logger);
    }

    private sealed class StubSerialConnection(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger)
        : SerialConnection(portName, options, logger)
    {
        public override bool IsOpen => false;
        public override bool DtrEnable { get => false; set { } }
        public override bool RtsEnable { get => false; set { } }
        public override bool CtsHolding => false;
        public override bool DsrHolding => false;
        public override bool CdHolding => false;
        public override int BytesToRead => 0;
        public override int BytesToWrite => 0;

        protected override void OpenCore() => throw new InvalidOperationException("Stub port.");
        protected override Task OpenCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override void CloseCore() { }
        protected override Task CloseCoreAsync(CancellationToken ct) => Task.CompletedTask;
        protected override int ReadCore(byte[] buffer, int offset, int count) => throw new InvalidOperationException("Stub port.");
        protected override Task<int> ReadCoreAsync(byte[] b, int o, int c, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override string ReadExistingCore() => throw new InvalidOperationException("Stub port.");
        protected override Task<string> ReadExistingCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override string ReadLineCore() => throw new InvalidOperationException("Stub port.");
        protected override Task<string> ReadLineCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override void WriteCore(byte[] buffer, int offset, int count) => throw new InvalidOperationException("Stub port.");
        protected override Task WriteCoreAsync(byte[] b, int o, int c, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override void WriteTextCore(string text) => throw new InvalidOperationException("Stub port.");
        protected override Task WriteTextCoreAsync(string text, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override void WriteLineCore(string text) => throw new InvalidOperationException("Stub port.");
        protected override Task WriteLineCoreAsync(string text, CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override void FlushCore() => throw new InvalidOperationException("Stub port.");
        protected override Task FlushCoreAsync(CancellationToken ct) => throw new InvalidOperationException("Stub port.");
        protected override void DiscardInBufferCore() => throw new InvalidOperationException("Stub port.");
        protected override void DiscardOutBufferCore() => throw new InvalidOperationException("Stub port.");
        protected override void CancelPendingOperationsCore() => throw new InvalidOperationException("Stub port.");
    }
}
