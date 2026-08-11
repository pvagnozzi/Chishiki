// -----------------------------------------------------------------------------
// File:        SeplosBmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Seplos BMS slave — responds to an inverter using the Seplos RS485 protocol.
// Created:     2026-07-14
// Modified:    2026-08-10
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Chishiki.BMS.Protocol;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Seplos;

/// <summary>Seplos BMS slave — responds to an inverter using the Seplos RS485 protocol.</summary>
public sealed class SeplosBmsSlave : BmsSlave
{
    /// <summary>Initialises a new <see cref="SeplosBmsSlave"/>.</summary>
    /// <param name="transport">The protocol transport.</param>
    /// <param name="initialData">Initial BMS data to expose. Defaults to an empty snapshot.</param>
    /// <param name="logger">Optional logger.</param>
    public SeplosBmsSlave(
        IBmsTransport transport,
        BmsSnapshot? initialData = null,
        ILogger<SeplosBmsSlave>? logger = null)
        : base(transport, initialData, logger) { }

    /// <inheritdoc/>
    protected override async Task ProcessOneRequestAsync(CancellationToken cancellationToken)
    {
        var req = await Transport.ExchangeAsync([], cancellationToken).ConfigureAwait(false);
        if (req.Length < 7 || req[0] != SeplosProtocol.Soi) return;

        var cid2    = req[4];
        var payload = BuildPayload(cid2);
        if (payload is null) return;

        var response = SeplosProtocol.BuildRequest(
            req[2],
            SeplosProtocol.Cid1Read,
            cid2,
            [SeplosProtocol.RtnOk, .. payload]);

        await Transport.ExchangeAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private byte[]? BuildPayload(byte cid2)
    {
        var d = Data;

        if (cid2 == SeplosProtocol.Cid2GetTelemetry)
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

            var packRaw = (ushort)(d.PackVoltageV * 100);
            var currRaw = (ushort)(d.PackCurrentA * 100 + 30000);
            var socRaw  = (ushort)(d.StateOfCharge * 10000);
            var remRaw  = (ushort)(d.RemainingCapacityAh * 100);

            result.AddRange([
                (byte)(packRaw >> 8), (byte)(packRaw & 0xFF),
                (byte)(currRaw >> 8), (byte)(currRaw & 0xFF),
                (byte)(socRaw  >> 8), (byte)(socRaw  & 0xFF),
                (byte)(remRaw  >> 8), (byte)(remRaw  & 0xFF),
            ]);

            return [.. result];
        }

        if (cid2 == SeplosProtocol.Cid2GetAlarmInfo)
        {
            return [
                d.Alarms.HasFlag(BmsAlarmFlags.CellOverVoltage)  ? (byte)0x01 : (byte)0x00,
                d.Alarms.HasFlag(BmsAlarmFlags.CellUnderVoltage) ? (byte)0x02 : (byte)0x00,
                0x00,
            ];
        }

        return null;
    }
}
