// -----------------------------------------------------------------------------
// File:        SeplosBmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Seplos BMS slave — responds to an inverter using the Seplos RS485 protocol.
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
        var req = await ReceiveRequestAsync(cancellationToken).ConfigureAwait(false);
        var (address, cid2, info) = SeplosProtocol.UnwrapRequest(req);
        if (info.Length != 1)
            return;
        var payload = BuildPayload(cid2, info[0]);
        if (payload is null)
            return;

        var response = SeplosProtocol.BuildRequest(
            address,
            SeplosProtocol.Cid1Read,
            SeplosProtocol.RtnOk,
            payload);

        await SendResponseAsync(response, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Performs the build payload operation using the supplied arguments.</summary>
    /// <param name="cid2">The cid2 argument.</param>
    /// <param name="group">The group argument.</param>
    /// <returns>The operation result as byte[]?.</returns>
    private byte[]? BuildPayload(byte cid2, byte group)
    {
        var d = Data;

        if (cid2 == SeplosProtocol.Cid2GetTelemetry)
        {
            var result = new List<byte> { 0, group };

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
                var raw = (ushort)((t * 10) + 2731);
                result.Add((byte)(raw >> 8));
                result.Add((byte)(raw & 0xFF));
            }

            var packRaw = (ushort)(d.PackVoltageV * 100);
            var currRaw = (short)(d.PackCurrentA * 100);
            var socRaw = (ushort)(d.StateOfCharge * 1000);
            var remRaw = (ushort)(d.RemainingCapacityAh * 100);
            var totalRaw = (ushort)(d.TotalCapacityAh * 100);
            var cycles = (ushort)d.CycleCount;
            var sohRaw = (ushort)(d.StateOfHealth * 1000);

            result.AddRange([
                (byte)(currRaw >> 8), (byte)(currRaw & 0xFF),
                (byte)(packRaw >> 8), (byte)(packRaw & 0xFF),
                (byte)(remRaw  >> 8), (byte)(remRaw  & 0xFF),
                10, 0, 0,
                (byte)(socRaw >> 8), (byte)(socRaw & 0xFF),
                (byte)(totalRaw >> 8), (byte)(totalRaw & 0xFF),
                (byte)(cycles >> 8), (byte)(cycles & 0xFF),
                (byte)(sohRaw >> 8), (byte)(sohRaw & 0xFF),
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            ]);

            return [.. result];
        }

        if (cid2 == SeplosProtocol.Cid2GetAlarmInfo)
        {
            var result = new List<byte> { 0, group, (byte)d.CellVoltagesV.Count };
            result.AddRange(new byte[d.CellVoltagesV.Count]);
            result.Add((byte)d.TemperaturesC.Count);
            result.AddRange(new byte[d.TemperaturesC.Count]);
            byte voltage = 0;
            if (d.Alarms.HasFlag(BmsAlarmFlags.CellOverVoltage))
                voltage |= 0x01;
            if (d.Alarms.HasFlag(BmsAlarmFlags.CellUnderVoltage))
                voltage |= 0x04;
            if (d.Protections.HasFlag(BmsProtectionFlags.CellOverVoltageProtection))
                voltage |= 0x02;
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
            byte temperature = 0;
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
            byte current = 0;
            if (d.Alarms.HasFlag(BmsAlarmFlags.ChargeOverCurrent))
                current |= 0x01;
            if (d.Protections.HasFlag(BmsProtectionFlags.ChargeOverCurrentProtection))
                current |= 0x02;
            if (d.Alarms.HasFlag(BmsAlarmFlags.DischargeOverCurrent))
                current |= 0x04;
            if (d.Protections.HasFlag(BmsProtectionFlags.DischargeOverCurrentProtection))
                current |= 0x08;
            if (d.Protections.HasFlag(BmsProtectionFlags.ShortCircuitProtection))
                current |= 0x20;
            result.AddRange([0, 0, 20, 0, voltage, temperature, 0, current]);
            result.AddRange(new byte[15]);
            return [.. result];
        }

        return null;
    }
}
