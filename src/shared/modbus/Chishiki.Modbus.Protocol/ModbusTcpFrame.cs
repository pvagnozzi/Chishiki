// -----------------------------------------------------------------------------
// File:        ModbusTcpFrame.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus TCP MBAP header composition and parsing.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Protocol;

/// <summary>
/// Builds and parses Modbus TCP Application Data Units (ADU).
/// MBAP Header (6 bytes): Transaction ID (2) | Protocol ID (2, = 0x0000) |
///                        Length (2, = Unit ID + PDU length) | Unit ID (1).
/// </summary>
public static class ModbusTcpFrame
{
    /// <summary>Modbus TCP protocol identifier (always 0x0000).</summary>
    public const ushort ProtocolId = 0x0000;

    /// <summary>MBAP header size in bytes.</summary>
    public const int HeaderSize = 7;

    /// <summary>Minimum valid TCP ADU length (7-byte header + 1-byte function code).</summary>
    public const int MinFrameLength = 8;

    /// <summary>Maximum allowed PDU length according to the Modbus specification (253 bytes).</summary>
    public const int MaxPduLength = 253;

    /// <summary>
    /// Wraps a PDU into a complete Modbus TCP ADU with MBAP header.
    /// </summary>
    /// <param name="transactionId">Transaction ID (echoed by the slave).</param>
    /// <param name="unitId">Modbus unit identifier of the target slave.</param>
    /// <param name="pdu">PDU bytes starting with the function code.</param>
    /// <returns>Complete TCP ADU ready to send.</returns>
    public static byte[] Build(ushort transactionId, byte unitId, ReadOnlySpan<byte> pdu)
    {
        // Length field = Unit ID (1 byte) + PDU length
        ushort length = (ushort)(1 + pdu.Length);

        var adu = new byte[HeaderSize + pdu.Length];
        adu[0] = (byte)(transactionId >> 8);
        adu[1] = (byte)(transactionId & 0xFF);
        adu[2] = (byte)(ProtocolId >> 8);
        adu[3] = (byte)(ProtocolId & 0xFF);
        adu[4] = (byte)(length >> 8);
        adu[5] = (byte)(length & 0xFF);
        adu[6] = unitId;
        pdu.CopyTo(adu.AsSpan(7));

        return adu;
    }

    /// <summary>
    /// Parses the 7-byte MBAP header and returns the PDU length.
    /// </summary>
    /// <param name="header">Exactly 7 header bytes.</param>
    /// <param name="expectedTransactionId">Expected transaction ID (0 to skip check).</param>
    /// <returns>
    /// A tuple of (TransactionId, UnitId, PduLength) — PduLength is the number
    /// of PDU bytes that follow the header.
    /// </returns>
    public static (ushort TransactionId, byte UnitId, ushort PduLength) ParseHeader(
        ReadOnlySpan<byte> header,
        ushort expectedTransactionId)
    {
        if (header.Length < HeaderSize)
        {
            throw new ModbusException($"MBAP header is too short ({header.Length} bytes; expected {HeaderSize}).");
        }

        var transactionId = (ushort)((header[0] << 8) | header[1]);
        var protocolId = (ushort)((header[2] << 8) | header[3]);
        var length = (ushort)((header[4] << 8) | header[5]);
        var unitId = header[6];

        if (protocolId != ProtocolId)
        {
            throw new ModbusException($"Unexpected Modbus TCP protocol ID: 0x{protocolId:X4}.");
        }

        if (expectedTransactionId != 0 && transactionId != expectedTransactionId)
        {
            throw new ModbusException(
                $"TCP response transaction ID 0x{transactionId:X4} does not match expected 0x{expectedTransactionId:X4}.");
        }

        if (length < 2)
        {
            throw new ModbusException($"MBAP length field ({length}) is too small.");
        }

        // PDU length = length - 1 (for the unit ID byte)
        var pduLength = (ushort)(length - 1);

        return (transactionId, unitId, pduLength);
    }
}
