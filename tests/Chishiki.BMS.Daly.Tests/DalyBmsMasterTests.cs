// -----------------------------------------------------------------------------
// File:        DalyBmsMasterTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for DalyBmsMaster using a mock IBmsTransport.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Chishiki.BMS.Daly;
using Chishiki.BMS.Protocol;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.BMS.Daly.Tests;

[TestFixture]
public sealed class DalyBmsMasterTests
{
    [Test]
    public void MasterProtocolIsDaly()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: false);
        using var master = new DalyBmsMaster(transport);

        Assert.That(master.Protocol, Is.EqualTo(BmsProtocol.Daly));
    }

    [Test]
    public void MasterIsNotConnectedWhenTransportIsClosed()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: false);
        using var master = new DalyBmsMaster(transport);

        Assert.That(master.IsConnected, Is.False);
    }

    [Test]
    public async Task ConnectAsyncDelegatesToTransport()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: false);
        using var master = new DalyBmsMaster(transport);

        await master.ConnectAsync();

        await transport.Received(1).ConnectAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DisconnectAsyncDelegatesToTransport()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        using var master = new DalyBmsMaster(transport);

        await master.DisconnectAsync();

        await transport.Received(1).DisconnectAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ReadCellVoltagesReturnsParsedValues()
    {
        // Two cells in the only frame triggers the end-of-frames break condition.
        var cellData = new byte[]
        {
            0x0C, 0xE4,  // 3300 mV = 3.300 V
            0x0C, 0xB2,  // 3250 mV = 3.250 V
            0x00, 0x00,  // end-of-cells sentinel
            0x00, 0x00,  // padding to standard 8-byte length
        };
        var responseFrame = BuildDalyResponseFrame(DalyProtocol.CmdReadCellVoltages, cellData);

        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
                 .Returns(responseFrame);

        using var master = new DalyBmsMaster(transport, new BmsOptions { Retries = 0 });

        var voltages = await master.ReadCellVoltagesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(voltages.Count, Is.EqualTo(2));
            Assert.That(voltages[0], Is.EqualTo(3.300f).Within(0.001f));
            Assert.That(voltages[1], Is.EqualTo(3.250f).Within(0.001f));
        });
    }

    [Test]
    public async Task ReadTemperaturesReturnsParsedValues()
    {
        // Temps: 25 °C = raw 65, 30 °C = raw 70 (Daly: raw - 40 = temp)
        var tempData = new byte[]
        {
            0x00, 0x41,  // 65 - 40 = 25 °C
            0x00, 0x46,  // 70 - 40 = 30 °C
        };
        var responseFrame = BuildDalyResponseFrame(DalyProtocol.CmdReadTemperatures, tempData);

        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
                 .Returns(responseFrame);

        using var master = new DalyBmsMaster(transport, new BmsOptions { Retries = 0 });

        var temps = await master.ReadTemperaturesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(temps.Count, Is.EqualTo(2));
            Assert.That(temps[0], Is.EqualTo(25f).Within(0.5f));
            Assert.That(temps[1], Is.EqualTo(30f).Within(0.5f));
        });
    }

    [Test]
    public void FactoryConstructorAcceptsNullLoggerFactory()
    {
        Assert.DoesNotThrow(() => _ = new DalyBmsFactory(NullLoggerFactory.Instance));
        Assert.DoesNotThrow(() => _ = new DalyBmsFactory(null));
    }

    [Test]
    public void FactoryCreateMasterReturnsDalyMaster()
    {
        var factory = new DalyBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Daly, false);

        using var master = factory.CreateMaster(transport);

        Assert.That(master, Is.InstanceOf<DalyBmsMaster>());
    }

    [Test]
    public void FactoryCreateSlaveReturnsDalySlave()
    {
        var factory = new DalyBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Daly, false);

        using var slave = factory.CreateSlave(transport);

        Assert.That(slave, Is.InstanceOf<DalyBmsSlave>());
    }

    [Test]
    public void AddBmsDalyRegistersDalyFactory()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddBmsDaly();

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IBmsFactory>();

        Assert.That(factory, Is.InstanceOf<DalyBmsFactory>());
    }

    [Test]
    public void SlaveDataStoreIsUpdateable()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, false);
        using var slave = new DalyBmsSlave(transport);

        var snapshot = new BmsSnapshot { PackVoltageV = 51.2f, StateOfCharge = 0.8f };
        slave.Data = snapshot;

        Assert.That(slave.Data.PackVoltageV, Is.EqualTo(51.2f));
        Assert.That(slave.Data.StateOfCharge, Is.EqualTo(0.8f));
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static IBmsTransport CreateMockTransport(BmsProtocol protocol, bool isConnected)
    {
        var mock = Substitute.For<IBmsTransport>();
        mock.Protocol.Returns(protocol);
        mock.IsConnected.Returns(isConnected);
        return mock;
    }

    private static byte[] BuildDalyResponseFrame(byte command, byte[] data)
    {
        var frame = new List<byte>
        {
            DalyProtocol.StartByte,
            DalyProtocol.BmsAddress,
            command,
            (byte)data.Length,
        };
        frame.AddRange(data);
        frame.Add(BmsChecksum.Daly(frame.ToArray().AsSpan(1)));
        return [.. frame];
    }
}
