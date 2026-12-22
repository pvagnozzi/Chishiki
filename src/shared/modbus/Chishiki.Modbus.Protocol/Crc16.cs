// -----------------------------------------------------------------------------
// File:        Crc16.cs
// Author:      Piergiorgio Vagnozzi
// Description: CRC-16/ARC (Modbus RTU) implementation using a 256-entry lookup table.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Protocol;

/// <summary>
/// Computes the CRC-16/ARC checksum used by Modbus RTU.
/// Parameters: poly=0x8005, init=0xFFFF, reflected=true, final XOR=0x0000.
/// </summary>
public static class Crc16
{
    // Pre-computed lookup table for CRC-16/ARC (reflected polynomial 0xA001).
    /// <summary>Stores table for this type's operations.</summary>
    private static readonly ushort[] Table = BuildTable();

    /// <summary>Computes the CRC-16 checksum of the given data.</summary>
    /// <param name="data">Input bytes to checksum.</param>
    /// <returns>16-bit CRC value (little-endian transmission: low byte first).</returns>
    public static ushort Compute(ReadOnlySpan<byte> data)
    {
        var crc = (ushort)0xFFFF;

        foreach (var b in data)
        {
            crc = (ushort)((crc >> 8) ^ Table[(crc ^ b) & 0xFF]);
        }

        return crc;
    }

    /// <summary>
    /// Returns <c>true</c> when the CRC appended at the end of <paramref name="frame"/> is valid.
    /// The last two bytes of <paramref name="frame"/> are treated as the little-endian CRC.
    /// </summary>
    /// <param name="frame">Complete RTU frame including the trailing CRC bytes.</param>
    public static bool IsValid(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 4)
        {
            return false;
        }

        var data = frame[..^2];
        var expected = Compute(data);
        var low = frame[^2];
        var high = frame[^1];
        var actual = (ushort)(low | (high << 8));

        return expected == actual;
    }

    /// <summary>Appends the two CRC bytes (low byte first) to a buffer.</summary>
    /// <param name="buffer">Buffer containing the data; must have at least 2 bytes of free space.</param>
    /// <param name="dataLength">Number of bytes in <paramref name="buffer"/> that are data.</param>
    public static void Append(byte[] buffer, int dataLength)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        if (buffer.Length < dataLength + 2)
        {
            throw new ArgumentException(
                "Buffer is too small to append the CRC bytes.", nameof(buffer));
        }

        var crc = Compute(buffer.AsSpan(0, dataLength));
        buffer[dataLength] = (byte)(crc & 0xFF);      // low byte
        buffer[dataLength + 1] = (byte)(crc >> 8);    // high byte
    }

    /// <summary>Performs the build table operation using the supplied arguments.</summary>
    /// <returns>The operation result as ushort[].</returns>
    private static ushort[] BuildTable()
    {
        const ushort polynomial = 0xA001; // reflected 0x8005
        var table = new ushort[256];

        for (var i = 0; i < 256; i++)
        {
            ushort value = (ushort)i;

            for (var j = 0; j < 8; j++)
            {
                if ((value & 0x0001) != 0)
                {
                    value = (ushort)((value >> 1) ^ polynomial);
                }
                else
                {
                    value >>= 1;
                }
            }

            table[i] = value;
        }

        return table;
    }
}
