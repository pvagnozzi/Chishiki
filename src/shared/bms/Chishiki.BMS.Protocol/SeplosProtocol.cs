// -----------------------------------------------------------------------------
// File:        SeplosProtocol.cs
// Author:      Piergiorgio Vagnozzi
// Description: Frame encoder/decoder for the Seplos BMS RS485 protocol.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;

namespace Chishiki.BMS.Protocol;

/// <summary>
/// Encoder and decoder for the Seplos BMS binary RS485 protocol.
/// Frame: <c>[SOI=0x7E][VER=0x10][ADR][CID1][CID2][LENGTH_hi][LENGTH_lo][INFO…][CHKSUM_hi][CHKSUM_lo][EOI=0x0D]</c>
/// The checksum and LENID encoding follow the same pattern as <see cref="PylontechProtocol"/>.
/// </summary>
public static class SeplosProtocol
{
    #region Constants

    /// <summary>Start-of-frame byte.</summary>
    public const byte Soi = 0x7E;

    /// <summary>End-of-frame byte.</summary>
    public const byte Eoi = 0x0D;

    /// <summary>Protocol version (Seplos v1.0 = 0x10).</summary>
    public const byte Ver = 0x10;

    /// <summary>CID1 used for read commands.</summary>
    public const byte Cid1Read = 0x46;

    /// <summary>CID2: Get telemetry data (voltages, current, temperatures, SOC).</summary>
    public const byte Cid2GetTelemetry = 0x42;

    /// <summary>CID2: Get alarm information.</summary>
    public const byte Cid2GetAlarmInfo = 0x44;

    /// <summary>CID2: Get telemetry parameters (charge/discharge limits).</summary>
    public const byte Cid2GetTeleParam = 0x47;

    /// <summary>CID2: Set MOSFET state (write command).</summary>
    public const byte Cid2SetMosfet = 0x9B;

    /// <summary>RTN code for success.</summary>
    public const byte RtnOk = 0x00;

    #endregion

    #region Frame Building

    /// <summary>Builds a Seplos request frame.</summary>
    /// <param name="address">Bus address (0x00 for single device).</param>
    /// <param name="cid1">Category ID 1.</param>
    /// <param name="cid2">Category ID 2 / command.</param>
    /// <param name="info">Optional INFO payload.</param>
    /// <returns>Complete frame including SOI and EOI.</returns>
    public static byte[] BuildRequest(byte address, byte cid1, byte cid2, byte[]? info = null)
    {
        info ??= [];
        var lenId = BmsChecksum.PylontechLenId(info.Length);
        var frame = new byte[7 + info.Length + 3]; // header(7) + info + trailer(3)

        frame[0] = Soi;
        frame[1] = Ver;
        frame[2] = address;
        frame[3] = cid1;
        frame[4] = cid2;
        frame[5] = (byte)(lenId >> 8);
        frame[6] = (byte)(lenId & 0xFF);

        info.CopyTo(frame.AsSpan(7));

        var chk = BmsChecksum.Pylontech(frame.AsSpan(1, 6 + info.Length));
        frame[^3] = (byte)(chk >> 8);
        frame[^2] = (byte)(chk & 0xFF);
        frame[^1] = Eoi;

        return frame;
    }

    #endregion

    #region Frame Parsing

    /// <summary>
    /// Validates a Seplos response frame and returns the INFO payload.
    /// </summary>
    /// <param name="frame">Raw bytes received from the BMS.</param>
    /// <param name="expectedCid2">Expected CID2 byte.</param>
    /// <returns>INFO bytes (after RTN code).</returns>
    /// <exception cref="BmsException">Thrown on framing or checksum errors.</exception>
    public static byte[] UnwrapResponse(ReadOnlySpan<byte> frame, byte expectedCid2)
    {
        if (frame.Length < 8)
        {
            throw new BmsException(BmsProtocol.Seplos,
                $"Seplos response too short ({frame.Length} bytes).");
        }

        if (frame[0] != Soi || frame[^1] != Eoi)
        {
            throw new BmsException(BmsProtocol.Seplos,
                "Seplos response missing SOI/EOI delimiters.");
        }

        if (frame[4] != expectedCid2)
        {
            throw new BmsException(BmsProtocol.Seplos,
                $"Seplos CID2 mismatch: expected 0x{expectedCid2:X2}, got 0x{frame[4]:X2}.");
        }

        var infoLen = ((frame[5] << 8) | frame[6]) & 0x0FFF;
        var chkInput = frame[1..(7 + infoLen)];
        var expectedChk = BmsChecksum.Pylontech(chkInput);
        var actualChk = (ushort)((frame[^3] << 8) | frame[^2]);

        if (expectedChk != actualChk)
        {
            throw new BmsException(BmsProtocol.Seplos,
                $"Seplos response checksum mismatch: expected 0x{expectedChk:X4}, got 0x{actualChk:X4}.");
        }

        if (infoLen < 1)
        {
            return [];
        }

        if (frame[7] != RtnOk)
        {
            throw new BmsException(BmsProtocol.Seplos,
                $"Seplos BMS returned error code 0x{frame[7]:X2}.");
        }

        return frame[8..(7 + infoLen)].ToArray();
    }

    #endregion

    #region Value Decoders

    /// <summary>Decodes Seplos cell voltage: mV big-endian → volts.</summary>
    public static float ReadCellVoltage(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 1000f;

    /// <summary>Decodes Seplos pack voltage (10 mV/LSB): → volts.</summary>
    public static float ReadPackVoltage(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 100f;

    /// <summary>Decodes Seplos current (signed 16-bit, 10 mA/LSB, offset 30000): → amperes.</summary>
    public static float ReadCurrent(byte hi, byte lo) =>
        ((hi << 8) | lo - 30000) / 100f;

    /// <summary>Decodes Seplos SOC (unit: 0.01%): → 0.0–1.0.</summary>
    public static float ReadSoc(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 10000f;

    /// <summary>Decodes Seplos temperature (0.1 K, offset 2731.5 K): → °C.</summary>
    public static float ReadTemperature(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 10f - 273.15f;

    /// <summary>Decodes Seplos capacity (10 mAh/LSB): → Ah.</summary>
    public static float ReadCapacity(byte hi, byte lo) =>
        (float)((hi << 8) | lo) / 100f;

    #endregion
}
