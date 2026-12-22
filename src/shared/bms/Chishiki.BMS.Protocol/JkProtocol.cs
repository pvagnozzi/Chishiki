// -----------------------------------------------------------------------------
// File:        JkProtocol.cs
// Author:      Piergiorgio Vagnozzi
// Description: Frame encoder/decoder for the Jikong (JKBMS) BMS protocol.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;

namespace Chishiki.BMS.Protocol;

/// <summary>
/// Encoder and decoder for the JKBMS (Jikong) binary protocol.
/// Frame layout: <c>[0x4E][0x57][LenHi][LenLo][Terminal(4)][Cmd][Src][Type][Data…][RecNo(4)][0x68][Chk(4)]</c>
/// </summary>
public static class JkProtocol
{
    #region Constants

    /// <summary>First header byte.</summary>
    public const byte Header1 = 0x4E;

    /// <summary>Second header byte.</summary>
    public const byte Header2 = 0x57;

    /// <summary>End-of-frame byte.</summary>
    public const byte EndByte = 0x68;

    /// <summary>FC: Read device information (hardware/software version).</summary>
    public const byte CmdGetDeviceInfo = 0x03;

    /// <summary>FC: Read BMS real-time data (voltages, current, temperatures, alarms).</summary>
    public const byte CmdGetBmsInfo = 0x06;

    /// <summary>FC: Write / set a BMS parameter.</summary>
    public const byte CmdSetValue = 0x02;

    /// <summary>Source identifier: BT/BLE request.</summary>
    public const byte SourceBt = 0x00;

    /// <summary>Source identifier: RS485 / RS232 request.</summary>
    public const byte SourceRs485 = 0x01;

    /// <summary>Total size of the frame header in bytes (2 start + 2 len + 4 terminal + 1 cmd + 1 src + 1 type).</summary>
    public const int HeaderSize = 11;  // 2 start + 2 len + 4 terminal + 1 cmd + 1 src + 1 type
    /// <summary>Stores trailer size for this type's operations.</summary>
    private const int TrailerSize = 9;  // 4 recNo + 1 end + 4 checksum

    #endregion

    #region Frame Building

    /// <summary>Builds a complete JKBMS request frame.</summary>
    /// <param name="command">Command byte.</param>
    /// <param name="data">Payload data (empty for read commands).</param>
    /// <param name="terminalNo">BMS terminal number (0 for broadcast).</param>
    /// <param name="source">Source byte (<see cref="SourceRs485"/> for serial use).</param>
    /// <returns>Complete frame ready to transmit.</returns>
    public static byte[] BuildRequest(
        byte command,
        byte[]? data = null,
        uint terminalNo = 0,
        byte source = SourceRs485)
    {
        data ??= [];
        // Total length field = HeaderSize - 2 (no start bytes) + data + TrailerSize
        var payloadLen = HeaderSize - 2 + data.Length + TrailerSize;
        var frame = new byte[2 + payloadLen];

        frame[0] = Header1;
        frame[1] = Header2;
        frame[2] = (byte)(payloadLen >> 8);
        frame[3] = (byte)(payloadLen & 0xFF);
        frame[4] = (byte)(terminalNo >> 24);
        frame[5] = (byte)(terminalNo >> 16);
        frame[6] = (byte)(terminalNo >> 8);
        frame[7] = (byte)(terminalNo & 0xFF);
        frame[8] = command;
        frame[9] = source;
        frame[10] = 0x00; // transport type

        if (data.Length > 0)
        {
            data.CopyTo(frame.AsSpan(11));
        }

        var trailerStart = 11 + data.Length;
        // Record number = 0 for requests
        frame[trailerStart] = 0x00;
        frame[trailerStart + 1] = 0x00;
        frame[trailerStart + 2] = 0x00;
        frame[trailerStart + 3] = 0x00;
        frame[trailerStart + 4] = EndByte;

        // Checksum = 4-byte little-endian sum of all bytes up to (not including) the checksum bytes
        var chk = BmsChecksum.Sum32(frame.AsSpan(0, trailerStart + 5));
        frame[trailerStart + 5] = (byte)(chk & 0xFF);
        frame[trailerStart + 6] = (byte)(chk >> 8);
        frame[trailerStart + 7] = (byte)(chk >> 16);
        frame[trailerStart + 8] = (byte)(chk >> 24);

        return frame;
    }

    #endregion

    #region Frame Parsing

    /// <summary>
    /// Validates a JKBMS response frame and returns the data payload.
    /// </summary>
    /// <param name="frame">Raw bytes from the BMS.</param>
    /// <param name="expectedCommand">Expected command byte in the response.</param>
    /// <returns>Data payload bytes.</returns>
    /// <exception cref="BmsException">Thrown on header, length, end-byte, or checksum errors.</exception>
    public static byte[] UnwrapResponse(ReadOnlySpan<byte> frame, byte expectedCommand)
    {
        if (frame.Length < HeaderSize + TrailerSize)
        {
            throw new BmsException(BmsProtocol.JK,
                $"JK frame too short ({frame.Length} bytes).");
        }

        if (frame[0] != Header1 || frame[1] != Header2)
        {
            throw new BmsException(BmsProtocol.JK,
                $"JK frame missing header (0x{frame[0]:X2} 0x{frame[1]:X2}).");
        }

        var declaredLen = (frame[2] << 8) | frame[3];
        if (frame.Length != declaredLen + 2)
        {
            throw new BmsException(BmsProtocol.JK,
                $"JK frame length mismatch: declared {declaredLen}, actual {frame.Length - 2}.");
        }

        if (frame[8] != expectedCommand)
        {
            throw new BmsException(BmsProtocol.JK,
                $"JK response command mismatch: expected 0x{expectedCommand:X2}, got 0x{frame[8]:X2}.");
        }

        var endByteIndex = frame.Length - 5;
        if (frame[endByteIndex] != EndByte)
        {
            throw new BmsException(BmsProtocol.JK,
                $"JK frame missing end byte at position {endByteIndex} (got 0x{frame[endByteIndex]:X2}).");
        }

        // Verify checksum
        var expectedChk = BmsChecksum.Sum32(frame[..(endByteIndex + 1)]);
        var actualChk = (uint)(frame[^4] | (frame[^3] << 8) | (frame[^2] << 16) | (frame[^1] << 24));
        if (expectedChk != actualChk)
        {
            throw new BmsException(BmsProtocol.JK,
                $"JK frame checksum mismatch: expected 0x{expectedChk:X8}, got 0x{actualChk:X8}.");
        }

        // Data = bytes 11 .. endByteIndex - 4 (recNo bytes)
        var dataStart = HeaderSize;
        var dataEnd = endByteIndex - 4;
        if (dataEnd <= dataStart)
        {
            return [];
        }

        return frame[dataStart..dataEnd].ToArray();
    }

    #endregion

    #region Value Decoders

    /// <summary>Decodes a JK cell voltage: <c>(hi &lt;&lt; 8 | lo) / 1000f</c> → volts.</summary>
    public static float ReadCellVoltage(byte hi, byte lo) =>
        ((hi << 8) | lo) / 1000f;

    /// <summary>Decodes a JK pack voltage: <c>(b3&lt;&lt;24 | b2&lt;&lt;16 | b1&lt;&lt;8 | b0) / 1000f</c> → volts.</summary>
    public static float ReadPackVoltage(byte b3, byte b2, byte b1, byte b0) =>
        (((uint)b3 << 24) | ((uint)b2 << 16) | ((uint)b1 << 8) | b0) / 1000f;

    /// <summary>Decodes a JK current (signed 32-bit big-endian, unit 10 mA): → amperes.</summary>
    public static float ReadCurrent(byte b3, byte b2, byte b1, byte b0)
    {
        var raw = (int)(((uint)b3 << 24) | ((uint)b2 << 16) | ((uint)b1 << 8) | b0);
        return raw / 100f;
    }

    /// <summary>Decodes a JK temperature: <c>(hi &lt;&lt; 8 | lo) / 10f</c> → °C.</summary>
    public static float ReadTemperature(byte hi, byte lo) =>
        ((hi << 8) | lo) / 10f;

    /// <summary>Decodes JK SOC: raw byte value as percent / 100 → 0.0–1.0.</summary>
    public static float ReadSoc(byte value) => value / 100f;

    #endregion
}
