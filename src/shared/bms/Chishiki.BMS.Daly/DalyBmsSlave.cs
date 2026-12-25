// -----------------------------------------------------------------------------
// File:        DalyBmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Daly BMS slave — responds to a master using the Daly protocol.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Chishiki.BMS.Protocol;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Daly;

/// <summary>
/// Daly BMS slave. Listens on a serial connection and responds to a Daly master's
/// polling requests using data from the current <see cref="BmsSlave.Data"/> snapshot.
/// Used when a .NET system emulates a BMS to provide state to an inverter or controller.
/// </summary>
public sealed class DalyBmsSlave : BmsSlave
{
    /// <summary>Initialises a new <see cref="DalyBmsSlave"/>.</summary>
    /// <param name="transport">The slave transport.</param>
    /// <param name="initialData">The initial snapshot, if supplied.</param>
    /// <param name="logger">The optional logger.</param>
    public DalyBmsSlave(
        IBmsTransport transport,
        BmsSnapshot? initialData = null,
        ILogger<DalyBmsSlave>? logger = null)
        : base(transport, initialData, logger)
    {
    }

    /// <inheritdoc/>
    protected override async Task ProcessOneRequestAsync(CancellationToken cancellationToken)
    {
        var requestFrame = await ReceiveRequestAsync(cancellationToken).ConfigureAwait(false);
        if (requestFrame.Length != DalyProtocol.DefaultDataLen + 5 ||
            requestFrame[0] != DalyProtocol.StartByte ||
            requestFrame[3] != DalyProtocol.DefaultDataLen ||
            !BmsChecksum.VerifyDaly(requestFrame))
        {
            return;
        }

        var command = requestFrame[2];
        if (command is DalyProtocol.CmdReadCellVoltages or DalyProtocol.CmdReadTemperatures)
        {
            var frames = BuildMeasurementFrames(command, Data);
            if (frames.Length != 0)
                await SendResponseAsync(frames, cancellationToken).ConfigureAwait(false);
            return;
        }

        var responseData = BuildResponseData(command);

        if (responseData is null)
            return; // unsupported command — no response

        var responseFrame = BuildResponseFrame(command, responseData);
        await SendResponseAsync(responseFrame, cancellationToken).ConfigureAwait(false);
    }

    #region Private Helpers

    /// <summary>Builds a supported single-frame response payload.</summary>
    /// <param name="command">The Daly command.</param>
    /// <returns>The response payload, or null for an unsupported command.</returns>
    private byte[]? BuildResponseData(byte command)
    {
        var d = Data;
        return command switch
        {
            DalyProtocol.CmdReadStatusInfo => BuildStatusInfo(d),
            DalyProtocol.CmdReadAlarms => BuildAlarms(d),
            DalyProtocol.CmdReadCellInfo => BuildCellInfo(d),
            DalyProtocol.CmdReadMosfetStatus => BuildMosfetStatus(d),
            _ => null,
        };
    }

    /// <summary>Wraps a payload in a Daly response frame.</summary>
    /// <param name="command">The Daly command.</param>
    /// <param name="data">The response payload.</param>
    /// <returns>The encoded frame.</returns>
    private static byte[] BuildResponseFrame(byte command, byte[] data)
    {
        var frame = new byte[1 + 1 + 1 + 1 + data.Length + 1];
        frame[0] = DalyProtocol.StartByte;
        frame[1] = DalyProtocol.BmsAddress;
        frame[2] = command;
        frame[3] = (byte)data.Length;
        data.CopyTo(frame.AsSpan(4));
        frame[^1] = BmsChecksum.Daly(frame.AsSpan(0, frame.Length - 1));
        return frame;
    }

    /// <summary>Encodes the pack voltage, current and state of charge.</summary>
    /// <param name="d">The snapshot to encode.</param>
    /// <returns>The response payload.</returns>
    private static byte[] BuildStatusInfo(BmsSnapshot d)
    {
        var voltage = (ushort)(d.PackVoltageV * 10);
        var current = (ushort)((d.PackCurrentA * 10) + 30000);
        var soc = (ushort)(d.StateOfCharge * 1000);
        return
        [
            (byte)(voltage >> 8), (byte)(voltage & 0xFF),
            (byte)(voltage >> 8), (byte)(voltage & 0xFF), // gather = pack
            (byte)(current >> 8), (byte)(current & 0xFF),
            (byte)(soc >> 8),     (byte)(soc & 0xFF),
        ];
    }

    /// <summary>Builds a sequence of eight-byte Daly measurement frames.</summary>
    /// <param name="command">The measurement command.</param>
    /// <param name="data">The snapshot containing the measurements.</param>
    /// <returns>The concatenated response frames.</returns>
    private static byte[] BuildMeasurementFrames(byte command, BmsSnapshot data)
    {
        var cells = command == DalyProtocol.CmdReadCellVoltages;
        var values = cells ? data.CellVoltagesV : data.TemperaturesC;
        var perFrame = cells ? 3 : 7;
        var maxCount = cells ? 48 : 21;
        if (values.Count > maxCount)
            throw new BmsException(BmsProtocol.Daly, "Snapshot contains too many Daly measurements.");

        var frames = new List<byte>((values.Count + perFrame - 1) / perFrame * (DalyProtocol.DefaultDataLen + 5));
        for (var offset = 0; offset < values.Count; offset += perFrame)
        {
            var payload = new byte[DalyProtocol.DefaultDataLen];
            payload[0] = (byte)(offset / perFrame);
            for (var i = 0; i < perFrame && offset + i < values.Count; i++)
            {
                var value = values[offset + i];
                if (!float.IsFinite(value) || (cells && (value < 0 || value > 65.535f)) ||
                    (!cells && (value < -40 || value > 215)))
                {
                    throw new BmsException(BmsProtocol.Daly, "Snapshot contains an invalid Daly measurement.");
                }

                if (cells)
                {
                    var millivolts = (ushort)Math.Round(value * 1000d);
                    payload[1 + (i * 2)] = (byte)(millivolts >> 8);
                    payload[2 + (i * 2)] = (byte)millivolts;
                }
                else
                {
                    payload[1 + i] = (byte)Math.Round(value + 40d);
                }
            }
            frames.AddRange(BuildResponseFrame(command, payload));
        }
        return [.. frames];
    }

    /// <summary>Encodes supported alarms and protection flags.</summary>
    /// <param name="d">The snapshot to encode.</param>
    /// <returns>The response payload.</returns>
    private static byte[] BuildAlarms(BmsSnapshot d)
    {
        const BmsAlarmFlags supportedAlarms = BmsAlarmFlags.CellOverVoltage | BmsAlarmFlags.CellUnderVoltage |
            BmsAlarmFlags.PackOverVoltage | BmsAlarmFlags.PackUnderVoltage | BmsAlarmFlags.ChargeOverCurrent |
            BmsAlarmFlags.DischargeOverCurrent | BmsAlarmFlags.ChargingOverTemperature |
            BmsAlarmFlags.ChargingUnderTemperature | BmsAlarmFlags.DischargingOverTemperature |
            BmsAlarmFlags.DischargingUnderTemperature | BmsAlarmFlags.SocLow | BmsAlarmFlags.CellImbalance |
            BmsAlarmFlags.MosOverTemperature | BmsAlarmFlags.CommunicationError;
        const BmsProtectionFlags supportedProtections = BmsProtectionFlags.CellOverVoltageProtection |
            BmsProtectionFlags.CellUnderVoltageProtection | BmsProtectionFlags.PackOverVoltageProtection |
            BmsProtectionFlags.PackUnderVoltageProtection | BmsProtectionFlags.ChargeOverCurrentProtection |
            BmsProtectionFlags.DischargeOverCurrentProtection | BmsProtectionFlags.ChargingOverTemperatureProtection |
            BmsProtectionFlags.ChargingUnderTemperatureProtection | BmsProtectionFlags.DischargingOverTemperatureProtection |
            BmsProtectionFlags.DischargingUnderTemperatureProtection;
        if ((d.Alarms & ~supportedAlarms) != 0 || (d.Protections & ~supportedProtections) != 0)
            throw new BmsException(BmsProtocol.Daly, "Snapshot contains alarms not representable in a Daly response.");

        byte voltage = 0, temperature = 0, current = 0, difference = 0, mos = 0, communication = 0;
        if (d.Alarms.HasFlag(BmsAlarmFlags.CellOverVoltage))
            voltage |= 0x01;
        if (d.Protections.HasFlag(BmsProtectionFlags.CellOverVoltageProtection))
            voltage |= 0x02;
        if (d.Alarms.HasFlag(BmsAlarmFlags.CellUnderVoltage))
            voltage |= 0x04;
        if (d.Protections.HasFlag(BmsProtectionFlags.CellUnderVoltageProtection))
            voltage |= 0x08;
        if (d.Alarms.HasFlag(BmsAlarmFlags.PackOverVoltage))
            voltage |= 0x10;
        if (d.Protections.HasFlag(BmsProtectionFlags.PackOverVoltageProtection))
            voltage |= 0x20;
        if (d.Alarms.HasFlag(BmsAlarmFlags.PackUnderVoltage))
            voltage |= 0x40;
        if (d.Protections.HasFlag(BmsProtectionFlags.PackUnderVoltageProtection))
            voltage |= 0x80;
        if (d.Alarms.HasFlag(BmsAlarmFlags.ChargingOverTemperature))
            temperature |= 0x01;
        if (d.Protections.HasFlag(BmsProtectionFlags.ChargingOverTemperatureProtection))
            temperature |= 0x02;
        if (d.Alarms.HasFlag(BmsAlarmFlags.ChargingUnderTemperature))
            temperature |= 0x04;
        if (d.Protections.HasFlag(BmsProtectionFlags.ChargingUnderTemperatureProtection))
            temperature |= 0x08;
        if (d.Alarms.HasFlag(BmsAlarmFlags.DischargingOverTemperature))
            temperature |= 0x10;
        if (d.Protections.HasFlag(BmsProtectionFlags.DischargingOverTemperatureProtection))
            temperature |= 0x20;
        if (d.Alarms.HasFlag(BmsAlarmFlags.DischargingUnderTemperature))
            temperature |= 0x40;
        if (d.Protections.HasFlag(BmsProtectionFlags.DischargingUnderTemperatureProtection))
            temperature |= 0x80;
        if (d.Alarms.HasFlag(BmsAlarmFlags.ChargeOverCurrent))
            current |= 0x01;
        if (d.Protections.HasFlag(BmsProtectionFlags.ChargeOverCurrentProtection))
            current |= 0x02;
        if (d.Alarms.HasFlag(BmsAlarmFlags.DischargeOverCurrent))
            current |= 0x04;
        if (d.Protections.HasFlag(BmsProtectionFlags.DischargeOverCurrentProtection))
            current |= 0x08;
        if (d.Alarms.HasFlag(BmsAlarmFlags.SocLow))
            current |= 0x40;
        if (d.Alarms.HasFlag(BmsAlarmFlags.CellImbalance))
            difference |= 0x01;
        if (d.Alarms.HasFlag(BmsAlarmFlags.MosOverTemperature))
            mos |= 0x03;
        if (d.Alarms.HasFlag(BmsAlarmFlags.CommunicationError))
            communication |= 0xC0;
        return [voltage, temperature, current, difference, mos, communication, 0, 0];
    }

    /// <summary>Encodes the reported numbers of cells and temperature sensors.</summary>
    /// <param name="d">The snapshot to encode.</param>
    /// <returns>The response payload.</returns>
    private static byte[] BuildCellInfo(BmsSnapshot d)
    {
        return d.CellVoltagesV.Count > 48 || d.TemperaturesC.Count > 21
            ? throw new BmsException(BmsProtocol.Daly, "Snapshot contains too many Daly measurements.")
            : [(byte)d.CellVoltagesV.Count, (byte)d.TemperaturesC.Count, 0, 0, 0, 0, 0, 0];
    }

    /// <summary>Encodes MOSFET states and remaining capacity.</summary>
    /// <param name="d">The snapshot to encode.</param>
    /// <returns>The response payload.</returns>
    private static byte[] BuildMosfetStatus(BmsSnapshot d)
    {
        if (!float.IsFinite(d.RemainingCapacityAh) || d.RemainingCapacityAh < 0 ||
            d.RemainingCapacityAh * 1000d > uint.MaxValue)
        {
            throw new BmsException(BmsProtocol.Daly, "Snapshot contains an invalid remaining capacity.");
        }

        var capacity = (uint)Math.Round(d.RemainingCapacityAh * 1000d);
        var state = d.PackCurrentA > 0 ? (byte)1 : d.PackCurrentA < 0 ? (byte)2 : (byte)0;
        return
        [
            state, d.ChargeMosfetOn ? (byte)1 : (byte)0, d.DischargeMosfetOn ? (byte)1 : (byte)0, 0,
            (byte)(capacity >> 24), (byte)(capacity >> 16), (byte)(capacity >> 8), (byte)capacity,
        ];
    }

    #endregion
}
