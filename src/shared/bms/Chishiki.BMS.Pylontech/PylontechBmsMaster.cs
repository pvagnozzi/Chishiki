// -----------------------------------------------------------------------------
// File:        PylontechBmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Pylontech BMS master — polls US2000/US3000/UP2500 over RS485.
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

/// <summary>Pylontech BMS master — polls US2000/US3000/UP2500 over RS485.</summary>
public sealed class PylontechBmsMaster : BmsMaster
{
    /// <summary>Initialises a new <see cref="PylontechBmsMaster"/>.</summary>
    public PylontechBmsMaster(
        IBmsTransport transport,
        BmsOptions? options = null,
        ILogger<PylontechBmsMaster>? logger = null)
        : base(transport, options, logger)
    {
    }

    /// <inheritdoc/>
    public override async Task<BmsSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var analog = await ReadAnalogValuesAsync(cancellationToken).ConfigureAwait(false);
        var alarmData = await ReadAlarmInfoAsync(cancellationToken).ConfigureAwait(false);
        var (alarms, protections) = ParseAlarms(alarmData);
        return BuildSnapshot(analog, alarms, protections);
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadCellVoltagesAsync(
        CancellationToken cancellationToken = default)
    {
        var data = await ReadAnalogValuesAsync(cancellationToken).ConfigureAwait(false);
        return ParseCellVoltages(data);
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadTemperaturesAsync(
        CancellationToken cancellationToken = default)
    {
        var data = await ReadAnalogValuesAsync(cancellationToken).ConfigureAwait(false);
        return ParseTemperatures(data);
    }

    /// <inheritdoc/>
    public override async Task<(BmsAlarmFlags Alarms, BmsProtectionFlags Protections)> ReadAlarmsAsync(
        CancellationToken cancellationToken = default)
    {
        var data = await ReadAlarmInfoAsync(cancellationToken).ConfigureAwait(false);
        return ParseAlarms(data);
    }

    /// <inheritdoc/>
    /// <remarks>Pylontech does not expose direct MOSFET control via the standard protocol.</remarks>
    public override Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <inheritdoc/>
    public override Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    #region Private Helpers

    /// <summary>Performs the read analog values async operation using the supplied arguments.</summary>
    /// <param name="ct">Token observed to cancel the operation.</param>
    /// <returns>The operation result as Task&lt;byte[]&gt;.</returns>
    private async Task<byte[]> ReadAnalogValuesAsync(CancellationToken ct)
    {
        var info = new byte[] { Options.DeviceAddress, 0x00 };
        var req = PylontechProtocol.BuildRequest(
            Options.DeviceAddress,
            PylontechProtocol.Cid1Battery,
            PylontechProtocol.Cid2GetAnalogValues,
            info);
        var raw = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        return PylontechProtocol.UnwrapResponse(raw, PylontechProtocol.Cid2GetAnalogValues);
    }

    /// <summary>Performs the read alarm info async operation using the supplied arguments.</summary>
    /// <param name="ct">Token observed to cancel the operation.</param>
    /// <returns>The operation result as Task&lt;byte[]&gt;.</returns>
    private async Task<byte[]> ReadAlarmInfoAsync(CancellationToken ct)
    {
        var info = new byte[] { Options.DeviceAddress, 0x00 };
        var req = PylontechProtocol.BuildRequest(
            Options.DeviceAddress,
            PylontechProtocol.Cid1Battery,
            PylontechProtocol.Cid2GetAlarmInfo,
            info);
        var raw = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        return PylontechProtocol.UnwrapResponse(raw, PylontechProtocol.Cid2GetAlarmInfo);
    }

    /// <summary>Performs the parse cell voltages operation using the supplied arguments.</summary>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as List&lt;float&gt;.</returns>
    private static List<float> ParseCellVoltages(byte[] data)
    {
        var result = new List<float>();
        if (data.Length < 2)
            return result;

        var cellCount = data[0];
        var offset = 1;

        for (var i = 0; i < cellCount && offset + 1 < data.Length; i++, offset += 2)
        {
            result.Add(PylontechProtocol.ReadCellVoltage(data[offset], data[offset + 1]));
        }

        return result;
    }

    /// <summary>Performs the parse temperatures operation using the supplied arguments.</summary>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as List&lt;float&gt;.</returns>
    private static List<float> ParseTemperatures(byte[] data)
    {
        var result = new List<float>();
        if (data.Length < 2)
            return result;

        var cellCount = data[0];
        var tempOffset = 1 + (cellCount * 2);
        if (tempOffset >= data.Length)
            return result;

        var tempCount = data[tempOffset++];
        for (var i = 0; i < tempCount && tempOffset + 1 < data.Length; i++, tempOffset += 2)
        {
            result.Add(PylontechProtocol.ReadTemperature(data[tempOffset], data[tempOffset + 1]));
        }

        return result;
    }

    /// <summary>Performs the build snapshot operation using the supplied arguments.</summary>
    /// <param name="analog">The analog argument.</param>
    /// <param name="alarms">The alarms argument.</param>
    /// <param name="protections">The protections argument.</param>
    /// <returns>The operation result as BmsSnapshot.</returns>
    private static BmsSnapshot BuildSnapshot(
        byte[] analog,
        BmsAlarmFlags alarms,
        BmsProtectionFlags protections)
    {
        var cells = ParseCellVoltages(analog);
        var temps = ParseTemperatures(analog);
        var cellCount = analog.Length > 0 ? analog[0] : 0;
        var tempCount = analog.Length > (cellCount * 2) + 1 ? analog[(cellCount * 2) + 1] : 0;
        var packOffset = 1 + (cellCount * 2) + 1 + (tempCount * 2);

        float packV = 0f, curr = 0f, soc = 0f, remainAh = 0f;

        if (packOffset + 7 < analog.Length)
        {
            packV = PylontechProtocol.ReadPackVoltage(analog[packOffset], analog[packOffset + 1]);
            curr = PylontechProtocol.ReadCurrent(analog[packOffset + 2], analog[packOffset + 3]);
            soc = PylontechProtocol.ReadSoc(analog[packOffset + 4], analog[packOffset + 5]);
            remainAh = PylontechProtocol.ReadCapacity(analog[packOffset + 6], analog[packOffset + 7]);
        }

        return new BmsSnapshot
        {
            Timestamp = DateTimeOffset.UtcNow,
            PackVoltageV = packV,
            PackCurrentA = curr,
            StateOfCharge = soc,
            RemainingCapacityAh = remainAh,
            CellVoltagesV = cells,
            TemperaturesC = temps,
            Alarms = alarms,
            Protections = protections,
        };
    }

    /// <summary>Performs the parse alarms operation using the supplied arguments.</summary>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as (BmsAlarmFlags Alarms, BmsProtectionFlags Protections).</returns>
    private static (BmsAlarmFlags Alarms, BmsProtectionFlags Protections) ParseAlarms(byte[] data)
    {
        var alarms = BmsAlarmFlags.None;
        var prot = BmsProtectionFlags.None;

        if (data.Length < 2)
            return (alarms, prot);

        if ((data[0] & 0x01) != 0)
            alarms |= BmsAlarmFlags.CellOverVoltage;
        if ((data[0] & 0x02) != 0)
            alarms |= BmsAlarmFlags.CellUnderVoltage;

        if (data.Length > 2)
        {
            if ((data[2] & 0x01) != 0)
                alarms |= BmsAlarmFlags.ChargeOverCurrent;
            if ((data[2] & 0x02) != 0)
                alarms |= BmsAlarmFlags.DischargeOverCurrent;
        }

        return (alarms, prot);
    }

    #endregion
}
