// -----------------------------------------------------------------------------
// File:        ModbusRtuFrame.cs
// Author:      Piergiorgio Vagnozzi
// Description: RTU frame composition and parsing (Address + PDU + CRC-16).
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Protocol;

/// <summary>
/// Builds and parses Modbus RTU frames.
/// RTU frame layout: [SlaveAddress(1)] [PDU(n)] [CRC-Low(1)] [CRC-High(1)].
/// </summary>
public static class ModbusRtuFrame
{
    /// <summary>Minimum valid RTU frame length (1 address + 1 FC + 2 CRC = 4 bytes).</summary>
    public const int MinFrameLength = 4;

    /// <summary>
    /// Wraps a PDU into a complete RTU frame by prepending the slave address
    /// and appending the CRC-16 checksum.
    /// </summary>
    /// <param name="slaveAddress">Slave unit identifier (0 for broadcast).</param>
    /// <param name="pdu">PDU bytes starting with the function code.</param>
    /// <returns>Complete RTU frame ready to transmit.</returns>
    public static byte[] Build(byte slaveAddress, ReadOnlySpan<byte> pdu)
    {
        // Frame = [address] + pdu + [crc-low, crc-high]
        var frame = new byte[1 + pdu.Length + 2];
        frame[0] = slaveAddress;
        pdu.CopyTo(frame.AsSpan(1));
        Crc16.Append(frame, 1 + pdu.Length);
        return frame;
    }

    /// <summary>
    /// Validates the CRC, strips the address and CRC bytes, and returns the PDU.
    /// </summary>
    /// <param name="frame">Complete RTU frame as received.</param>
    /// <param name="expectedSlaveAddress">
    /// Expected slave address. Pass <c>0</c> to skip address validation.
    /// </param>
    /// <returns>PDU bytes (starting with function code).</returns>
    /// <exception cref="ModbusException">Thrown on CRC mismatch or address mismatch.</exception>
    public static byte[] UnwrapResponse(ReadOnlySpan<byte> frame, byte expectedSlaveAddress)
    {
        if (frame.Length < MinFrameLength)
        {
            throw new ModbusException($"RTU frame is too short ({frame.Length} bytes; minimum {MinFrameLength}).");
        }

        if (!Crc16.IsValid(frame))
        {
            throw new ModbusException("RTU CRC-16 validation failed — frame is corrupted.");
        }

        if (expectedSlaveAddress != 0 && frame[0] != expectedSlaveAddress)
        {
            throw new ModbusException(
                $"RTU response address 0x{frame[0]:X2} does not match expected 0x{expectedSlaveAddress:X2}.");
        }

        // Return PDU (strip address byte and 2 CRC bytes).
        return frame[1..^2].ToArray();
    }
}
