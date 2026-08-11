// -----------------------------------------------------------------------------
// File:        ModbusRtuTransportTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for ModbusRtuTransport using mock ISerialConnection.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Protocol;
using Chishiki.Modbus.Serial;
using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Modbus.Serial.Tests;

/// <summary>Tests for <see cref="ModbusRtuTransport"/> using a mock serial connection.</summary>
[TestFixture]
public sealed class ModbusRtuTransportTests
{
    [Test]
    public void TransportModeIsRtu()
    {
        var serial = CreateMockSerial(isOpen: false);
        using var transport = new ModbusRtuTransport(serial);

        Assert.That(transport.Mode, Is.EqualTo(ModbusTransportMode.Rtu));
    }

    [Test]
    public void IsConnectedReflectsSerialIsOpen()
    {
        var closed = CreateMockSerial(isOpen: false);
        var open = CreateMockSerial(isOpen: true);

        using var t1 = new ModbusRtuTransport(closed);
        using var t2 = new ModbusRtuTransport(open);

        Assert.That(t1.IsConnected, Is.False);
        Assert.That(t2.IsConnected, Is.True);
    }

    [Test]
    public async Task ConnectAsyncOpensSerialWhenClosed()
    {
        var serial = CreateMockSerial(isOpen: false);
        using var transport = new ModbusRtuTransport(serial);

        await transport.ConnectAsync();

        await serial.Received(1).OpenAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ConnectAsyncDoesNotReopenWhenAlreadyOpen()
    {
        var serial = CreateMockSerial(isOpen: true);
        using var transport = new ModbusRtuTransport(serial);

        await transport.ConnectAsync();

        await serial.DidNotReceive().OpenAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DisconnectAsyncClosesSerialWhenOpen()
    {
        var serial = CreateMockSerial(isOpen: true);
        using var transport = new ModbusRtuTransport(serial);

        await transport.DisconnectAsync();

        await serial.Received(1).CloseAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public void ConstructorWithNullSerialThrows()
    {
        Assert.That(() => new ModbusRtuTransport(null!), Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void SerialModbusFactoryConstructorAcceptsNullLoggerFactory()
    {
        Assert.DoesNotThrow(() => _ = new SerialModbusFactory(NullLoggerFactory.Instance));
        Assert.DoesNotThrow(() => _ = new SerialModbusFactory(null));
    }

    [Test]
    public void SerialModbusFactoryCreateRtuMasterUsesRtuTransport()
    {
        var factory = new SerialModbusFactory(NullLoggerFactory.Instance);
        var serial = CreateMockSerial(isOpen: false);

        using var master = factory.CreateRtuMaster(serial);

        Assert.That(master.TransportMode, Is.EqualTo(ModbusTransportMode.Rtu));
        Assert.That(master, Is.InstanceOf<IModbusMaster>());
    }

    [Test]
    public void SerialModbusFactoryCreateRtuSlaveReturnsValidSlave()
    {
        var factory = new SerialModbusFactory(NullLoggerFactory.Instance);
        var serial = CreateMockSerial(isOpen: false);

        using var slave = factory.CreateRtuSlave(0x01, serial);

        Assert.That(slave.UnitId, Is.EqualTo((byte)0x01));
        Assert.That(slave.DataStore, Is.Not.Null);
    }

    [Test]
    public void AddModbusSerialRegistersSerialModbusFactory()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddModbusSerial();

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IModbusFactory>();

        Assert.That(factory, Is.InstanceOf<SerialModbusFactory>());
    }

    [Test]
    public void SlaveDataStoreDefaultsAreAllZero()
    {
        var factory = new SerialModbusFactory();
        var store = factory.CreateDefaultDataStore(100);

        Assert.Multiple(() =>
        {
            Assert.That(store.HoldingRegisters.GetValues(0, 10), Is.All.EqualTo((ushort)0));
            Assert.That(store.Coils.GetValues(0, 10), Is.All.EqualTo(false));
        });
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static ISerialConnection CreateMockSerial(bool isOpen)
    {
        var mock = Substitute.For<ISerialConnection>();
        mock.IsOpen.Returns(isOpen);
        mock.Options.Returns(new SerialConnectionOptions { PortName = "TEST" });
        return mock;
    }
}
