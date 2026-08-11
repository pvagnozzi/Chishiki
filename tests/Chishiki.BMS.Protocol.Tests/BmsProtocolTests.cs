// -----------------------------------------------------------------------------
// File:        BmsProtocolTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for BmsChecksum, DalyProtocol, JkProtocol, PylontechProtocol, SeplosProtocol.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Protocol;
using NUnit.Framework;

namespace Chishiki.BMS.Protocol.Tests;

[TestFixture]
public sealed class BmsChecksumTests
{
    [Test]
    public void DalyChecksumOfSingleByte()
    {
        var result = BmsChecksum.Daly([0x42]);
        Assert.That(result, Is.EqualTo((byte)0x42));
    }

    [Test]
    public void DalyChecksumSumsAndWraps()
    {
        // 0xFF + 0x01 = 0x100, low byte = 0x00
        var result = BmsChecksum.Daly([0xFF, 0x01]);
        Assert.That(result, Is.EqualTo((byte)0x00));
    }

    [Test]
    public void VerifyDalyReturnsTrueForValidFrame()
    {
        var data = new byte[] { 0x40, 0x92, 0x08 };
        var chk = BmsChecksum.Daly(data);
        var frame = new byte[] { 0x40, 0x92, 0x08, chk };
        Assert.That(BmsChecksum.VerifyDaly(frame), Is.True);
    }

    [Test]
    public void VerifyDalyReturnsFalseForCorruptedFrame()
    {
        var frame = new byte[] { 0x40, 0x92, 0x08, 0xFF };
        Assert.That(BmsChecksum.VerifyDaly(frame), Is.False);
    }

    [Test]
    public void PylontechChecksumNonZeroForSimpleData()
    {
        var chk = BmsChecksum.Pylontech([0x20, 0x46, 0x42]);
        Assert.That(chk, Is.Not.EqualTo((ushort)0));
    }

    [Test]
    public void PylontechLenIdEncodesLength()
    {
        var lenId = BmsChecksum.PylontechLenId(5);
        Assert.That(lenId & 0x0FFF, Is.EqualTo(5));
    }

    [Test]
    public void Sum32SumsAllBytes()
    {
        var result = BmsChecksum.Sum32([0x01, 0x02, 0x03]);
        Assert.That(result, Is.EqualTo(6u));
    }
}

[TestFixture]
public sealed class DalyProtocolTests
{
    [Test]
    public void BuildRequestHasCorrectStructure()
    {
        var frame = DalyProtocol.BuildRequest(DalyProtocol.CmdReadStatusInfo, DalyProtocol.HostAddress);

        Assert.Multiple(() =>
        {
            Assert.That(frame[0], Is.EqualTo(DalyProtocol.StartByte));
            Assert.That(frame[1], Is.EqualTo(DalyProtocol.HostAddress));
            Assert.That(frame[2], Is.EqualTo(DalyProtocol.CmdReadStatusInfo));
            Assert.That(frame.Length, Is.EqualTo(13)); // 1+1+1+1+8+1
        });
    }

    [Test]
    public void BuildRequestChecksumIsValid()
    {
        var frame = DalyProtocol.BuildRequest(DalyProtocol.CmdReadCellVoltages);
        Assert.That(BmsChecksum.VerifyDaly(frame.AsSpan(1)), Is.True);
    }

    [Test]
    public void UnwrapResponseReturnsPayloadForValidFrame()
    {
        var pdu = new byte[] { 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0x70, 0x80 };
        var frame = new List<byte>
        {
            DalyProtocol.StartByte,
            DalyProtocol.BmsAddress,
            DalyProtocol.CmdReadStatusInfo,
            (byte)pdu.Length,
        };
        frame.AddRange(pdu);
        frame.Add(BmsChecksum.Daly(frame.ToArray().AsSpan(1)));

        var result = DalyProtocol.UnwrapResponse(frame.ToArray(), DalyProtocol.CmdReadStatusInfo);

        Assert.That(result, Is.EqualTo(pdu));
    }

    [Test]
    public void UnwrapResponseThrowsOnBadChecksum()
    {
        var pdu = new byte[8];
        var frame = new byte[] { DalyProtocol.StartByte, DalyProtocol.BmsAddress, DalyProtocol.CmdReadStatusInfo, 8, 0,0,0,0,0,0,0,0, 0xFF };
        Assert.That(() => DalyProtocol.UnwrapResponse(frame, DalyProtocol.CmdReadStatusInfo), Throws.TypeOf<BmsException>());
    }

    [Test]
    [TestCase((byte)0x10, (byte)0x00, 4.096f)]  // 0x1000 = 4096 mV = 4.096 V
    [TestCase((byte)0x0C, (byte)0xC4, 3.268f)]  // 0x0CC4 = 3268 mV
    public void ReadCellVoltageConvertsMillivolts(byte hi, byte lo, float expectedV)
    {
        Assert.That(DalyProtocol.ReadCellVoltage(hi, lo), Is.EqualTo(expectedV).Within(0.001f));
    }

    [Test]
    public void ReadCurrentWithOffset30000IsZeroAmperes()
    {
        // 30000 raw = 0 A
        Assert.That(DalyProtocol.ReadCurrent(0x75, 0x30), Is.EqualTo(0f).Within(0.01f));
    }

    [Test]
    public void ReadSocMapsToFraction()
    {
        // 0x01F4 = 500 → 500/1000 = 0.5 = 50%
        Assert.That(DalyProtocol.ReadSoc(0x01, 0xF4), Is.EqualTo(0.5f).Within(0.001f));
    }
}

[TestFixture]
public sealed class JkProtocolTests
{
    [Test]
    public void BuildRequestHasCorrectHeader()
    {
        var frame = JkProtocol.BuildRequest(JkProtocol.CmdGetBmsInfo);

        Assert.Multiple(() =>
        {
            Assert.That(frame[0], Is.EqualTo(JkProtocol.Header1));
            Assert.That(frame[1], Is.EqualTo(JkProtocol.Header2));
            Assert.That(frame[8], Is.EqualTo(JkProtocol.CmdGetBmsInfo));
        });
    }

    [Test]
    public void BuildRequestHasValidChecksum()
    {
        var frame = JkProtocol.BuildRequest(JkProtocol.CmdGetBmsInfo);
        var endIdx = frame.Length - 5;

        Assert.That(frame[endIdx], Is.EqualTo(JkProtocol.EndByte));

        var expected = BmsChecksum.Sum32(frame.AsSpan(0, endIdx + 1));
        var actual = (uint)(frame[^4] | (frame[^3] << 8) | (frame[^2] << 16) | (frame[^1] << 24));

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void ReadCellVoltageConvertsMillivolts()
    {
        // 0x0CE4 = 3300 mV = 3.300 V
        Assert.That(JkProtocol.ReadCellVoltage(0x0C, 0xE4), Is.EqualTo(3.300f).Within(0.001f));
    }
}

[TestFixture]
public sealed class PylontechProtocolTests
{
    [Test]
    public void BuildRequestHasSoiAndEoi()
    {
        var frame = PylontechProtocol.BuildRequest(0x01, PylontechProtocol.Cid1Battery, PylontechProtocol.Cid2GetAnalogValues);

        Assert.That(frame[0], Is.EqualTo(PylontechProtocol.Soi));
        Assert.That(frame[^1], Is.EqualTo(PylontechProtocol.Eoi));
    }

    [Test]
    public void BuildRequestChecksumIsVerifiable()
    {
        var frame = PylontechProtocol.BuildRequest(0x01, PylontechProtocol.Cid1Battery, PylontechProtocol.Cid2GetAnalogValues);
        var infoLen = ((frame[5] << 8) | frame[6]) & 0x0FFF;
        var chkInput = frame[1..(7 + infoLen)];
        var expected = BmsChecksum.Pylontech(chkInput);
        var actual = (ushort)((frame[^3] << 8) | frame[^2]);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void ReadTemperatureConvertsKelvinToC()
    {
        // 0x0BA5 = 2981 → 2981/10 = 298.1 K → 298.1 - 273.15 = 24.95 °C
        var temp = PylontechProtocol.ReadTemperature(0x0B, 0xA5);
        Assert.That(temp, Is.EqualTo(24.95f).Within(0.1f));
    }
}

[TestFixture]
public sealed class SeplosProtocolTests
{
    [Test]
    public void BuildRequestHasCorrectStructure()
    {
        var frame = SeplosProtocol.BuildRequest(0x00, SeplosProtocol.Cid1Read, SeplosProtocol.Cid2GetTelemetry);

        Assert.That(frame[0], Is.EqualTo(SeplosProtocol.Soi));
        Assert.That(frame[^1], Is.EqualTo(SeplosProtocol.Eoi));
        Assert.That(frame[1], Is.EqualTo(SeplosProtocol.Ver));
        Assert.That(frame[4], Is.EqualTo(SeplosProtocol.Cid2GetTelemetry));
    }

    [Test]
    public void ReadCellVoltageConvertsMillivolts()
    {
        Assert.That(SeplosProtocol.ReadCellVoltage(0x0C, 0xE4), Is.EqualTo(3.300f).Within(0.001f));
    }
}
