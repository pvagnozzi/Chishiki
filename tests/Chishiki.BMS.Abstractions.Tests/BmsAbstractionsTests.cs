// -----------------------------------------------------------------------------
// File:        BmsAbstractionsTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for BMS abstractions — options, enums, flags, snapshot.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using NUnit.Framework;

namespace Chishiki.BMS.Abstractions.Tests;

/// <summary>Contains tests for Bms Abstractions.</summary>
[TestFixture]
public sealed class BmsAbstractionsTests
{
    /// <summary>Verifies the expected behavior for the “Bms Options Have Expected Defaults” scenario.</summary>
    [Test]
    public void BmsOptionsHaveExpectedDefaults()
    {
        var opts = new BmsOptions();

        Assert.Multiple(() =>
        {
            Assert.That(opts.ResponseTimeout, Is.EqualTo(TimeSpan.FromSeconds(2)));
            Assert.That(opts.InterFrameDelay, Is.EqualTo(TimeSpan.FromMilliseconds(15)));
            Assert.That(opts.Retries, Is.EqualTo(1));
            Assert.That(opts.RetryDelay, Is.EqualTo(TimeSpan.FromMilliseconds(200)));
            Assert.That(opts.DeviceAddress, Is.EqualTo((byte)1));
        });
    }

    /// <summary>Verifies the expected behavior for the “Bms Exception Preserves Protocol And Message” scenario.</summary>
    [Test]
    public void BmsExceptionPreservesProtocolAndMessage()
    {
        var ex = new BmsException(BmsProtocol.Daly, "checksum failed");

        Assert.That(ex.Protocol, Is.EqualTo(BmsProtocol.Daly));
        Assert.That(ex.Message, Is.EqualTo("checksum failed"));
    }

    /// <summary>Verifies the expected behavior for the “Bms Exception Preserves Inner Exception” scenario.</summary>
    [Test]
    public void BmsExceptionPreservesInnerException()
    {
        var inner = new IOException("timeout");
        var ex = new BmsException(BmsProtocol.Pylontech, "outer", inner);

        Assert.That(ex.InnerException, Is.SameAs(inner));
    }

    /// <summary>Verifies the expected behavior for the “Bms Snapshot Computed Properties Are Derived” scenario.</summary>
    [Test]
    public void BmsSnapshotComputedPropertiesAreDerived()
    {
        var snap = new BmsSnapshot
        {
            PackVoltageV = 51.2f,
            PackCurrentA = 10f,
            CellVoltagesV = [3.200f, 3.250f, 3.180f],
            TemperaturesC = [25f, 28f],
        };

        Assert.Multiple(() =>
        {
            Assert.That(snap.PackPowerW, Is.EqualTo(512f).Within(0.01f));
            Assert.That(snap.CellVoltageMaxV, Is.EqualTo(3.250f).Within(0.001f));
            Assert.That(snap.CellVoltageMinV, Is.EqualTo(3.180f).Within(0.001f));
            Assert.That(snap.CellVoltageDeltaV, Is.EqualTo(0.070f).Within(0.001f));
            Assert.That(snap.TemperatureMaxC, Is.EqualTo(28f).Within(0.01f));
        });
    }

    /// <summary>Verifies the expected behavior for the “Bms Snapshot Empty Cell List Returns Zero” scenario.</summary>
    [Test]
    public void BmsSnapshotEmptyCellListReturnsZero()
    {
        var snap = new BmsSnapshot();

        Assert.Multiple(() =>
        {
            Assert.That(snap.CellVoltageMaxV, Is.EqualTo(0f));
            Assert.That(snap.CellVoltageMinV, Is.EqualTo(0f));
            Assert.That(snap.CellVoltageDeltaV, Is.EqualTo(0f));
            Assert.That(snap.TemperatureMaxC, Is.EqualTo(0f));
        });
    }

    /// <summary>Verifies the expected behavior for the “Bms Alarm Flags Are Flag Enum” scenario.</summary>
    [Test]
    public void BmsAlarmFlagsAreFlagEnum()
    {
        var flags = BmsAlarmFlags.CellOverVoltage | BmsAlarmFlags.ChargingOverTemperature;

        Assert.That(flags.HasFlag(BmsAlarmFlags.CellOverVoltage), Is.True);
        Assert.That(flags.HasFlag(BmsAlarmFlags.ChargingOverTemperature), Is.True);
        Assert.That(flags.HasFlag(BmsAlarmFlags.SocLow), Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Bms Mosfet State Composes Correctly” scenario.</summary>
    [Test]
    public void BmsMosfetStateComposesCorrectly()
    {
        var both = BmsMosfetState.BothOn;

        Assert.That((both & BmsMosfetState.ChargeOn) != 0, Is.True);
        Assert.That((both & BmsMosfetState.DischargeOn) != 0, Is.True);
    }

    /// <summary>Verifies the expected behavior for the “Bms Protocol Enum Has Four Variants” scenario.</summary>
    [Test]
    public void BmsProtocolEnumHasFourVariants()
    {
        var values = Enum.GetValues<BmsProtocol>();

        Assert.That(values, Has.Length.EqualTo(4));
    }

    /// <summary>Verifies the expected behavior for the “Bms Snapshot Is Record” scenario.</summary>
    [Test]
    public void BmsSnapshotIsRecord()
    {
        var a = new BmsSnapshot { PackVoltageV = 48f };
        var b = a with { PackVoltageV = 50f };

        Assert.That(a.PackVoltageV, Is.EqualTo(48f));
        Assert.That(b.PackVoltageV, Is.EqualTo(50f));
    }
}
