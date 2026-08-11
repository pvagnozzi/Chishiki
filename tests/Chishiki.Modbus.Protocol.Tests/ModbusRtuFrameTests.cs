// -----------------------------------------------------------------------------
// File:        ModbusRtuFrameTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for ModbusRtuFrame — RTU framing and unframing.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Protocol;
using NUnit.Framework;

namespace Chishiki.Modbus.Protocol.Tests;

/// <summary>Tests for <see cref="ModbusRtuFrame"/>.</summary>
[TestFixture]
public sealed class ModbusRtuFrameTests
{
    [Test]
    public void BuildProducesBytesPlusCrc()
    {
        // PDU: FC03, addr hi/lo, count hi/lo
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var frame = ModbusRtuFrame.Build(slaveAddress: 0x01, pdu: pdu);

        // Frame length = 1 (addr) + 5 (pdu) + 2 (crc) = 8
        Assert.That(frame.Length, Is.EqualTo(8));
        Assert.That(frame[0], Is.EqualTo((byte)0x01)); // slave address

        // CRC of [01 03 00 00 00 0A] = 0xCDC5 → bytes [C5, CD]
        Assert.That(frame[6], Is.EqualTo((byte)0xC5)); // CRC low
        Assert.That(frame[7], Is.EqualTo((byte)0xCD)); // CRC high
    }

    [Test]
    public void UnwrapResponseExtractsPduAndValidatesCrc()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var frame = ModbusRtuFrame.Build(0x01, pdu);

        var extracted = ModbusRtuFrame.UnwrapResponse(frame, 0x01);

        Assert.That(extracted, Is.EqualTo(pdu));
    }

    [Test]
    public void UnwrapResponseThrowsOnCrcMismatch()
    {
        var frame = ModbusRtuFrame.Build(0x01, [0x03, 0x00, 0x00, 0x00, 0x0A]);
        frame[3] ^= 0xFF; // corrupt a data byte

        Assert.That(
            () => ModbusRtuFrame.UnwrapResponse(frame, 0x01),
            Throws.TypeOf<ModbusException>().With.Message.Contains("CRC"));
    }

    [Test]
    public void UnwrapResponseThrowsOnAddressMismatch()
    {
        var frame = ModbusRtuFrame.Build(0x01, [0x03, 0x00, 0x00, 0x00, 0x0A]);

        Assert.That(
            () => ModbusRtuFrame.UnwrapResponse(frame, 0x02), // different address
            Throws.TypeOf<ModbusException>().With.Message.Contains("0x01").Or.Message.Contains("0x02"));
    }

    [Test]
    public void UnwrapResponseWithZeroExpectedAddressSkipsAddressCheck()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var frame = ModbusRtuFrame.Build(0x05, pdu);

        Assert.That(
            () => ModbusRtuFrame.UnwrapResponse(frame, 0),
            Throws.Nothing);
    }

    [Test]
    public void UnwrapResponseThrowsForFrameTooShort()
    {
        var shortFrame = new byte[] { 0x01, 0x03 };

        Assert.That(
            () => ModbusRtuFrame.UnwrapResponse(shortFrame, 0x01),
            Throws.TypeOf<ModbusException>());
    }

    [Test]
    public void RoundTripBuildAndUnwrapPreservesPdu()
    {
        var originalPdu = new byte[] { 0x06, 0x00, 0x01, 0x00, 0x03 };
        var frame = ModbusRtuFrame.Build(0x01, originalPdu);
        var recoveredPdu = ModbusRtuFrame.UnwrapResponse(frame, 0x01);

        Assert.That(recoveredPdu, Is.EqualTo(originalPdu));
    }
}
