// -----------------------------------------------------------------------------
// File:        BmsChecksum.cs
// Author:      Piergiorgio Vagnozzi
// Description: Checksum algorithms shared across Daly, JK, Pylontech, and Seplos protocols.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Protocol;

/// <summary>
/// Checksum algorithms used by the four supported BMS protocols.
/// All methods accept <see cref="ReadOnlySpan{T}"/> to avoid allocations.
/// </summary>
public static class BmsChecksum
{
    /// <summary>
    /// Daly BMS checksum: 8-bit unsigned sum of all bytes in <paramref name="data"/>.
    /// The result is the low byte only.
    /// </summary>
    public static byte Daly(ReadOnlySpan<byte> data)
    {
        byte sum = 0;
        foreach (var b in data)
        {
            unchecked
            { sum += b; }
        }
        return sum;
    }

    /// <summary>
    /// Verifies a complete Daly frame. The last byte must equal
    /// <see cref="Daly"/> of all preceding bytes.
    /// </summary>
    public static bool VerifyDaly(ReadOnlySpan<byte> frame) =>
        frame.Length >= 2 && frame[^1] == Daly(frame[..^1]);

    /// <summary>
    /// Pylontech / Seplos 16-bit framing checksum:
    /// <c>~(sum(bytes)) + 1</c>, clipped to 16 bits.
    /// </summary>
    public static ushort Pylontech(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        foreach (var b in data)
        {
            sum += b;
        }

        return (ushort)((~sum + 1) & 0xFFFF);
    }

    /// <summary>
    /// LRC checksum (Modbus ASCII-compatible):
    /// <c>0x100 - (sum of bytes &amp; 0xFF)</c>.
    /// </summary>
    public static byte Lrc(ReadOnlySpan<byte> data)
    {
        var sum = 0;
        foreach (var b in data)
        {
            sum += b;
        }
        return (byte)(0x100 - (sum & 0xFF));
    }

    /// <summary>
    /// Simple 32-bit unsigned sum of all bytes — used by JKBMS frame verification.
    /// </summary>
    public static uint Sum32(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        foreach (var b in data)
        {
            sum += b;
        }
        return sum;
    }

    /// <summary>
    /// Encodes the Pylontech LENID field (12-bit data length + 4-bit nibble checksum).
    /// </summary>
    /// <param name="infoLength">Number of bytes in the INFO section.</param>
    /// <returns>16-bit big-endian LENID value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The INFO length cannot be represented in 12 bits.</exception>
    public static ushort PylontechLenId(int infoLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(infoLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(infoLength, 0x0FFF);
        var lenId = infoLength;
        var nibbles = (lenId & 0xF) + ((lenId >> 4) & 0xF) + ((lenId >> 8) & 0xF);
        var lchksum = (~nibbles + 1) & 0xF;
        return (ushort)((lchksum << 12) | lenId);
    }
}
