// -----------------------------------------------------------------------------
// File:        ModbusPduEncoderTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for ModbusPduEncoder — request building.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Protocol;
using NUnit.Framework;

namespace Chishiki.Modbus.Protocol.Tests;

/// <summary>Tests for <see cref="ModbusPduEncoder"/>.</summary>
[TestFixture]
public sealed class ModbusPduEncoderTests
{
    /// <summary>Verifies the expected behavior for the “Read Coils Builds Correct Five Byte Request” scenario.</summary>
    [Test]
    public void ReadCoilsBuildsCorrectFiveByteRequest()
    {
        var pdu = ModbusPduEncoder.ReadCoils(startAddress: 0x00A0, count: 0x001C);

        // FC01, addr-hi, addr-lo, cnt-hi, cnt-lo
        Assert.That(pdu, Is.EqualTo(new byte[] { 0x01, 0x00, 0xA0, 0x00, 0x1C }));
    }

    /// <summary>Verifies the expected behavior for the “Read Holding Registers Builds Correct Request” scenario.</summary>
    [Test]
    public void ReadHoldingRegistersBuildsCorrectRequest()
    {
        var pdu = ModbusPduEncoder.ReadHoldingRegisters(0x006B, 3);

        Assert.That(pdu, Is.EqualTo(new byte[] { 0x03, 0x00, 0x6B, 0x00, 0x03 }));
    }

    /// <summary>Verifies the expected behavior for the “Write Single Coil On Produces FF00” scenario.</summary>
    [Test]
    public void WriteSingleCoilOnProducesFF00()
    {
        var pdu = ModbusPduEncoder.WriteSingleCoil(0x00AC, true);

        Assert.That(pdu, Is.EqualTo(new byte[] { 0x05, 0x00, 0xAC, 0xFF, 0x00 }));
    }

    /// <summary>Verifies the expected behavior for the “Write Single Coil Off Produces0000” scenario.</summary>
    [Test]
    public void WriteSingleCoilOffProduces0000()
    {
        var pdu = ModbusPduEncoder.WriteSingleCoil(0x00AC, false);

        Assert.That(pdu, Is.EqualTo(new byte[] { 0x05, 0x00, 0xAC, 0x00, 0x00 }));
    }

    /// <summary>Verifies the expected behavior for the “Write Single Register Builds Correct Request” scenario.</summary>
    [Test]
    public void WriteSingleRegisterBuildsCorrectRequest()
    {
        var pdu = ModbusPduEncoder.WriteSingleRegister(0x0001, 0x0003);

        Assert.That(pdu, Is.EqualTo(new byte[] { 0x06, 0x00, 0x01, 0x00, 0x03 }));
    }

    /// <summary>Verifies the expected behavior for the “Write Multiple Registers Builds Correct Request” scenario.</summary>
    [Test]
    public void WriteMultipleRegistersBuildsCorrectRequest()
    {
        // Spec example: write 2 registers starting at 0x0001 with values 0x000A, 0x0102
        var pdu = ModbusPduEncoder.WriteMultipleRegisters(
            startAddress: 0x0001,
            values: [0x000A, 0x0102]);

        Assert.That(pdu, Is.EqualTo(new byte[]
        {
            0x10,             // FC16
            0x00, 0x01,       // start address
            0x00, 0x02,       // register count
            0x04,             // byte count = 4
            0x00, 0x0A,       // register 0 = 10
            0x01, 0x02        // register 1 = 258
        }));
    }

    /// <summary>Verifies the expected behavior for the “Write Multiple Coils Packs Bits Correctly” scenario.</summary>
    [Test]
    public void WriteMultipleCoilsPacksBitsCorrectly()
    {
        // 10 coils: [1,0,1,1,0,0,1,1,1,0] — spec example
        var pdu = ModbusPduEncoder.WriteMultipleCoils(0x0013, [
            true, false, true, true, false, false, true, true,   // byte 0 = 0xCD
            true, false                                           // byte 1 = 0x01
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(pdu[0], Is.EqualTo(0x0F));        // FC15
            Assert.That(pdu[1], Is.EqualTo(0x00));        // start addr hi
            Assert.That(pdu[2], Is.EqualTo(0x13));        // start addr lo
            Assert.That(pdu[3], Is.EqualTo(0x00));        // count hi
            Assert.That(pdu[4], Is.EqualTo(0x0A));        // count lo = 10
            Assert.That(pdu[5], Is.EqualTo(0x02));        // byte count = 2
            Assert.That(pdu[6], Is.EqualTo(0xCD));        // bits 0-7
            Assert.That(pdu[7], Is.EqualTo(0x01));        // bits 8-9
        });
    }

    /// <summary>Verifies the expected behavior for the “Read Coils Throws For Zero Count” scenario.</summary>
    [Test]
    public void ReadCoilsThrowsForZeroCount() =>
        Assert.That(() => ModbusPduEncoder.ReadCoils(0, 0), Throws.TypeOf<ArgumentOutOfRangeException>());

    /// <summary>Verifies the expected behavior for the “Write Multiple Registers Throws For Empty Values” scenario.</summary>
    [Test]
    public void WriteMultipleRegistersThrowsForEmptyValues() =>
        Assert.That(() => ModbusPduEncoder.WriteMultipleRegisters(0, []), Throws.TypeOf<ArgumentOutOfRangeException>());

    /// <summary>Verifies the expected behavior for the “Write Multiple Registers Throws For Null Values” scenario.</summary>
    [Test]
    public void WriteMultipleRegistersThrowsForNullValues() =>
        Assert.That(() => ModbusPduEncoder.WriteMultipleRegisters(0, null!), Throws.TypeOf<ArgumentNullException>());

    /// <summary>Verifies the expected behavior for the “Mask Write Register Builds Seven Byte Request” scenario.</summary>
    [Test]
    public void MaskWriteRegisterBuildsSevenByteRequest()
    {
        var pdu = ModbusPduEncoder.MaskWriteRegister(0x0004, andMask: 0x00F2, orMask: 0x0025);

        Assert.That(pdu, Is.EqualTo(new byte[] { 0x16, 0x00, 0x04, 0x00, 0xF2, 0x00, 0x25 }));
    }
}
