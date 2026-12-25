// -----------------------------------------------------------------------------
// File:        PylontechBmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Pylontech BMS slave — responds to inverter RS485 polling using the Pylontech protocol.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Chishiki.BMS.Protocol;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Pylontech;

/// <summary>
/// Pylontech BMS slave — responds to inverter CAN/RS485 polling using the Pylontech protocol.
/// </summary>
public sealed class PylontechBmsSlave : BmsSlave
{
    /// <summary>Initialises a new <see cref="PylontechBmsSlave"/>.</summary>
    public PylontechBmsSlave(
        IBmsTransport transport,
        BmsSnapshot? initialData = null,
        ILogger<PylontechBmsSlave>? logger = null)
        : base(transport, initialData, logger)
    {
    }

    /// <inheritdoc/>
    protected override async Task ProcessOneRequestAsync(CancellationToken cancellationToken)
    {
        var req = await ReceiveRequestAsync(cancellationToken).ConfigureAwait(false);

        if (req.Length < 7 || req[0] != PylontechProtocol.Soi)
        {
            return;
        }

        var cid2 = req[4];
        var responseInfo = BuildInfo(cid2);
        if (responseInfo is null)
            return;

        var response = PylontechProtocol.BuildRequest(
            req[2],
            PylontechProtocol.Cid1Response,
            cid2,
            [PylontechProtocol.RtnOk, .. responseInfo]);

        await SendResponseAsync(response, cancellationToken).ConfigureAwait(false);
    }

    #region Private Helpers

    /// <summary>Performs the build info operation using the supplied arguments.</summary>
    /// <param name="cid2">The cid2 argument.</param>
    /// <returns>The operation result as byte[]?.</returns>
    private byte[]? BuildInfo(byte cid2) =>
        cid2 switch
        {
            PylontechProtocol.Cid2GetAnalogValues => BuildAnalogInfo(Data),
            PylontechProtocol.Cid2GetAlarmInfo => BuildAlarmInfo(Data),
            _ => null,
        };

    /// <summary>Performs the build analog info operation using the supplied arguments.</summary>
    /// <param name="d">The d argument.</param>
    /// <returns>The operation result as byte[].</returns>
    private static byte[] BuildAnalogInfo(BmsSnapshot d)
    {
        var result = new List<byte>();

        var cells = d.CellVoltagesV;
        result.Add((byte)cells.Count);
        foreach (var v in cells)
        {
            var mv = (ushort)(v * 1000);
            result.Add((byte)(mv >> 8));
            result.Add((byte)(mv & 0xFF));
        }

        var temps = d.TemperaturesC;
        result.Add((byte)temps.Count);
        foreach (var t in temps)
        {
            var raw = (ushort)((t + 273.15f) * 10);
            result.Add((byte)(raw >> 8));
            result.Add((byte)(raw & 0xFF));
        }

        var packMv = (ushort)(d.PackVoltageV * 1000);
        var currRaw = (short)(d.PackCurrentA * 100);
        var socRaw = (ushort)(d.StateOfCharge * 1000);
        var remRaw = (ushort)(d.RemainingCapacityAh * 100);

        result.AddRange([
            (byte)(packMv >> 8),  (byte)(packMv & 0xFF),
            (byte)(currRaw >> 8), (byte)(currRaw & 0xFF),
            (byte)(socRaw >> 8),  (byte)(socRaw & 0xFF),
            (byte)(remRaw >> 8),  (byte)(remRaw & 0xFF),
        ]);

        return [.. result];
    }

    /// <summary>Performs the build alarm info operation using the supplied arguments.</summary>
    /// <param name="d">The d argument.</param>
    /// <returns>The operation result as byte[].</returns>
    private static byte[] BuildAlarmInfo(BmsSnapshot d) =>
    [
        d.Alarms.HasFlag(BmsAlarmFlags.CellOverVoltage)    ? (byte)0x01 : (byte)0x00,
        d.Alarms.HasFlag(BmsAlarmFlags.CellUnderVoltage)   ? (byte)0x02 : (byte)0x00,
        d.Alarms.HasFlag(BmsAlarmFlags.ChargeOverCurrent)  ? (byte)0x01 : (byte)0x00,
    ];

    #endregion
}
