// -----------------------------------------------------------------------------
// File:        BmsProtocolTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for BmsChecksum, DalyProtocol, JkProtocol, PylontechProtocol, SeplosProtocol.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text;
using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Protocol;
using NUnit.Framework;

namespace Chishiki.BMS.Protocol.Tests;

/// <summary>Contains tests for Bms Checksum.</summary>
[TestFixture]
public sealed class BmsChecksumTests
{
    /// <summary>Verifies the expected behavior for the “Daly Checksum Of Single Byte” scenario.</summary>
    [Test]
    public void DalyChecksumOfSingleByte()
    {
        var result = BmsChecksum.Daly([0x42]);
        Assert.That(result, Is.EqualTo((byte)0x42));
    }

    /// <summary>Verifies the expected behavior for the “Daly Checksum Sums And Wraps” scenario.</summary>
    [Test]
    public void DalyChecksumSumsAndWraps()
    {
        // 0xFF + 0x01 = 0x100, low byte = 0x00
        var result = BmsChecksum.Daly([0xFF, 0x01]);
        Assert.That(result, Is.EqualTo((byte)0x00));
    }

    /// <summary>Verifies the expected behavior for the “Verify Daly Returns True For Valid Frame” scenario.</summary>
    [Test]
    public void VerifyDalyReturnsTrueForValidFrame()
    {
        var data = new byte[] { 0x40, 0x92, 0x08 };
        var chk = BmsChecksum.Daly(data);
        var frame = new byte[] { 0x40, 0x92, 0x08, chk };
        Assert.That(BmsChecksum.VerifyDaly(frame), Is.True);
    }

    /// <summary>Verifies the expected behavior for the “Verify Daly Returns False For Corrupted Frame” scenario.</summary>
    [Test]
    public void VerifyDalyReturnsFalseForCorruptedFrame()
    {
        var frame = new byte[] { 0x40, 0x92, 0x08, 0xFF };
        Assert.That(BmsChecksum.VerifyDaly(frame), Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Pylontech Checksum Non Zero For Simple Data” scenario.</summary>
    [Test]
    public void PylontechChecksumNonZeroForSimpleData()
    {
        var chk = BmsChecksum.Pylontech([0x20, 0x46, 0x42]);
        Assert.That(chk, Is.Not.EqualTo((ushort)0));
    }

    /// <summary>Verifies the expected behavior for the “Pylontech Len Id Encodes Length” scenario.</summary>
    [Test]
    public void PylontechLenIdEncodesLength()
    {
        var lenId = BmsChecksum.PylontechLenId(5);
        Assert.That(lenId & 0x0FFF, Is.EqualTo(5));
    }

    /// <summary>Verifies that invalid INFO lengths cannot wrap around the length field.</summary>
    /// <param name="length">The invalid INFO length.</param>
    [TestCase(-1)]
    [TestCase(4096)]
    public void PylontechLenId_OutOfRange_Throws(int length)
    {
        Assert.That(() => BmsChecksum.PylontechLenId(length), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>Verifies the expected behavior for the “Sum32 Sums All Bytes” scenario.</summary>
    [Test]
    public void Sum32SumsAllBytes()
    {
        var result = BmsChecksum.Sum32([0x01, 0x02, 0x03]);
        Assert.That(result, Is.EqualTo(6u));
    }
}

/// <summary>Contains tests for Daly Protocol.</summary>
[TestFixture]
public sealed class DalyProtocolTests
{
    /// <summary>Verifies that an oversized request is rejected instead of silently truncated.</summary>
    [Test]
    public void BuildRequest_OversizedPayload_ThrowsArgumentException()
    {
        Assert.That(() => DalyProtocol.BuildRequest(0x90, data: new byte[9]), Throws.TypeOf<ArgumentException>());
    }

    /// <summary>Verifies that an echoed host request is not accepted as a BMS response.</summary>
    [Test]
    public void UnwrapResponse_HostEcho_ThrowsBmsException()
    {
        var frame = DalyProtocol.BuildRequest(0x90);
        Assert.That(() => DalyProtocol.UnwrapResponse(frame, 0x90), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies the expected behavior for the “Build Request Has Correct Structure” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Build Request Checksum Is Valid” scenario.</summary>
    [Test]
    public void BuildRequestChecksumIsValid()
    {
        var frame = DalyProtocol.BuildRequest(DalyProtocol.CmdReadCellVoltages);
        Assert.That(BmsChecksum.VerifyDaly(frame), Is.True);
    }

    /// <summary>Verifies that a Daly request includes the start byte in its checksum.</summary>
    [Test]
    public void BuildRequest_KnownStatusCommand_ProducesWireChecksum()
    {
        var frame = DalyProtocol.BuildRequest(0x90);

        Assert.That(frame, Is.EqualTo(new byte[]
        {
            0xA5, 0x40, 0x90, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0x7D,
        }));
    }

    /// <summary>Verifies that a response with a checksum including the start byte is accepted.</summary>
    [Test]
    public void UnwrapResponse_KnownFrame_ReturnsPayload()
    {
        byte[] frame = [0xA5, 0x01, 0x90, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0x3E];

        Assert.That(DalyProtocol.UnwrapResponse(frame, 0x90), Is.EqualTo(new byte[8]));
    }

    /// <summary>Verifies the expected behavior for the “Unwrap Response Returns Payload For Valid Frame” scenario.</summary>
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
        frame.Add(BmsChecksum.Daly(frame.ToArray()));

        var result = DalyProtocol.UnwrapResponse(frame.ToArray(), DalyProtocol.CmdReadStatusInfo);

        Assert.That(result, Is.EqualTo(pdu));
    }

    /// <summary>Verifies the expected behavior for the “Unwrap Response Throws On Bad Checksum” scenario.</summary>
    [Test]
    public void UnwrapResponseThrowsOnBadChecksum()
    {
        var pdu = new byte[8];
        var frame = new byte[] { DalyProtocol.StartByte, DalyProtocol.BmsAddress, DalyProtocol.CmdReadStatusInfo, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0xFF };
        Assert.That(() => DalyProtocol.UnwrapResponse(frame, DalyProtocol.CmdReadStatusInfo), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that a checksum-valid Daly frame cannot contain undeclared payload bytes.</summary>
    [Test]
    public void UnwrapResponse_ExtraPayload_ThrowsBmsException()
    {
        byte[] frame = [0xA5, 0x01, 0x90, 0x00, 0x01, 0x37];
        Assert.That(() => DalyProtocol.UnwrapResponse(frame, 0x90), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies the expected behavior for the “Read Cell Voltage Converts Millivolts” scenario.</summary>
    /// <param name="lo">The low byte of the raw cell-voltage value.</param>
    /// <param name="hi">The high byte of the raw cell-voltage value.</param>
    /// <param name="expectedV">The expected cell voltage in volts.</param>
    [Test]
    [TestCase((byte)0x10, (byte)0x00, 4.096f)]  // 0x1000 = 4096 mV = 4.096 V
    [TestCase((byte)0x0C, (byte)0xC4, 3.268f)]  // 0x0CC4 = 3268 mV
    public void ReadCellVoltageConvertsMillivolts(byte hi, byte lo, float expectedV)
    {
        Assert.That(DalyProtocol.ReadCellVoltage(hi, lo), Is.EqualTo(expectedV).Within(0.001f));
    }

    /// <summary>Verifies the expected behavior for the “Read Current With Offset30000 Is Zero Amperes” scenario.</summary>
    [Test]
    public void ReadCurrentWithOffset30000IsZeroAmperes()
    {
        // 30000 raw = 0 A
        Assert.That(DalyProtocol.ReadCurrent(0x75, 0x30), Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Verifies the expected behavior for the “Read Soc Maps To Fraction” scenario.</summary>
    [Test]
    public void ReadSocMapsToFraction()
    {
        // 0x01F4 = 500 → 500/1000 = 0.5 = 50%
        Assert.That(DalyProtocol.ReadSoc(0x01, 0xF4), Is.EqualTo(0.5f).Within(0.001f));
    }
}

/// <summary>Contains tests for Jk Protocol.</summary>
[TestFixture]
public sealed class JkProtocolTests
{
    /// <summary>Verifies the expected behavior for the “Build Request Has Correct Header” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Build Request Has Valid Checksum” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Read Cell Voltage Converts Millivolts” scenario.</summary>
    [Test]
    public void ReadCellVoltageConvertsMillivolts()
    {
        // 0x0CE4 = 3300 mV = 3.300 V
        Assert.That(JkProtocol.ReadCellVoltage(0x0C, 0xE4), Is.EqualTo(3.300f).Within(0.001f));
    }
}

/// <summary>Contains tests for Pylontech Protocol.</summary>
[TestFixture]
public sealed class PylontechProtocolTests
{
    /// <summary>Verifies that truncated Pylontech frames fail with a protocol exception.</summary>
    [Test]
    public void UnwrapResponse_TruncatedFrame_ThrowsBmsException()
    {
        byte[] frame = [0x7E, 0x20, 0, 0x46, 0x42, 0, 0xFF, 0, 0, 0x0D];
        Assert.That(() => PylontechProtocol.UnwrapResponse(frame, 0x42), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that a corrupted length checksum is rejected.</summary>
    [Test]
    public void UnwrapResponse_InvalidLengthChecksum_ThrowsBmsException()
    {
        byte[] frame = [0x7E, 0x20, 0, 0x46, 0x42, 0, 1, 0, 0xFF, 0x57, 0x0D];
        Assert.That(() => PylontechProtocol.UnwrapResponse(frame, 0x42), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies the expected behavior for the “Build Request Has Soi And Eoi” scenario.</summary>
    [Test]
    public void BuildRequestHasSoiAndEoi()
    {
        var frame = PylontechProtocol.BuildRequest(0x01, PylontechProtocol.Cid1Battery, PylontechProtocol.Cid2GetAnalogValues);

        Assert.That(frame[0], Is.EqualTo(PylontechProtocol.Soi));
        Assert.That(frame[^1], Is.EqualTo(PylontechProtocol.Eoi));
    }

    /// <summary>Verifies the expected behavior for the “Build Request Checksum Is Verifiable” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Read Temperature Converts Kelvin To C” scenario.</summary>
    [Test]
    public void ReadTemperatureConvertsKelvinToC()
    {
        // 0x0BA5 = 2981 → 2981/10 = 298.1 K → 298.1 - 273.15 = 24.95 °C
        var temp = PylontechProtocol.ReadTemperature(0x0B, 0xA5);
        Assert.That(temp, Is.EqualTo(24.95f).Within(0.1f));
    }
}

/// <summary>Contains tests for Seplos Protocol.</summary>
[TestFixture]
public sealed class SeplosProtocolTests
{
    /// <summary>Verifies that truncated Seplos frames fail with a protocol exception.</summary>
    [Test]
    public void UnwrapResponse_TruncatedFrame_ThrowsBmsException()
    {
        var frame = Encoding.ASCII.GetBytes("~20004600E0020");
        Assert.That(() => SeplosProtocol.UnwrapResponse(frame, 0x42), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that a corrupted length checksum is rejected.</summary>
    [Test]
    public void UnwrapResponse_InvalidLengthChecksum_ThrowsBmsException()
    {
        var frame = Encoding.ASCII.GetBytes("~20004600000201FD2E\r");
        Assert.That(() => SeplosProtocol.UnwrapResponse(frame, 0x42), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies the expected behavior for the “Build Request Has Correct Structure” scenario.</summary>
    [Test]
    public void BuildRequestHasCorrectStructure()
    {
        var frame = SeplosProtocol.BuildRequest(0x00, SeplosProtocol.Cid1Read, SeplosProtocol.Cid2GetTelemetry);

        Assert.That(frame[0], Is.EqualTo(SeplosProtocol.Soi));
        Assert.That(frame[^1], Is.EqualTo(SeplosProtocol.Eoi));
        Assert.That(Encoding.ASCII.GetString(frame), Is.EqualTo("~200046420000FDAE\r"));
    }

    /// <summary>Verifies ASCII framing, length and checksum for a telemetry request.</summary>
    [Test]
    public void BuildRequest_TelemetryGroup_ProducesAsciiFrame()
    {
        var frame = SeplosProtocol.BuildRequest(0, 0x46, 0x42, [1]);
        Assert.That(Encoding.ASCII.GetString(frame), Is.EqualTo("~20004642E00201FD36\r"));
    }

    /// <summary>Verifies that a valid response returns its full decoded INFO payload.</summary>
    [Test]
    public void UnwrapResponse_ValidResponse_ReturnsInfo()
    {
        var frame = Encoding.ASCII.GetBytes("~20004600E00201FD3C\r");
        Assert.That(SeplosProtocol.UnwrapResponse(frame, 0x42), Is.EqualTo(new byte[] { 1 }));
    }

    /// <summary>Verifies that responses from another device are rejected.</summary>
    [Test]
    public void UnwrapResponse_UnexpectedAddress_ThrowsBmsException()
    {
        var frame = Encoding.ASCII.GetBytes("~20004600E00201FD3C\r");
        Assert.That(() => SeplosProtocol.UnwrapResponse(frame, 0x42, 1), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that a negative response status is not interpreted as telemetry.</summary>
    [Test]
    public void UnwrapResponse_ErrorStatus_ThrowsBmsException()
    {
        var frame = SeplosProtocol.BuildRequest(0, 0x46, 1);
        Assert.That(() => SeplosProtocol.UnwrapResponse(frame, 0x42), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that corruption of an otherwise valid ASCII frame is rejected.</summary>
    [Test]
    public void UnwrapResponse_InvalidChecksum_ThrowsBmsException()
    {
        var frame = Encoding.ASCII.GetBytes("~20004600E00201FD3D\r");
        Assert.That(() => SeplosProtocol.UnwrapResponse(frame, 0x42), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies signed Seplos current values.</summary>
    /// <param name="high">The high byte.</param>
    /// <param name="low">The low byte.</param>
    /// <param name="expected">The expected current in amperes.</param>
    [TestCase(0x00, 0x64, 1f)]
    [TestCase(0xFF, 0x9C, -1f)]
    [TestCase(0x00, 0x00, 0f)]
    public void ReadCurrent_SignedValue_DecodesAmperes(byte high, byte low, float expected)
    {
        Assert.That(SeplosProtocol.ReadCurrent(high, low), Is.EqualTo(expected));
    }

    /// <summary>Verifies the expected behavior for the “Read Cell Voltage Converts Millivolts” scenario.</summary>
    [Test]
    public void ReadCellVoltageConvertsMillivolts()
    {
        Assert.That(SeplosProtocol.ReadCellVoltage(0x0C, 0xE4), Is.EqualTo(3.300f).Within(0.001f));
    }
}
