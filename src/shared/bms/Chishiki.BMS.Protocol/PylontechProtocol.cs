// -----------------------------------------------------------------------------
// File:        PylontechProtocol.cs
// Author:      Piergiorgio Vagnozzi
// Description: Frame encoder/decoder for the Pylontech RS485 BMS protocol (v2.8).
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;

namespace Chishiki.BMS.Protocol;

/// <summary>
/// Encoder and decoder for the Pylontech RS485 battery protocol (PYLON v2.8).
/// Frame: <c>[SOI=0x7E][VER=0x20][ADR][CID1][CID2][LENID_hi][LENID_lo][INFO…][CHKSUM_hi][CHKSUM_lo][EOI=0x0D]</c>
/// </summary>
public static class PylontechProtocol
{
    #region Constants

    /// <summary>Start-of-information byte.</summary>
    public const byte Soi = 0x7E;

    /// <summary>End-of-information byte.</summary>
    public const byte Eoi = 0x0D;

    /// <summary>Protocol version byte.</summary>
    public const byte Ver = 0x20;

    /// <summary>CID1 for battery data requests (Category ID 1 = 0x46).</summary>
    public const byte Cid1Battery = 0x46;

    /// <summary>CID1 for return/response frames.</summary>
    public const byte Cid1Response = 0x46;

    /// <summary>CID2: Get analog (cell voltage, current, temperature, SOC) values.</summary>
    public const byte Cid2GetAnalogValues = 0x42;

    /// <summary>CID2: Get alarm information.</summary>
    public const byte Cid2GetAlarmInfo = 0x44;

    /// <summary>CID2: Get system parameter (charge/discharge limits).</summary>
    public const byte Cid2GetSystemParam = 0x47;

    /// <summary>CID2: Get protocol version.</summary>
    public const byte Cid2GetProtocolVersion = 0x4F;

    /// <summary>CID2: Get manufacturer info.</summary>
    public const byte Cid2GetManufacturerInfo = 0x51;

    /// <summary>RTN code for success (first byte of INFO in response).</summary>
    public const byte RtnOk = 0x00;

    #endregion

    #region Frame Building

    /// <summary>Builds a Pylontech request frame.</summary>
    /// <param name="address">Device address on the RS485 bus (0x00 = broadcast).</param>
    /// <param name="cid1">Category ID 1.</param>
    /// <param name="cid2">Category ID 2 (command identifier).</param>
    /// <param name="info">Optional payload bytes.</param>
    /// <returns>Complete frame including SOI and EOI.</returns>
    public static byte[] BuildRequest(byte address, byte cid1, byte cid2, byte[]? info = null)
    {
        info ??= [];
        var lenId = BmsChecksum.PylontechLenId(info.Length);
        var headerLen = 7;           // SOI + VER + ADR + CID1 + CID2 + 2×LENID
        var trailerLen = 3;          // 2×CHKSUM + EOI
        var frame = new byte[headerLen + info.Length + trailerLen];

        frame[0] = Soi;
        frame[1] = Ver;
        frame[2] = address;
        frame[3] = cid1;
        frame[4] = cid2;
        frame[5] = (byte)(lenId >> 8);
        frame[6] = (byte)(lenId & 0xFF);

        if (info.Length > 0)
        {
            info.CopyTo(frame.AsSpan(7));
        }

        // Checksum covers VER .. INFO (not SOI, not EOI)
        var chkInput = frame.AsSpan(1, 1 + 1 + 1 + 1 + 2 + info.Length); // VER→INFO
        var chk = BmsChecksum.Pylontech(chkInput);
        frame[^3] = (byte)(chk >> 8);
        frame[^2] = (byte)(chk & 0xFF);
        frame[^1] = Eoi;

        return frame;
    }

    #endregion

    #region Frame Parsing

    /// <summary>
    /// Validates a Pylontech response frame and returns the INFO payload (after RTN code).
    /// </summary>
    /// <param name="frame">Raw bytes from the BMS.</param>
    /// <param name="expectedCid2">Expected CID2 command in the response.</param>
    /// <returns>INFO bytes excluding the leading RTN byte.</returns>
    /// <exception cref="BmsException">Thrown on frame structure, RTN, or checksum errors.</exception>
    public static byte[] UnwrapResponse(ReadOnlySpan<byte> frame, byte expectedCid2)
    {
        if (frame.Length < 10)
        {
            throw new BmsException(BmsProtocol.Pylontech,
                $"Pylontech response too short ({frame.Length} bytes).");
        }

        if (frame[0] != Soi)
        {
            throw new BmsException(BmsProtocol.Pylontech,
                $"Pylontech response missing SOI (got 0x{frame[0]:X2}).");
        }

        if (frame[^1] != Eoi)
        {
            throw new BmsException(BmsProtocol.Pylontech,
                $"Pylontech response missing EOI (got 0x{frame[^1]:X2}).");
        }

        if (frame[4] != expectedCid2)
        {
            throw new BmsException(BmsProtocol.Pylontech,
                $"Pylontech CID2 mismatch: expected 0x{expectedCid2:X2}, got 0x{frame[4]:X2}.");
        }

        // Verify checksum (covers VER .. INFO, not SOI and not CHKSUM+EOI)
        var lenIdRaw = (ushort)((frame[5] << 8) | frame[6]);
        var infoLen = lenIdRaw & 0x0FFF;
        if (lenIdRaw != BmsChecksum.PylontechLenId(infoLen) || frame.Length != 10 + infoLen)
        {
            throw new BmsException(BmsProtocol.Pylontech, "Pylontech response length or length checksum invalid.");
        }

        var chkInput = frame[1..(7 + infoLen)]; // VER through INFO
        var expectedChk = BmsChecksum.Pylontech(chkInput);
        var actualChk = (ushort)((frame[^3] << 8) | frame[^2]);

        if (expectedChk != actualChk)
        {
            throw new BmsException(BmsProtocol.Pylontech,
                $"Pylontech response checksum mismatch: expected 0x{expectedChk:X4}, got 0x{actualChk:X4}.");
        }

        // First byte of INFO is RTN code
        if (infoLen == 0)
        {
            throw new BmsException(BmsProtocol.Pylontech, "Pylontech response INFO is empty.");
        }

        var rtn = frame[7];
        if (rtn != RtnOk)
        {
            throw new BmsException(BmsProtocol.Pylontech,
                $"Pylontech BMS returned error code 0x{rtn:X2}.");
        }

        return frame[8..(7 + infoLen)].ToArray();
    }

    #endregion

    #region Value Decoders

    /// <summary>Decodes a Pylontech cell voltage: <c>(hi &lt;&lt; 8 | lo)</c> mV → volts.</summary>
    public static float ReadCellVoltage(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 1000f;

    /// <summary>Decodes Pylontech pack voltage (mV big-endian): → volts.</summary>
    public static float ReadPackVoltage(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 1000f;

    /// <summary>Decodes Pylontech current (signed 16-bit, 10 mA/LSB): → amperes.</summary>
    public static float ReadCurrent(byte hi, byte lo)
    {
        var raw = (short)((hi << 8) | lo);
        return raw / 100f;
    }

    /// <summary>Decodes Pylontech SOC: raw byte / 10f → percent; divide by 100 for fraction.</summary>
    public static float ReadSoc(byte hi, byte lo) =>
        ((hi << 8) | lo) / 1000f;

    /// <summary>Decodes Pylontech temperature (unit: 0.1 K offset from 2731.5 K): → °C.</summary>
    public static float ReadTemperature(byte hi, byte lo) =>
        ((hi << 8) | lo) / 10f - 273.15f;

    /// <summary>Decodes Pylontech capacity (10 mAh/LSB): → Ah.</summary>
    public static float ReadCapacity(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 100f;

    #endregion
}
