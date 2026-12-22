// -----------------------------------------------------------------------------
// File:        SeplosBmsMasterTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for Seplos v2 telemetry and alarm decoding.
// Created:     2026-11-22
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Protocol;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.BMS.Seplos.Tests;

/// <summary>Tests Seplos v2 master responses.</summary>
[TestFixture]
public sealed class SeplosBmsMasterTests
{
    /// <summary>Verifies telemetry and alarm measurements are decoded from their documented fields.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadSnapshotAsync_ValidFrames_DecodesMeasurementsAndAlarms()
    {
        byte[] telemetry =
        [
            0, 1, 2, 0x0C, 0xE4, 0x0C, 0xB2,
            1, 0x0B, 0xA5,
            0xFF, 0x9C, 0x14, 0x00, 0x03, 0xE8,
            10, 0, 0, 0x03, 0x20, 0x27, 0x10, 0, 42, 0x03, 0x84,
        ];
        byte[] alarms = [0, 1, 2, 0, 0, 1, 0, 0, 0, 20, 0, 0x03, 0, 0, 0x22,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        var transport = Substitute.For<IBmsTransport>();
        _ = transport.Protocol.Returns(BmsProtocol.Seplos);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var (_, command, _) = SeplosProtocol.UnwrapRequest(call.ArgAt<byte[]>(0));
                var payload = command == SeplosProtocol.Cid2GetTelemetry ? telemetry : alarms;
                return Task.FromResult(SeplosProtocol.BuildRequest(1, SeplosProtocol.Cid1Read, 0, payload));
            });
        using var master = new SeplosBmsMaster(transport);

        var snapshot = await master.ReadSnapshotAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.CellVoltagesV, Has.Count.EqualTo(2));
            Assert.That(snapshot.CellVoltagesV[0], Is.EqualTo(3.3f).Within(0.001f));
            Assert.That(snapshot.CellVoltagesV[1], Is.EqualTo(3.25f).Within(0.001f));
            Assert.That(snapshot.TemperaturesC[0], Is.EqualTo(25f).Within(0.1f));
            Assert.That(snapshot.PackCurrentA, Is.EqualTo(-1f));
            Assert.That(snapshot.PackVoltageV, Is.EqualTo(51.2f).Within(0.001f));
            Assert.That(snapshot.RemainingCapacityAh, Is.EqualTo(10f));
            Assert.That(snapshot.TotalCapacityAh, Is.EqualTo(100f));
            Assert.That(snapshot.StateOfCharge, Is.EqualTo(0.8f));
            Assert.That(snapshot.StateOfHealth, Is.EqualTo(0.9f));
            Assert.That(snapshot.CycleCount, Is.EqualTo(42));
            Assert.That(snapshot.Alarms, Is.EqualTo(BmsAlarmFlags.CellOverVoltage));
            Assert.That(snapshot.Protections, Is.EqualTo(
                BmsProtectionFlags.CellOverVoltageProtection |
                BmsProtectionFlags.ChargeOverCurrentProtection |
                BmsProtectionFlags.ShortCircuitProtection));
        });
    }

    /// <summary>Verifies unsupported control commands are not silently accepted.</summary>
    [Test]
    public void SetMosfetStateAsync_Unsupported_Throws()
    {
        var transport = Substitute.For<IBmsTransport>();
        using var master = new SeplosBmsMaster(transport);
        Assert.That(() => master.SetMosfetStateAsync(BmsMosfetState.BothOn), Throws.TypeOf<NotSupportedException>());
    }

    /// <summary>Verifies that incomplete telemetry is rejected rather than returned as valid measurements.</summary>
    [Test]
    public void ReadCellVoltagesAsync_TruncatedTelemetry_ThrowsBmsException()
    {
        var transport = Substitute.For<IBmsTransport>();
        var response = SeplosProtocol.BuildRequest(1, SeplosProtocol.Cid1Read, 0, [0, 1, 2, 0x0C]);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(response);
        using var master = new SeplosBmsMaster(transport);

        Assert.That(async () => await master.ReadCellVoltagesAsync(), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that a response for another battery group is rejected.</summary>
    [Test]
    public void ReadCellVoltagesAsync_WrongGroup_ThrowsBmsException()
    {
        var transport = Substitute.For<IBmsTransport>();
        var response = SeplosProtocol.BuildRequest(1, SeplosProtocol.Cid1Read, 0, [0, 2, 0, 0]);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(response);
        using var master = new SeplosBmsMaster(transport);

        Assert.That(async () => await master.ReadCellVoltagesAsync(), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that incomplete alarm sections cannot be interpreted as safe.</summary>
    [Test]
    public void ReadAlarmsAsync_TruncatedCustomWarnings_ThrowsBmsException()
    {
        var transport = Substitute.For<IBmsTransport>();
        var response = SeplosProtocol.BuildRequest(1, SeplosProtocol.Cid1Read, 0,
            [0, 1, 0, 0, 0, 0, 20, 0, 0, 0, 0, 0]);
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(response);
        using var master = new SeplosBmsMaster(transport);

        Assert.That(async () => await master.ReadAlarmsAsync(), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that missing state-of-health data is not reported as a healthy battery.</summary>
    [Test]
    public void ReadSnapshotAsync_TruncatedHealthMeasurement_ThrowsBmsException()
    {
        var transport = Substitute.For<IBmsTransport>();
        byte[] telemetry = [0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0, 0, 0];
        byte[] alarms = [0, 1, 0, 0, 0, 0, 5, 0, 0, 0, 0, 0];
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var (_, command, _) = SeplosProtocol.UnwrapRequest(call.ArgAt<byte[]>(0));
                var payload = command == SeplosProtocol.Cid2GetTelemetry ? telemetry : alarms;
                return Task.FromResult(SeplosProtocol.BuildRequest(1, SeplosProtocol.Cid1Read, 0, payload));
            });
        using var master = new SeplosBmsMaster(transport);

        Assert.That(async () => await master.ReadSnapshotAsync(), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that a slave answers a valid ASCII request using the listener transport.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ListenAsync_ValidTelemetryRequest_SendsAsciiResponse()
    {
        var transport = Substitute.For<IBmsTransport, IBmsListenerTransport>();
        _ = transport.IsConnected.Returns(true);
        var listener = (IBmsListenerTransport)transport;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var request = SeplosProtocol.BuildRequest(1, SeplosProtocol.Cid1Read, 0x42, [1]);
        _ = listener.ReceiveAsync(Arg.Any<CancellationToken>()).Returns(request);
        byte[]? response = null;
        _ = listener.SendAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                response = call.ArgAt<byte[]>(0);
                cancellation.Cancel();
                return Task.CompletedTask;
            });
        using var slave = new SeplosBmsSlave(transport, new BmsSnapshot
        {
            PackVoltageV = 51.2f,
            CellVoltagesV = [3.3f],
            StateOfHealth = 0.9f,
        });

        await slave.ListenAsync(cancellation.Token);

        Assert.That(response, Is.Not.Null);
        var payload = SeplosProtocol.UnwrapResponse(response, 0x42, 1);
        Assert.That(payload[1], Is.EqualTo(1));
        Assert.That(payload[2], Is.EqualTo(1));
        Assert.That(SeplosProtocol.ReadCellVoltage(payload[3], payload[4]), Is.EqualTo(3.3f).Within(0.001f));
        Assert.That(SeplosProtocol.ReadSoc(payload[21], payload[22]), Is.EqualTo(0.9f));
    }
}
