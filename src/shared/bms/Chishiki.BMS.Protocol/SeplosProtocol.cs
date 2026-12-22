// -----------------------------------------------------------------------------
// File:        SeplosProtocol.cs
// Author:      Piergiorgio Vagnozzi
// Description: Frame encoder and decoder for Seplos v2 RS485 ASCII communication.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text;
using Chishiki.BMS.Abstractions;

namespace Chishiki.BMS.Protocol;

/// <summary>Encodes and decodes Seplos v2 RS485 ASCII frames.</summary>
public static class SeplosProtocol
{
    /// <summary>Start-of-frame byte.</summary>
    public const byte Soi = 0x7E;
    /// <summary>End-of-frame byte.</summary>
    public const byte Eoi = 0x0D;
    /// <summary>Protocol version 2.0.</summary>
    public const byte Ver = 0x20;
    /// <summary>Battery device category.</summary>
    public const byte Cid1Read = 0x46;
    /// <summary>Telemetry command.</summary>
    public const byte Cid2GetTelemetry = 0x42;
    /// <summary>Alarm information command.</summary>
    public const byte Cid2GetAlarmInfo = 0x44;
    /// <summary>Telemetry parameters command.</summary>
    public const byte Cid2GetTeleParam = 0x47;
    /// <summary>Legacy MOSFET command identifier, not supported by the v2 implementation.</summary>
    public const byte Cid2SetMosfet = 0x9B;
    /// <summary>Successful response status.</summary>
    public const byte RtnOk = 0x00;

    /// <summary>Builds a Seplos v2 frame with ASCII-encoded fields.</summary>
    /// <param name="address">Device address.</param>
    /// <param name="cid1">Device category.</param>
    /// <param name="cid2">Request command or response status.</param>
    /// <param name="info">Binary INFO payload to encode as ASCII hexadecimal.</param>
    /// <returns>The complete frame.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The INFO payload exceeds the protocol length limit.</exception>
    public static byte[] BuildRequest(byte address, byte cid1, byte cid2, byte[]? info = null)
    {
        info ??= [];
        if (info.Length > 0x0FFF / 2)
        {
            throw new ArgumentOutOfRangeException(nameof(info));
        }

        var length = BmsChecksum.PylontechLenId(info.Length * 2);
        var body = $"{Ver:X2}{address:X2}{cid1:X2}{cid2:X2}{length:X4}{Convert.ToHexString(info)}";
        var checksum = BmsChecksum.Pylontech(Encoding.ASCII.GetBytes(body));
        return Encoding.ASCII.GetBytes($"~{body}{checksum:X4}\r");
    }

    /// <summary>Validates a response and returns its decoded INFO payload.</summary>
    /// <param name="frame">Received frame.</param>
    /// <param name="expectedCid2">Original command; v2 responses contain a status rather than a command echo.</param>
    /// <param name="expectedAddress">Expected device address, when known.</param>
    /// <returns>The decoded INFO payload.</returns>
    /// <exception cref="BmsException">The frame is malformed or reports an error.</exception>
    public static byte[] UnwrapResponse(ReadOnlySpan<byte> frame, byte expectedCid2, byte? expectedAddress = null)
    {
        _ = expectedCid2;
        var (address, status, info) = ParseFrame(frame);
        if (expectedAddress.HasValue && address != expectedAddress.Value)
        {
            throw new BmsException(BmsProtocol.Seplos, "Seplos response address does not match the request.");
        }
        if (status != RtnOk)
        {
            throw new BmsException(BmsProtocol.Seplos, $"Seplos BMS returned error code 0x{status:X2}.");
        }

        return info;
    }

    /// <summary>Validates a request frame and returns its address, command, and decoded INFO.</summary>
    /// <param name="frame">Received request frame.</param>
    /// <returns>The address, command, and INFO payload.</returns>
    /// <exception cref="BmsException">The frame is malformed.</exception>
    public static (byte Address, byte Command, byte[] Info) UnwrapRequest(ReadOnlySpan<byte> frame) =>
        ParseFrame(frame);

    /// <summary>Validates and decodes an ASCII frame.</summary>
    private static (byte Address, byte Command, byte[] Info) ParseFrame(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 18 || frame[0] != Soi || frame[^1] != Eoi || (frame.Length & 1) != 0)
        {
            throw new BmsException(BmsProtocol.Seplos, "Seplos frame has invalid delimiters or length.");
        }

        byte[] fields;
        try
        {
            fields = Convert.FromHexString(Encoding.ASCII.GetString(frame[1..^1]));
        }
        catch (FormatException ex)
        {
            throw new BmsException(BmsProtocol.Seplos, "Seplos frame contains invalid hexadecimal data.", ex);
        }

        if (fields[0] != Ver || fields[2] != Cid1Read)
        {
            throw new BmsException(BmsProtocol.Seplos, "Seplos frame has an unsupported version or device category.");
        }

        var length = (ushort)((fields[4] << 8) | fields[5]);
        var infoLength = length & 0x0FFF;
        if (length != BmsChecksum.PylontechLenId(infoLength) || (infoLength & 1) != 0 ||
            frame.Length != 18 + infoLength)
        {
            throw new BmsException(BmsProtocol.Seplos, "Seplos frame length or length checksum is invalid.");
        }

        var checksum = (ushort)((fields[^2] << 8) | fields[^1]);
        if (checksum != BmsChecksum.Pylontech(frame[1..^5]))
        {
            throw new BmsException(BmsProtocol.Seplos, "Seplos frame checksum is invalid.");
        }

        return (fields[1], fields[3], fields[6..^2]);
    }

    /// <summary>Decodes cell voltage in volts.</summary>
    /// <param name="hi">The high byte.</param>
    /// <param name="lo">The low byte.</param>
    /// <returns>The cell voltage in volts.</returns>
    public static float ReadCellVoltage(byte hi, byte lo) => ((hi << 8) | lo) / 1000f;
    /// <summary>Decodes pack voltage in volts.</summary>
    /// <param name="hi">The high byte.</param>
    /// <param name="lo">The low byte.</param>
    /// <returns>The pack voltage in volts.</returns>
    public static float ReadPackVoltage(byte hi, byte lo) => ((hi << 8) | lo) / 100f;
    /// <summary>Decodes signed current in amperes.</summary>
    /// <param name="hi">The high byte.</param>
    /// <param name="lo">The low byte.</param>
    /// <returns>The current in amperes.</returns>
    public static float ReadCurrent(byte hi, byte lo) => (short)((hi << 8) | lo) / 100f;
    /// <summary>Decodes state of charge as a fraction.</summary>
    /// <param name="hi">The high byte.</param>
    /// <param name="lo">The low byte.</param>
    /// <returns>The state of charge as a fraction.</returns>
    public static float ReadSoc(byte hi, byte lo) => ((hi << 8) | lo) / 1000f;
    /// <summary>Decodes a temperature in degrees Celsius.</summary>
    /// <param name="hi">The high byte.</param>
    /// <param name="lo">The low byte.</param>
    /// <returns>The temperature in degrees Celsius.</returns>
    public static float ReadTemperature(byte hi, byte lo) => (((hi << 8) | lo) - 2731) / 10f;
    /// <summary>Decodes capacity in ampere-hours.</summary>
    /// <param name="hi">The high byte.</param>
    /// <param name="lo">The low byte.</param>
    /// <returns>The capacity in ampere-hours.</returns>
    public static float ReadCapacity(byte hi, byte lo) => ((hi << 8) | lo) / 100f;
}
