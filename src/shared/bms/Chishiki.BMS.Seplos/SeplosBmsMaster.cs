// -----------------------------------------------------------------------------
// File:        SeplosBmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Seplos BMS master over RS485.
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
        var tele = await ReadTelemetryAsync(cancellationToken).ConfigureAwait(false);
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
    public override Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("MOSFET control is not supported by the Seplos v2 implementation.");

    /// <inheritdoc/>
    public override Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Balancing control is not supported by the Seplos v2 implementation.");

    /// <summary>Performs the read telemetry async operation using the supplied arguments.</summary>
    /// <param name="ct">Token observed to cancel the operation.</param>
    /// <returns>The operation result as Task&lt;byte[]&gt;.</returns>
    private async Task<byte[]> ReadTelemetryAsync(CancellationToken ct)
    {
        var info = new byte[] { Options.DeviceAddress };
        var req = SeplosProtocol.BuildRequest(Options.DeviceAddress, SeplosProtocol.Cid1Read, SeplosProtocol.Cid2GetTelemetry, info);
        var raw = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        var data = SeplosProtocol.UnwrapResponse(raw, SeplosProtocol.Cid2GetTelemetry, Options.DeviceAddress);
        ValidateGroup(data, Options.DeviceAddress);
        return data;
    }

    /// <summary>Performs the read alarm info async operation using the supplied arguments.</summary>
    /// <param name="ct">Token observed to cancel the operation.</param>
    /// <returns>The operation result as Task&lt;byte[]&gt;.</returns>
    private async Task<byte[]> ReadAlarmInfoAsync(CancellationToken ct)
    {
        var info = new byte[] { Options.DeviceAddress };
        var req = SeplosProtocol.BuildRequest(Options.DeviceAddress, SeplosProtocol.Cid1Read, SeplosProtocol.Cid2GetAlarmInfo, info);
        var raw = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        var data = SeplosProtocol.UnwrapResponse(raw, SeplosProtocol.Cid2GetAlarmInfo, Options.DeviceAddress);
        ValidateGroup(data, Options.DeviceAddress);
        return data;
    }

    /// <summary>Rejects responses for a different battery group.</summary>
    private static void ValidateGroup(byte[] data, byte expectedGroup)
    {
        if (data.Length < 2 || data[1] != expectedGroup)
            throw new BmsException(BmsProtocol.Seplos, "Response battery group does not match the request.");
    }

    /// <summary>Performs the parse cell voltages operation using the supplied arguments.</summary>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as List&lt;float&gt;.</returns>
    private static List<float> ParseCellVoltages(byte[] data)
    {
        var result = new List<float>();
        if (data.Length < 3)
            throw new BmsException(BmsProtocol.Seplos, "Telemetry header is truncated.");
        var cellCount = data[2];
        var offset = 3;
        if (data.Length < offset + (cellCount * 2) + 1)
            throw new BmsException(BmsProtocol.Seplos, "Cell voltage data is truncated.");
        for (var i = 0; i < cellCount; i++, offset += 2)
            result.Add(SeplosProtocol.ReadCellVoltage(data[offset], data[offset + 1]));
        return result;
    }

    /// <summary>Performs the parse temperatures operation using the supplied arguments.</summary>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as List&lt;float&gt;.</returns>
    private static List<float> ParseTemperatures(byte[] data)
    {
        var result = new List<float>();
        _ = ParseCellVoltages(data);
        var offset = 3 + (data[2] * 2);
        var tempCount = data[offset++];
        if (data.Length < offset + (tempCount * 2))
            throw new BmsException(BmsProtocol.Seplos, "Temperature data is truncated.");
        for (var i = 0; i < tempCount; i++, offset += 2)
            result.Add(SeplosProtocol.ReadTemperature(data[offset], data[offset + 1]));
        return result;
    }

    /// <summary>Performs the build snapshot operation using the supplied arguments.</summary>
    /// <param name="tele">The tele argument.</param>
    /// <param name="alarms">The alarms argument.</param>
    /// <param name="prot">The prot argument.</param>
    /// <returns>The operation result as BmsSnapshot.</returns>
    private static BmsSnapshot BuildSnapshot(byte[] tele, BmsAlarmFlags alarms, BmsProtectionFlags prot)
    {
        var cells = ParseCellVoltages(tele);
        var temps = ParseTemperatures(tele);
        var offset = 3 + (tele[2] * 2);
        offset += 1 + (tele[offset] * 2);
        if (tele.Length < offset + 17 || tele[offset + 6] < 5)
            throw new BmsException(BmsProtocol.Seplos, "Telemetry measurements are truncated.");
        var curr = SeplosProtocol.ReadCurrent(tele[offset], tele[offset + 1]);
        var packV = SeplosProtocol.ReadPackVoltage(tele[offset + 2], tele[offset + 3]);
        var remAh = SeplosProtocol.ReadCapacity(tele[offset + 4], tele[offset + 5]);
        var soc = SeplosProtocol.ReadSoc(tele[offset + 9], tele[offset + 10]);
        var totalAh = SeplosProtocol.ReadCapacity(tele[offset + 11], tele[offset + 12]);
        var cycles = (tele[offset + 13] << 8) | tele[offset + 14];
        var soh = SeplosProtocol.ReadSoc(tele[offset + 15], tele[offset + 16]);
        return new BmsSnapshot
        {
            Timestamp = DateTimeOffset.UtcNow,
            PackVoltageV = packV,
            PackCurrentA = curr,
            StateOfCharge = soc,
            StateOfHealth = soh,
            RemainingCapacityAh = remAh,
            TotalCapacityAh = totalAh,
            CycleCount = cycles,
            CellVoltagesV = cells,
            TemperaturesC = temps,
            Alarms = alarms,
            Protections = prot,
        };
    }

    /// <summary>Performs the parse alarms operation using the supplied arguments.</summary>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as (BmsAlarmFlags Alarms, BmsProtectionFlags Prot).</returns>
    private static (BmsAlarmFlags Alarms, BmsProtectionFlags Prot) ParseAlarms(byte[] data)
    {
        var alarms = BmsAlarmFlags.None;
        var prot = BmsProtectionFlags.None;
        if (data.Length < 3)
            throw new BmsException(BmsProtocol.Seplos, "Alarm header is truncated.");
        var offset = 3 + data[2];
        if (offset >= data.Length)
            throw new BmsException(BmsProtocol.Seplos, "Cell alarm data is truncated.");
        offset += 1 + data[offset];
        if (data.Length < offset + 8 || data[offset + 2] < 5 ||
            data.Length < offset + 3 + data[offset + 2])
        {
            throw new BmsException(BmsProtocol.Seplos, "Alarm flags are truncated.");
        }

        var voltage = data[offset + 4];
        var temperature = data[offset + 5];
        var current = data[offset + 7];
        if ((voltage & 0x01) != 0)
            alarms |= BmsAlarmFlags.CellOverVoltage;
        if ((voltage & 0x02) != 0)
            prot |= BmsProtectionFlags.CellOverVoltageProtection;
        if ((voltage & 0x04) != 0)
            alarms |= BmsAlarmFlags.CellUnderVoltage;
        if ((voltage & 0x08) != 0)
            prot |= BmsProtectionFlags.CellUnderVoltageProtection;
        if ((voltage & 0x10) != 0)
            alarms |= BmsAlarmFlags.PackOverVoltage;
        if ((voltage & 0x20) != 0)
            prot |= BmsProtectionFlags.PackOverVoltageProtection;
        if ((voltage & 0x40) != 0)
            alarms |= BmsAlarmFlags.PackUnderVoltage;
        if ((voltage & 0x80) != 0)
            prot |= BmsProtectionFlags.PackUnderVoltageProtection;
        if ((temperature & 0x01) != 0)
            alarms |= BmsAlarmFlags.ChargingOverTemperature;
        if ((temperature & 0x02) != 0)
            prot |= BmsProtectionFlags.ChargingOverTemperatureProtection;
        if ((temperature & 0x04) != 0)
            alarms |= BmsAlarmFlags.ChargingUnderTemperature;
        if ((temperature & 0x08) != 0)
            prot |= BmsProtectionFlags.ChargingUnderTemperatureProtection;
        if ((temperature & 0x10) != 0)
            alarms |= BmsAlarmFlags.DischargingOverTemperature;
        if ((temperature & 0x20) != 0)
            prot |= BmsProtectionFlags.DischargingOverTemperatureProtection;
        if ((temperature & 0x40) != 0)
            alarms |= BmsAlarmFlags.DischargingUnderTemperature;
        if ((temperature & 0x80) != 0)
            prot |= BmsProtectionFlags.DischargingUnderTemperatureProtection;
        if ((current & 0x01) != 0)
            alarms |= BmsAlarmFlags.ChargeOverCurrent;
        if ((current & 0x02) != 0)
            prot |= BmsProtectionFlags.ChargeOverCurrentProtection;
        if ((current & 0x04) != 0)
            alarms |= BmsAlarmFlags.DischargeOverCurrent;
        if ((current & 0x08) != 0)
            prot |= BmsProtectionFlags.DischargeOverCurrentProtection;
        if ((current & 0x20) != 0)
            prot |= BmsProtectionFlags.ShortCircuitProtection;
        return (alarms, prot);
    }
}
