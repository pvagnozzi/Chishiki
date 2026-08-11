// -----------------------------------------------------------------------------
// File:        DalyBmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Daly BMS slave — responds to a master using the Daly protocol.
// Created:     2026-07-14
// Modified:    2026-07-14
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
        // Receive the raw request frame from the master.
        var requestFrame = await ReceiveFrameAsync(cancellationToken).ConfigureAwait(false);
        if (requestFrame.Length < 4) return;

        if (requestFrame[0] != DalyProtocol.StartByte) return;

        var command = requestFrame[2];
        var responseData = BuildResponseData(command);

        if (responseData is null) return; // unsupported command — no response

        var responseFrame = BuildResponseFrame(command, responseData);
        await Transport.ExchangeAsync(responseFrame, cancellationToken).ConfigureAwait(false);
    }

    #region Private Helpers

    /// <summary>
    /// Reads bytes from the transport until inter-frame silence or a valid frame is detected.
    /// </summary>
    private async Task<byte[]> ReceiveFrameAsync(CancellationToken cancellationToken)
    {
        // Use a dummy exchange with no command to receive the incoming frame.
        // In slave mode we cannot use ExchangeAsync (which sends first).
        // Rely on the transport's internal read mechanism by issuing a zero-byte send.
        return await Transport.ExchangeAsync([], cancellationToken).ConfigureAwait(false);
    }

    private byte[]? BuildResponseData(byte command)
    {
        var d = Data;
        return command switch
        {
            DalyProtocol.CmdReadStatusInfo => BuildStatusInfo(d),
            DalyProtocol.CmdReadCellVoltages => BuildCellVoltages(d),
            DalyProtocol.CmdReadTemperatures => BuildTemperatures(d),
            DalyProtocol.CmdReadAlarms => BuildAlarms(d),
            DalyProtocol.CmdReadCellInfo => BuildCellInfo(d),
            DalyProtocol.CmdReadMosfetStatus => BuildMosfetStatus(d),
            _ => null,
        };
    }

    private static byte[] BuildResponseFrame(byte command, byte[] data)
    {
        var frame = new byte[1 + 1 + 1 + 1 + data.Length + 1];
        frame[0] = DalyProtocol.StartByte;
        frame[1] = DalyProtocol.BmsAddress;
        frame[2] = command;
        frame[3] = (byte)data.Length;
        data.CopyTo(frame.AsSpan(4));
        frame[^1] = BmsChecksum.Daly(frame.AsSpan(1, frame.Length - 2));
        return frame;
    }

    private static byte[] BuildStatusInfo(BmsSnapshot d)
    {
        var voltage = (ushort)(d.PackVoltageV * 10);
        var current = (ushort)(d.PackCurrentA * 10 + 30000);
        var soc     = (ushort)(d.StateOfCharge * 1000);
        return
        [
            (byte)(voltage >> 8), (byte)(voltage & 0xFF),
            (byte)(voltage >> 8), (byte)(voltage & 0xFF), // gather = pack
            (byte)(current >> 8), (byte)(current & 0xFF),
            (byte)(soc >> 8),     (byte)(soc & 0xFF),
        ];
    }

    private static byte[] BuildCellVoltages(BmsSnapshot d)
    {
        var cells = d.CellVoltagesV;
        var data = new byte[cells.Count * 2];
        for (var i = 0; i < cells.Count; i++)
        {
            var mv = (ushort)(cells[i] * 1000);
            data[i * 2]     = (byte)(mv >> 8);
            data[i * 2 + 1] = (byte)(mv & 0xFF);
        }
        return data;
    }

    private static byte[] BuildTemperatures(BmsSnapshot d)
    {
        var temps = d.TemperaturesC;
        var data = new byte[temps.Count * 2];
        for (var i = 0; i < temps.Count; i++)
        {
            var raw = (ushort)(temps[i] + 40);
            data[i * 2]     = (byte)(raw >> 8);
            data[i * 2 + 1] = (byte)(raw & 0xFF);
        }
        return data;
    }

    private static byte[] BuildAlarms(BmsSnapshot d)
    {
        byte b0 = 0, b1 = 0, b2 = 0, b4 = 0, b5 = 0, b6 = 0;

        if (d.Alarms.HasFlag(BmsAlarmFlags.CellOverVoltage))    b0 |= 0x01;
        if (d.Alarms.HasFlag(BmsAlarmFlags.CellUnderVoltage))   b0 |= 0x02;
        if (d.Alarms.HasFlag(BmsAlarmFlags.PackOverVoltage))    b0 |= 0x04;
        if (d.Alarms.HasFlag(BmsAlarmFlags.PackUnderVoltage))   b0 |= 0x08;
        if (d.Alarms.HasFlag(BmsAlarmFlags.ChargeOverCurrent))  b1 |= 0x01;
        if (d.Alarms.HasFlag(BmsAlarmFlags.DischargeOverCurrent)) b1 |= 0x02;
        if (d.Protections.HasFlag(BmsProtectionFlags.CellOverVoltageProtection))    b4 |= 0x01;
        if (d.Protections.HasFlag(BmsProtectionFlags.CellUnderVoltageProtection))   b4 |= 0x02;
        if (d.Protections.HasFlag(BmsProtectionFlags.ShortCircuitProtection))       b6 |= 0x01;

        return [b0, b1, b2, 0x00, b4, b5, b6];
    }

    private static byte[] BuildCellInfo(BmsSnapshot d)
    {
        var cells = d.CellVoltagesV;
        var maxV = cells.Count > 0 ? cells.Max() : 0f;
        var minV = cells.Count > 0 ? cells.Min() : 0f;
        var remaining = (ushort)(d.RemainingCapacityAh * 10);
        var total     = (ushort)(d.TotalCapacityAh * 10);
        var cycle     = (ushort)d.CycleCount;
        var maxMv = (ushort)(maxV * 1000); var minMv = (ushort)(minV * 1000);

        return
        [
            (byte)(maxMv >> 8), (byte)(maxMv & 0xFF),
            (byte)(minMv >> 8), (byte)(minMv & 0xFF),
            0, 0, 0, 0, // temps placeholder
            (byte)(remaining >> 8), (byte)(remaining & 0xFF),
            0, 0,
            (byte)(cycle >> 8), (byte)(cycle & 0xFF),
            (byte)(total >> 8), (byte)(total & 0xFF),
        ];
    }

    private static byte[] BuildMosfetStatus(BmsSnapshot d)
    {
        byte state = 0;
        if (d.ChargeMosfetOn)    state |= 0x01;
        if (d.DischargeMosfetOn) state |= 0x02;
        return [state, d.ChargeMosfetOn ? (byte)0x01 : (byte)0x00, d.DischargeMosfetOn ? (byte)0x01 : (byte)0x00, 0, 0, 0, 0, 0, 0, 0];
    }

    #endregion
}
