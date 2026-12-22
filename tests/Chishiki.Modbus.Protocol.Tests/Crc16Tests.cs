// -----------------------------------------------------------------------------
// File:        Crc16Tests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for the Modbus RTU CRC-16/ARC implementation.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Protocol;
using NUnit.Framework;

namespace Chishiki.Modbus.Protocol.Tests;

/// <summary>Tests for <see cref="Crc16"/>.</summary>
[TestFixture]
public sealed class Crc16Tests
{
    // Known-good CRC-16/ARC vectors verified against the reference implementation.
    /// <summary>Verifies the expected behavior for the “Compute Known Vectors” scenario.</summary>
    /// <param name="expectedCrc">The expected CRC-16/ARC value.</param>
    /// <param name="data">The bytes for which to calculate the CRC.</param>
    [Test]
    [TestCase(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A }, (ushort)0xCDC5)]
    [TestCase(new byte[] { 0x01, 0x06, 0x00, 0x01, 0x00, 0x03 }, (ushort)0x0B98)]
    [TestCase(new byte[] { 0x01, 0x01, 0x00, 0x00, 0x00, 0x08 }, (ushort)0xCC3D)]
    public void ComputeKnownVectors(byte[] data, ushort expectedCrc)
    {
        var crc = Crc16.Compute(data);

        Assert.That(crc, Is.EqualTo(expectedCrc));
    }

    /// <summary>Verifies the expected behavior for the “Compute Empty Data Returns Initial Value” scenario.</summary>
    [Test]
    public void ComputeEmptyDataReturnsInitialValue()
    {
        // CRC-16/ARC of empty data = 0xFFFF
        var crc = Crc16.Compute(ReadOnlySpan<byte>.Empty);

        Assert.That(crc, Is.EqualTo((ushort)0xFFFF));
    }

    /// <summary>Verifies the expected behavior for the “Is Valid Returns True For Correct Frame” scenario.</summary>
    [Test]
    public void IsValidReturnsTrueForCorrectFrame()
    {
        // Frame [01 03 00 00 00 0A] → CRC=0xCDC5 → bytes lo=0xC5, hi=0xCD
        var frame = new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A, 0xC5, 0xCD };

        Assert.That(Crc16.IsValid(frame), Is.True);
    }

    /// <summary>Verifies the expected behavior for the “Is Valid Returns False For Corrupted Byte” scenario.</summary>
    [Test]
    public void IsValidReturnsFalseForCorruptedByte()
    {
        var frame = new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A, 0xC5, 0xCD };
        frame[2] ^= 0xFF; // corrupt one data byte

        Assert.That(Crc16.IsValid(frame), Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Is Valid Returns False For Frame Too Short” scenario.</summary>
    [Test]
    public void IsValidReturnsFalseForFrameTooShort()
    {
        var frame = new byte[] { 0x01, 0x03 };

        Assert.That(Crc16.IsValid(frame), Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Append Writes Correct Crc Bytes To Buffer” scenario.</summary>
    [Test]
    public void AppendWritesCorrectCrcBytesToBuffer()
    {
        var data = new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A, 0x00, 0x00 };
        Crc16.Append(data, 6);

        Assert.That(data[6], Is.EqualTo((byte)0xC5)); // low byte
        Assert.That(data[7], Is.EqualTo((byte)0xCD)); // high byte
    }

    /// <summary>Verifies the expected behavior for the “Append Throws When Buffer Too Small” scenario.</summary>
    [Test]
    public void AppendThrowsWhenBufferTooSmall()
    {
        var data = new byte[] { 0x01, 0x03 };

        Assert.That(() => Crc16.Append(data, 2), Throws.ArgumentException);
    }

    /// <summary>Verifies the expected behavior for the “Round Trip Build And Validate” scenario.</summary>
    [Test]
    public void RoundTripBuildAndValidate()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var frame = new byte[pdu.Length + 3]; // 1 addr + pdu + 2 CRC
        frame[0] = 0x01;
        Array.Copy(pdu, 0, frame, 1, pdu.Length);
        Crc16.Append(frame, 1 + pdu.Length);

        Assert.That(Crc16.IsValid(frame), Is.True);
    }
}
