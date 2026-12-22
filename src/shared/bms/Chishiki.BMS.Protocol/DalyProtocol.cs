// -----------------------------------------------------------------------------
// File:        DalyProtocol.cs
// Author:      Piergiorgio Vagnozzi
// Description: Frame encoder/decoder for the Daly BMS RS485/UART protocol.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;

namespace Chishiki.BMS.Protocol;

/// <summary>
/// Encoder and decoder for the Daly BMS binary protocol.
/// Frame layout: <c>[0xA5][Addr][Cmd][Len][Data…][Chksum]</c>
/// </summary>
public static class DalyProtocol
{
    #region Constants

    /// <summary>Daly frame start byte.</summary>
    public const byte StartByte = 0xA5;

    /// <summary>Address used by the host (PC/controller) when sending to the BMS.</summary>
    public const byte HostAddress = 0x40;

    /// <summary>Address used by the BMS when replying to the host.</summary>
    public const byte BmsAddress = 0x01;

    /// <summary>FC: Read cell voltages (3 cells per frame, up to 48 cells across multiple frames).</summary>
    public const byte CmdReadCellVoltages = 0x95;

    /// <summary>FC: Read temperature sensors.</summary>
    public const byte CmdReadTemperatures = 0x96;

    /// <summary>FC: Read SOC, pack voltage, and pack current.</summary>
    public const byte CmdReadStatusInfo = 0x90;

    /// <summary>FC: Read alarm / protection status bytes.</summary>
    public const byte CmdReadAlarms = 0x98;

    /// <summary>FC: Read status information, including cell and temperature sensor counts.</summary>
    public const byte CmdReadCellInfo = 0x94;

    /// <summary>FC: Read MOSFET status and BMS state.</summary>
    public const byte CmdReadMosfetStatus = 0x93;

    /// <summary>Unverified legacy charge-MOSFET command identifier; not used for device control.</summary>
    public const byte CmdSetChargeMosfet = 0x44;

    /// <summary>Unverified legacy discharge-MOSFET command identifier; not used for device control.</summary>
    public const byte CmdSetDischargeMosfet = 0x45;

    /// <summary>Unverified legacy balancing command identifier; not used for device control.</summary>
    public const byte CmdSetBalancing = 0x46;

    /// <summary>Default data section length for Daly request frames.</summary>
    public const int DefaultDataLen = 8;

    #endregion

    #region Frame Building

    /// <summary>
    /// Builds a Daly request frame.
    /// </summary>
    /// <param name="command">Command byte (use the <c>Cmd*</c> constants).</param>
    /// <param name="deviceAddress">Bus address of the target device (default: <see cref="HostAddress"/>).</param>
    /// <param name="data">Optional payload data. Padded with zeros to <see cref="DefaultDataLen"/>.</param>
    /// <returns>Complete frame ready to transmit including start byte and checksum.</returns>
    /// <exception cref="ArgumentException">The payload exceeds the request frame capacity.</exception>
    public static byte[] BuildRequest(byte command, byte deviceAddress = HostAddress, byte[]? data = null)
    {
        if (data is { Length: > DefaultDataLen })
        {
            throw new ArgumentException("Daly request payload exceeds eight bytes.", nameof(data));
        }

        var dataLen = DefaultDataLen;
        var frame = new byte[1 + 1 + 1 + 1 + dataLen + 1]; // start + addr + cmd + len + data + chksum
        frame[0] = StartByte;
        frame[1] = deviceAddress;
        frame[2] = command;
        frame[3] = (byte)dataLen;

        if (data is not null)
        {
            data.AsSpan().CopyTo(frame.AsSpan(4));
        }

        frame[^1] = BmsChecksum.Daly(frame.AsSpan(0, frame.Length - 1));
        return frame;
    }

    #endregion

    #region Frame Parsing

    /// <summary>
    /// Validates a Daly response frame and returns the payload data.
    /// </summary>
    /// <param name="frame">Raw bytes received from the BMS.</param>
    /// <param name="command">Expected command byte.</param>
    /// <returns>Payload bytes (frame[4..^1]).</returns>
    /// <exception cref="BmsException">Thrown on frame structure errors or checksum mismatch.</exception>
    public static byte[] UnwrapResponse(ReadOnlySpan<byte> frame, byte command)
    {
        if (frame.Length < 5)
        {
            throw new BmsException(BmsProtocol.Daly,
                $"Daly response too short ({frame.Length} bytes).");
        }

        if (frame[0] != StartByte)
        {
            throw new BmsException(BmsProtocol.Daly,
                $"Daly response missing start byte (got 0x{frame[0]:X2}).");
        }

        if (frame[1] != BmsAddress)
        {
            throw new BmsException(BmsProtocol.Daly,
                $"Daly response address mismatch: expected 0x{BmsAddress:X2}, got 0x{frame[1]:X2}.");
        }

        if (frame[2] != command)
        {
            throw new BmsException(BmsProtocol.Daly,
                $"Daly response command mismatch: expected 0x{command:X2}, got 0x{frame[2]:X2}.");
        }

        if (!BmsChecksum.VerifyDaly(frame))
        {
            throw new BmsException(BmsProtocol.Daly, "Daly response checksum invalid.");
        }

        var dataLen = frame[3];
        if (frame.Length != 4 + dataLen + 1)
        {
            throw new BmsException(BmsProtocol.Daly,
                $"Daly response payload length mismatch (declared {dataLen}, got {frame.Length - 5} bytes).");
        }

        return frame[4..(4 + dataLen)].ToArray();
    }

    #endregion

    #region Value Decoders

    /// <summary>Decodes a Daly cell voltage: <c>(hi &lt;&lt; 8 | lo) / 1000f</c> → volts.</summary>
    public static float ReadCellVoltage(byte hi, byte lo) =>
        (float)((hi << 8 | lo)) / 1000f;

    /// <summary>Decodes a Daly pack voltage: <c>(hi &lt;&lt; 8 | lo) / 10f</c> → volts.</summary>
    public static float ReadPackVoltage(byte hi, byte lo) =>
        (float)((hi << 8 | lo)) / 10f;

    /// <summary>Decodes a Daly current: <c>((hi &lt;&lt; 8 | lo) - 30000) / 10f</c> → amperes.</summary>
    public static float ReadCurrent(byte hi, byte lo) =>
        ((hi << 8 | lo) - 30000) / 10f;

    /// <summary>Decodes a Daly SOC: <c>(hi &lt;&lt; 8 | lo) / 1000f</c> → 0.0–1.0.</summary>
    public static float ReadSoc(byte hi, byte lo) =>
        (float)((hi << 8 | lo)) / 1000f;

    /// <summary>Decodes a Daly temperature byte with a 40 °C offset.</summary>
    /// <param name="value">The encoded temperature.</param>
    /// <returns>The temperature in degrees Celsius.</returns>
    public static float ReadTemperature(byte value) => value - 40f;

    /// <summary>Decodes a Daly 16-bit capacity field: <c>(hi &lt;&lt; 8 | lo) / 10f</c> → Ah.</summary>
    public static float ReadCapacity(byte hi, byte lo) =>
        (float)((hi << 8 | lo)) / 10f;

    #endregion
}
