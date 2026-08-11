// -----------------------------------------------------------------------------
// File:        SeplosBmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Seplos BMS master over RS485.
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

/// <summary>Seplos BMS master over RS485.</summary>
public sealed class SeplosBmsMaster : BmsMaster
{
    /// <summary>Initialises a new <see cref="SeplosBmsMaster"/>.</summary>
    /// <param name="transport">The protocol transport.</param>
    /// <param name="options">Optional polling options.</param>
    /// <param name="logger">Optional logger.</param>
    public SeplosBmsMaster(IBmsTransport transport, BmsOptions? options = null, ILogger<SeplosBmsMaster>? logger = null)
        : base(transport, options, logger) { }

    /// <inheritdoc/>
    public override async Task<BmsSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var tele  = await ReadTelemetryAsync(cancellationToken).ConfigureAwait(false);
        var alarm = await ReadAlarmInfoAsync(cancellationToken).ConfigureAwait(false);
        var (alarms, prot) = ParseAlarms(alarm);
        return BuildSnapshot(tele, alarms, prot);
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadCellVoltagesAsync(CancellationToken cancellationToken = default)
    {
        var tele = await ReadTelemetryAsync(cancellationToken).ConfigureAwait(false);
        return ParseCellVoltages(tele);
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadTemperaturesAsync(CancellationToken cancellationToken = default)
    {
        var tele = await ReadTelemetryAsync(cancellationToken).ConfigureAwait(false);
        return ParseTemperatures(tele);
    }

    /// <inheritdoc/>
    public override async Task<(BmsAlarmFlags Alarms, BmsProtectionFlags Protections)> ReadAlarmsAsync(CancellationToken cancellationToken = default)
    {
        var alarm = await ReadAlarmInfoAsync(cancellationToken).ConfigureAwait(false);
        return ParseAlarms(alarm);
    }

    /// <inheritdoc/>
    public override async Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default)
    {
        var chargeOn    = (state & BmsMosfetState.ChargeOn) != 0 ? (byte)0x01 : (byte)0x00;
        var dischargeOn = (state & BmsMosfetState.DischargeOn) != 0 ? (byte)0x01 : (byte)0x00;
        var info = new byte[] { Options.DeviceAddress, chargeOn, dischargeOn };
        var req  = SeplosProtocol.BuildRequest(Options.DeviceAddress, SeplosProtocol.Cid1Read, SeplosProtocol.Cid2SetMosfet, info);
        await SendWithRetryAsync(req, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default)
        => Task.CompletedTask; // Seplos balancing is automatic

    private async Task<byte[]> ReadTelemetryAsync(CancellationToken ct)
    {
        var info = new byte[] { Options.DeviceAddress };
        var req = SeplosProtocol.BuildRequest(Options.DeviceAddress, SeplosProtocol.Cid1Read, SeplosProtocol.Cid2GetTelemetry, info);
        var raw = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        return SeplosProtocol.UnwrapResponse(raw, SeplosProtocol.Cid2GetTelemetry);
    }

    private async Task<byte[]> ReadAlarmInfoAsync(CancellationToken ct)
    {
        var info = new byte[] { Options.DeviceAddress };
        var req = SeplosProtocol.BuildRequest(Options.DeviceAddress, SeplosProtocol.Cid1Read, SeplosProtocol.Cid2GetAlarmInfo, info);
        var raw = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        return SeplosProtocol.UnwrapResponse(raw, SeplosProtocol.Cid2GetAlarmInfo);
    }

    private static List<float> ParseCellVoltages(byte[] data)
    {
        var result = new List<float>();
        if (data.Length < 2) return result;
        var cellCount = data[0]; int offset = 1;
        for (var i = 0; i < cellCount && offset + 1 < data.Length; i++, offset += 2)
            result.Add(SeplosProtocol.ReadCellVoltage(data[offset], data[offset + 1]));
        return result;
    }

    private static List<float> ParseTemperatures(byte[] data)
    {
        var result = new List<float>();
        var cellCount = data.Length > 0 ? data[0] : 0;
        var offset = 1 + cellCount * 2;
        if (offset >= data.Length) return result;
        var tempCount = data[offset++];
        for (var i = 0; i < tempCount && offset + 1 < data.Length; i++, offset += 2)
            result.Add(SeplosProtocol.ReadTemperature(data[offset], data[offset + 1]));
        return result;
    }

    private static BmsSnapshot BuildSnapshot(byte[] tele, BmsAlarmFlags alarms, BmsProtectionFlags prot)
    {
        var cells = ParseCellVoltages(tele);
        var temps = ParseTemperatures(tele);
        var cellCount = tele.Length > 0 ? tele[0] : 0;
        var tempCount = tele.Length > cellCount * 2 + 1 ? tele[cellCount * 2 + 1] : 0;
        var packOffset = 1 + cellCount * 2 + 1 + tempCount * 2;
        float packV = 0, curr = 0, soc = 0, remAh = 0;
        if (packOffset + 7 < tele.Length)
        {
            packV = SeplosProtocol.ReadPackVoltage(tele[packOffset], tele[packOffset + 1]);
            curr  = SeplosProtocol.ReadCurrent(tele[packOffset + 2], tele[packOffset + 3]);
            soc   = SeplosProtocol.ReadSoc(tele[packOffset + 4], tele[packOffset + 5]);
            remAh = SeplosProtocol.ReadCapacity(tele[packOffset + 6], tele[packOffset + 7]);
        }
        return new BmsSnapshot
        {
            Timestamp           = DateTimeOffset.UtcNow,
            PackVoltageV        = packV,
            PackCurrentA        = curr,
            StateOfCharge       = soc,
            RemainingCapacityAh = remAh,
            CellVoltagesV       = cells,
            TemperaturesC       = temps,
            Alarms              = alarms,
            Protections         = prot,
        };
    }

    private static (BmsAlarmFlags Alarms, BmsProtectionFlags Prot) ParseAlarms(byte[] data)
    {
        var alarms = BmsAlarmFlags.None;
        var prot   = BmsProtectionFlags.None;
        if (data.Length < 1) return (alarms, prot);
        if ((data[0] & 0x01) != 0) alarms |= BmsAlarmFlags.CellOverVoltage;
        if ((data[0] & 0x02) != 0) alarms |= BmsAlarmFlags.CellUnderVoltage;
        if (data.Length > 2 && (data[2] & 0x01) != 0) alarms |= BmsAlarmFlags.ChargeOverCurrent;
        return (alarms, prot);
    }
}
