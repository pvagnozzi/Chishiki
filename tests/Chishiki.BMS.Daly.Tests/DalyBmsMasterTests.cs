// -----------------------------------------------------------------------------
// File:        DalyBmsMasterTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for DalyBmsMaster using a mock IBmsTransport.
// Created:     2026-07-14
// Modified:    2026-12-12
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

/// <summary>Contains tests for Daly Bms Master.</summary>
[TestFixture]
public sealed class DalyBmsMasterTests
{
    /// <summary>Verifies the expected behavior for the “Master Protocol Is Daly” scenario.</summary>
    [Test]
    public void MasterProtocolIsDaly()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: false);
        using var master = new DalyBmsMaster(transport);

        Assert.That(master.Protocol, Is.EqualTo(BmsProtocol.Daly));
    }

    /// <summary>Verifies the expected behavior for the “Master Is Not Connected When Transport Is Closed” scenario.</summary>
    [Test]
    public void MasterIsNotConnectedWhenTransportIsClosed()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: false);
        using var master = new DalyBmsMaster(transport);

        Assert.That(master.IsConnected, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Connect Async Delegates To Transport” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ConnectAsyncDelegatesToTransport()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: false);
        using var master = new DalyBmsMaster(transport);

        await master.ConnectAsync();

        await transport.Received(1).ConnectAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the “Disconnect Async Delegates To Transport” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DisconnectAsyncDelegatesToTransport()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        using var master = new DalyBmsMaster(transport);

        await master.DisconnectAsync();

        await transport.Received(1).DisconnectAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the “Read Cell Voltages Returns Parsed Values” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadCellVoltagesReturnsParsedValues()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<byte[]>(0)[2] switch
            {
                0x94 => BuildDalyResponseFrame(0x94, [4, 0, 0, 0, 0, 0, 0, 0]),
                0x95 => [.. BuildDalyResponseFrame(0x95, [1, 0x0C, 0xE4, 0x0C, 0xB2, 0x0C, 0x80, 0]),
                    .. BuildDalyResponseFrame(0x95, [2, 0x0C, 0x1C, 0, 0, 0, 0, 0])],
                _ => throw new AssertionException("Unexpected Daly command."),
            });

        using var master = new DalyBmsMaster(transport, new BmsOptions { Retries = 0 });

        var voltages = await master.ReadCellVoltagesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(voltages.Count, Is.EqualTo(4));
            Assert.That(voltages[0], Is.EqualTo(3.300f).Within(0.001f));
            Assert.That(voltages[1], Is.EqualTo(3.250f).Within(0.001f));
            Assert.That(voltages[2], Is.EqualTo(3.200f).Within(0.001f));
            Assert.That(voltages[3], Is.EqualTo(3.100f).Within(0.001f));
        });
        await transport.Received(1).ExchangeAsync(
            Arg.Is<byte[]>(bytes => bytes.SequenceEqual(DalyProtocol.BuildRequest(0x95, 0x40))),
            Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the “Read Temperatures Returns Parsed Values” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadTemperaturesReturnsParsedValues()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<byte[]>(0)[2] switch
            {
                0x94 => BuildDalyResponseFrame(0x94, [1, 8, 0, 0, 0, 0, 0, 0]),
                0x96 => [.. BuildDalyResponseFrame(0x96, [0, 65, 70, 0, 40, 41, 42, 43]),
                    .. BuildDalyResponseFrame(0x96, [1, 44, 0, 0, 0, 0, 0, 0])],
                _ => throw new AssertionException("Unexpected Daly command."),
            });

        using var master = new DalyBmsMaster(transport, new BmsOptions { Retries = 0 });

        var temps = await master.ReadTemperaturesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(temps.Count, Is.EqualTo(8));
            Assert.That(temps[0], Is.EqualTo(25f).Within(0.5f));
            Assert.That(temps[1], Is.EqualTo(30f).Within(0.5f));
            Assert.That(temps[2], Is.EqualTo(-40f));
            Assert.That(temps[7], Is.EqualTo(4f));
        });
    }

    /// <summary>Verifies missing or out-of-sequence measurement frames cannot produce partial readings.</summary>
    /// <param name="outOfSequence">Whether to return an incorrect second frame number.</param>
    [TestCase(false)]
    [TestCase(true)]
    public void ReadCellVoltagesAsync_IncompleteOrOutOfSequence_Throws(bool outOfSequence)
    {
        var first = BuildDalyResponseFrame(0x95, [0, 0x0C, 0xE4, 0x0C, 0xB2, 0x0C, 0x80, 0]);
        var second = BuildDalyResponseFrame(0x95, [2, 0x0C, 0x1C, 0, 0, 0, 0, 0]);
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<byte[]>(0)[2] == 0x94
                ? BuildDalyResponseFrame(0x94, [4, 0, 0, 0, 0, 0, 0, 0])
                : outOfSequence ? [.. first, .. second] : first);
        using var master = new DalyBmsMaster(transport);

        Assert.That(async () => await master.ReadCellVoltagesAsync(), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies a corrupt frame rejects the complete multi-frame reading.</summary>
    [Test]
    public void ReadCellVoltagesAsync_InvalidChecksum_Throws()
    {
        var first = BuildDalyResponseFrame(0x95, [0, 0x0C, 0xE4, 0x0C, 0xB2, 0x0C, 0x80, 0]);
        var second = BuildDalyResponseFrame(0x95, [1, 0x0C, 0x1C, 0, 0, 0, 0, 0]);
        second[^1] ^= 1;
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<byte[]>(0)[2] == 0x94
                ? BuildDalyResponseFrame(0x94, [4, 0, 0, 0, 0, 0, 0, 0])
                : [.. first, .. second]);
        using var master = new DalyBmsMaster(transport);

        Assert.That(async () => await master.ReadCellVoltagesAsync(), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies invalid cell and sensor counts are rejected before requesting measurements.</summary>
    /// <param name="temperatures">Whether to test the sensor count instead of the cell count.</param>
    /// <param name="count">The invalid count returned by the BMS.</param>
    [TestCase(false, 0)]
    [TestCase(false, 49)]
    [TestCase(true, 22)]
    public void ReadMeasurements_InvalidCount_ThrowsWithoutRequestingData(bool temperatures, byte count)
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        byte[] status = temperatures ? [1, count, 0, 0, 0, 0, 0, 0] : [count, 1, 0, 0, 0, 0, 0, 0];
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(BuildDalyResponseFrame(0x94, status));
        using var master = new DalyBmsMaster(transport);

        Assert.That(async () => temperatures
            ? await master.ReadTemperaturesAsync()
            : await master.ReadCellVoltagesAsync(), Throws.TypeOf<BmsException>());
        Assert.That(transport.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IBmsTransport.ExchangeAsync)),
            Is.EqualTo(1));
    }

    /// <summary>Verifies zero temperature sensors return an empty reading without a measurement request.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadTemperaturesAsync_NoSensors_ReturnsEmpty()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(BuildDalyResponseFrame(0x94, [1, 0, 0, 0, 0, 0, 0, 0]));
        using var master = new DalyBmsMaster(transport);

        var temperatures = await master.ReadTemperaturesAsync();

        Assert.That(temperatures, Is.Empty);
        Assert.That(transport.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IBmsTransport.ExchangeAsync)),
            Is.EqualTo(1));
    }

    /// <summary>Verifies pack, MOSFET and capacity fields use their documented commands and offsets.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadSnapshotAsync_DocumentedFrames_DecodesMeasurements()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<byte[]>(0)[2] switch
            {
                0x90 => BuildDalyResponseFrame(0x90, [0x02, 0, 0, 0, 0x75, 0x3A, 0x03, 0xE8]),
                0x94 => BuildDalyResponseFrame(0x94, [1, 1, 0, 0, 0, 0, 0, 0]),
                0x95 => BuildDalyResponseFrame(0x95, [0, 0x0C, 0xE4, 0, 0, 0, 0, 0]),
                0x96 => BuildDalyResponseFrame(0x96, [0, 65, 0, 0, 0, 0, 0, 0]),
                0x98 => BuildDalyResponseFrame(0x98, [0, 0, 0, 0, 0, 0, 0, 0]),
                0x93 => BuildDalyResponseFrame(0x93, [1, 1, 0, 0, 0, 1, 0xE2, 0x40]),
                _ => throw new AssertionException("Unexpected Daly command."),
            });
        using var master = new DalyBmsMaster(transport);

        var snapshot = await master.ReadSnapshotAsync();
        float[] expectedVoltages = [3.3f];
        float[] expectedTemperatures = [25f];

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.PackVoltageV, Is.EqualTo(51.2f).Within(0.001f));
            Assert.That(snapshot.PackCurrentA, Is.EqualTo(1f));
            Assert.That(snapshot.StateOfCharge, Is.EqualTo(1f));
            Assert.That(snapshot.RemainingCapacityAh, Is.EqualTo(123.456f).Within(0.001f));
            Assert.That(snapshot.ChargeMosfetOn, Is.True);
            Assert.That(snapshot.DischargeMosfetOn, Is.False);
            Assert.That(snapshot.CellVoltagesV, Is.EqualTo(expectedVoltages).Within(0.001f));
            Assert.That(snapshot.TemperaturesC, Is.EqualTo(expectedTemperatures));
        });
    }

    /// <summary>Verifies the documented alarm byte positions and host request address.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadAlarmsAsync_ValidDalyFrame_DecodesWarningAndProtectionLevels()
    {
        byte[] response = [0xA5, 0x01, 0x98, 0x08, 0x81, 0x42, 0x49, 0x01, 0x01, 0x40, 0, 0, 0x94];
        byte[] request = [0xA5, 0x40, 0x98, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0x85];
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(response);
        using var master = new DalyBmsMaster(transport);

        var (alarms, protections) = await master.ReadAlarmsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(alarms, Is.EqualTo(BmsAlarmFlags.CellOverVoltage |
                BmsAlarmFlags.DischargingUnderTemperature | BmsAlarmFlags.ChargeOverCurrent |
                BmsAlarmFlags.SocLow | BmsAlarmFlags.CellImbalance | BmsAlarmFlags.MosOverTemperature |
                BmsAlarmFlags.CommunicationError));
            Assert.That(protections, Is.EqualTo(BmsProtectionFlags.PackUnderVoltageProtection |
                BmsProtectionFlags.ChargingOverTemperatureProtection |
                BmsProtectionFlags.DischargeOverCurrentProtection));
        });
        await transport.Received(1).ExchangeAsync(
            Arg.Is<byte[]>(bytes => bytes.SequenceEqual(request)), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that missing alarm bytes and unrepresentable faults are rejected.</summary>
    /// <param name="data">The invalid alarm payload.</param>
    [TestCase(new byte[] { 0, 0, 0 })]
    [TestCase(new byte[] { 0, 0, 0, 0, 0, 0, 0x04, 0 })]
    public void ReadAlarmsAsync_InvalidOrUnsupportedFault_Throws(byte[] data)
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(BuildDalyResponseFrame(0x98, data));
        using var master = new DalyBmsMaster(transport);

        Assert.That(async () => await master.ReadAlarmsAsync(), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies the slave's alarm bytes against the documented warning levels.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ListenAsync_AlarmRequest_EncodesDalyAlarmFrame()
    {
        var transport = Substitute.For<IBmsTransport, IBmsListenerTransport>();
        _ = transport.IsConnected.Returns(true);
        var listener = (IBmsListenerTransport)transport;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        byte[] request = [0xA5, 0x40, 0x98, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0x85];
        _ = listener.ReceiveAsync(Arg.Any<CancellationToken>()).Returns(request);
        byte[]? response = null;
        _ = listener.SendAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            response = call.ArgAt<byte[]>(0);
            cancellation.Cancel();
            return Task.CompletedTask;
        });
        using var slave = new DalyBmsSlave(transport, new BmsSnapshot
        {
            Alarms = BmsAlarmFlags.CellOverVoltage | BmsAlarmFlags.DischargingUnderTemperature |
                BmsAlarmFlags.ChargeOverCurrent | BmsAlarmFlags.SocLow | BmsAlarmFlags.CellImbalance,
            Protections = BmsProtectionFlags.PackUnderVoltageProtection |
                BmsProtectionFlags.ChargingOverTemperatureProtection |
                BmsProtectionFlags.DischargeOverCurrentProtection,
        });

        await slave.ListenAsync(cancellation.Token);

        Assert.That(response, Is.EqualTo(new byte[]
            { 0xA5, 0x01, 0x98, 0x08, 0x81, 0x42, 0x49, 0x01, 0, 0, 0, 0, 0x53 }));
    }

    /// <summary>Verifies the slave emits documented status, MOSFET and multi-frame measurements.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ListenAsync_MeasurementRequests_EncodesDocumentedFrames()
    {
        var transport = Substitute.For<IBmsTransport, IBmsListenerTransport>();
        _ = transport.IsConnected.Returns(true);
        var listener = (IBmsListenerTransport)transport;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        _ = listener.ReceiveAsync(Arg.Any<CancellationToken>()).Returns(
            DalyProtocol.BuildRequest(0x94), DalyProtocol.BuildRequest(0x93),
            DalyProtocol.BuildRequest(0x95), DalyProtocol.BuildRequest(0x96));
        var responses = new List<byte[]>();
        _ = listener.SendAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            responses.Add(call.ArgAt<byte[]>(0));
            if (responses.Count == 4)
                cancellation.Cancel();
            return Task.CompletedTask;
        });
        using var slave = new DalyBmsSlave(transport, new BmsSnapshot
        {
            PackCurrentA = -1,
            ChargeMosfetOn = true,
            RemainingCapacityAh = 123.456f,
            CellVoltagesV = [3.3f, 3.25f, 3.2f, 3.1f],
            TemperaturesC = [25, 30, -40, 0, 1, 2, 3, 4],
        });

        await slave.ListenAsync(cancellation.Token);

        Assert.That(responses, Has.Count.EqualTo(4));
        Assert.That(DalyProtocol.UnwrapResponse(responses[0], 0x94),
            Is.EqualTo(new byte[] { 4, 8, 0, 0, 0, 0, 0, 0 }));
        Assert.That(DalyProtocol.UnwrapResponse(responses[1], 0x93),
            Is.EqualTo(new byte[] { 2, 1, 0, 0, 0, 1, 0xE2, 0x40 }));
        Assert.That(responses[2].Length, Is.EqualTo(26));
        Assert.That(DalyProtocol.UnwrapResponse(responses[2].AsSpan(0, 13), 0x95),
            Is.EqualTo(new byte[] { 0, 0x0C, 0xE4, 0x0C, 0xB2, 0x0C, 0x80, 0 }));
        Assert.That(DalyProtocol.UnwrapResponse(responses[2].AsSpan(13, 13), 0x95),
            Is.EqualTo(new byte[] { 1, 0x0C, 0x1C, 0, 0, 0, 0, 0 }));
        Assert.That(responses[3].Length, Is.EqualTo(26));
        Assert.That(DalyProtocol.UnwrapResponse(responses[3].AsSpan(0, 13), 0x96),
            Is.EqualTo(new byte[] { 0, 65, 70, 0, 40, 41, 42, 43 }));
        Assert.That(DalyProtocol.UnwrapResponse(responses[3].AsSpan(13, 13), 0x96),
            Is.EqualTo(new byte[] { 1, 44, 0, 0, 0, 0, 0, 0 }));
    }

    /// <summary>Verifies malformed requests cannot trigger an emulated response.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ListenAsync_InvalidChecksum_IgnoresRequest()
    {
        var transport = Substitute.For<IBmsTransport, IBmsListenerTransport>();
        _ = transport.IsConnected.Returns(true);
        var listener = (IBmsListenerTransport)transport;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        byte[] invalid = [0xA5, 0x40, 0x98, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        byte[] valid = [0xA5, 0x40, 0x98, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0x85];
        _ = listener.ReceiveAsync(Arg.Any<CancellationToken>()).Returns(invalid, valid);
        _ = listener.SendAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            cancellation.Cancel();
            return Task.CompletedTask;
        });
        using var slave = new DalyBmsSlave(transport);

        await slave.ListenAsync(cancellation.Token);

        await listener.Received(2).ReceiveAsync(Arg.Any<CancellationToken>());
        await listener.Received(1).SendAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that unverified control commands are never sent to the BMS.</summary>
    [Test]
    public void ControlCommands_Unverified_ThrowWithoutSending()
    {
        var transport = CreateMockTransport(BmsProtocol.Daly, isConnected: true);
        using var master = new DalyBmsMaster(transport);

        Assert.Multiple(() =>
        {
            Assert.That(() => master.SetMosfetStateAsync(BmsMosfetState.BothOn),
                Throws.TypeOf<NotSupportedException>());
            Assert.That(() => master.SetBalancingAsync(true), Throws.TypeOf<NotSupportedException>());
            Assert.That(transport.ReceivedCalls(), Is.Empty);
        });
    }

    /// <summary>Verifies the expected behavior for the “Factory Constructor Accepts Null Logger Factory” scenario.</summary>
    [Test]
    public void FactoryConstructorAcceptsNullLoggerFactory()
    {
        Assert.DoesNotThrow(() => _ = new DalyBmsFactory(NullLoggerFactory.Instance));
        Assert.DoesNotThrow(() => _ = new DalyBmsFactory(null));
    }

    /// <summary>Verifies the expected behavior for the “Factory Create Master Returns Daly Master” scenario.</summary>
    [Test]
    public void FactoryCreateMasterReturnsDalyMaster()
    {
        var factory = new DalyBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Daly, false);

        using var master = factory.CreateMaster(transport);

        Assert.That(master, Is.InstanceOf<DalyBmsMaster>());
    }

    /// <summary>Verifies the expected behavior for the “Factory Create Slave Returns Daly Slave” scenario.</summary>
    [Test]
    public void FactoryCreateSlaveReturnsDalySlave()
    {
        var factory = new DalyBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Daly, false);

        using var slave = factory.CreateSlave(transport);

        Assert.That(slave, Is.InstanceOf<DalyBmsSlave>());
    }

    /// <summary>Verifies the expected behavior for the “Add Bms Daly Registers Daly Factory” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Slave Data Store Is Updateable” scenario.</summary>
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

    /// <summary>Performs the create mock transport operation using the supplied arguments.</summary>
    /// <param name="protocol">The protocol argument.</param>
    /// <param name="isConnected">The is connected argument.</param>
    /// <returns>The operation result as IBmsTransport.</returns>
    private static IBmsTransport CreateMockTransport(BmsProtocol protocol, bool isConnected)
    {
        var mock = Substitute.For<IBmsTransport>();
        mock.Protocol.Returns(protocol);
        mock.IsConnected.Returns(isConnected);
        return mock;
    }

    /// <summary>Performs the build daly response frame operation using the supplied arguments.</summary>
    /// <param name="command">The command argument.</param>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as byte[].</returns>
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
        frame.Add(BmsChecksum.Daly(frame.ToArray()));
        return [.. frame];
    }
}
