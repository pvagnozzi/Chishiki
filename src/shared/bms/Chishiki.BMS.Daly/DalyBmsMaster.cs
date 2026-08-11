// -----------------------------------------------------------------------------
// File:        DalyBmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Daly BMS master — polls all data from the Daly BMS over RS485.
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
/// Daly BMS master. Communicates with a Daly BMS over RS485 / UART using the
/// Daly binary protocol. Supports reading all standard data and writing MOSFET
/// and balancing states.
/// </summary>
public sealed class DalyBmsMaster : BmsMaster
{
    #region Constructor

    /// <summary>Initialises a new <see cref="DalyBmsMaster"/>.</summary>
    /// <param name="transport">Daly serial transport.</param>
    /// <param name="options">Optional polling options.</param>
    /// <param name="logger">Optional logger.</param>
    public DalyBmsMaster(
        IBmsTransport transport,
        BmsOptions? options = null,
        ILogger<DalyBmsMaster>? logger = null)
        : base(transport, options, logger)
    {
    }

    #endregion

    #region IBmsMaster — Full Snapshot

    /// <inheritdoc/>
    public override async Task<BmsSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var statusInfo  = await ReadStatusInfoRawAsync(cancellationToken).ConfigureAwait(false);
        var cellVoltages = await ReadCellVoltagesAsync(cancellationToken).ConfigureAwait(false);
        var temperatures = await ReadTemperaturesAsync(cancellationToken).ConfigureAwait(false);
        var cellInfo    = await ReadCellInfoRawAsync(cancellationToken).ConfigureAwait(false);
        var (alarms, protections) = await ReadAlarmsAsync(cancellationToken).ConfigureAwait(false);
        var mosfetInfo  = await ReadMosfetStatusRawAsync(cancellationToken).ConfigureAwait(false);

        // statusInfo: [packVoltHi][packVoltLo][gatherVoltHi][gatherVoltLo][currHi][currLo][socHi][socLo]
        var packVoltage = DalyProtocol.ReadPackVoltage(statusInfo[0], statusInfo[1]);
        var current     = DalyProtocol.ReadCurrent(statusInfo[4], statusInfo[5]);
        var soc         = DalyProtocol.ReadSoc(statusInfo[6], statusInfo[7]);

        // cellInfo: [maxCellVoltHi][maxCellVoltLo][minCellVoltHi][minCellVoltLo][maxTempHi][maxTempLo][minTempHi][minTempLo][remainCapHi][remainCapLo][?][?][cycleHi][cycleLo][totalCapHi][totalCapLo]
        var remainAh  = cellInfo.Length >= 10 ? DalyProtocol.ReadCapacity(cellInfo[8], cellInfo[9]) : 0f;
        var totalAh   = cellInfo.Length >= 16 ? DalyProtocol.ReadCapacity(cellInfo[14], cellInfo[15]) : 0f;
        var cycles    = cellInfo.Length >= 14 ? (cellInfo[12] << 8) | cellInfo[13] : 0;

        // mosfetInfo: [state][chargeFet][dischargeFet][?][?][?][?][?][?][?]
        var chargeFetOn    = mosfetInfo.Length >= 3 && mosfetInfo[1] == 0x01;
        var dischargeFetOn = mosfetInfo.Length >= 3 && mosfetInfo[2] == 0x01;

        return new BmsSnapshot
        {
            Timestamp         = DateTimeOffset.UtcNow,
            PackVoltageV      = packVoltage,
            PackCurrentA      = current,
            StateOfCharge     = soc,
            RemainingCapacityAh = remainAh,
            TotalCapacityAh   = totalAh,
            CycleCount        = cycles,
            CellVoltagesV     = cellVoltages,
            TemperaturesC     = temperatures,
            ChargeMosfetOn    = chargeFetOn,
            DischargeMosfetOn = dischargeFetOn,
            Alarms            = alarms,
            Protections       = protections,
        };
    }

    #endregion

    #region IBmsMaster — Targeted Reads

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadCellVoltagesAsync(
        CancellationToken cancellationToken = default)
    {
        var voltages = new List<float>();
        byte frameIndex = 1;

        while (true)
        {
            var request = DalyProtocol.BuildRequest(
                DalyProtocol.CmdReadCellVoltages,
                Options.DeviceAddress,
                data: [frameIndex]);

            var response = await SendWithRetryAsync(request, cancellationToken).ConfigureAwait(false);
            var data = DalyProtocol.UnwrapResponse(response, DalyProtocol.CmdReadCellVoltages);

            // Each response contains up to 3 cells × 2 bytes each (6 bytes).
            var cellsInFrame = 0;
            for (var i = 0; i + 1 < data.Length && cellsInFrame < 3; i += 2, cellsInFrame++)
            {
                var v = DalyProtocol.ReadCellVoltage(data[i], data[i + 1]);
                if (v < 0.1f) break; // padding zeros indicate no more cells
                voltages.Add(v);
            }

            if (cellsInFrame < 3) break; // last frame
            frameIndex++;
        }

        return voltages;
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadTemperaturesAsync(
        CancellationToken cancellationToken = default)
    {
        var request = DalyProtocol.BuildRequest(DalyProtocol.CmdReadTemperatures, Options.DeviceAddress);
        var response = await SendWithRetryAsync(request, cancellationToken).ConfigureAwait(false);
        var data = DalyProtocol.UnwrapResponse(response, DalyProtocol.CmdReadTemperatures);

        var temps = new List<float>();
        for (var i = 0; i + 1 < data.Length; i += 2)
        {
            temps.Add(DalyProtocol.ReadTemperature(data[i], data[i + 1]));
        }

        return temps;
    }

    /// <inheritdoc/>
    public override async Task<(BmsAlarmFlags Alarms, BmsProtectionFlags Protections)> ReadAlarmsAsync(
        CancellationToken cancellationToken = default)
    {
        var request = DalyProtocol.BuildRequest(DalyProtocol.CmdReadAlarms, Options.DeviceAddress);
        var response = await SendWithRetryAsync(request, cancellationToken).ConfigureAwait(false);
        var data = DalyProtocol.UnwrapResponse(response, DalyProtocol.CmdReadAlarms);

        var alarms = ParseAlarms(data);
        var protections = ParseProtections(data);
        return (alarms, protections);
    }

    #endregion

    #region IBmsMaster — Write Commands

    /// <inheritdoc/>
    public override async Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default)
    {
        var chargeOn    = (state & BmsMosfetState.ChargeOn) != 0;
        var dischargeOn = (state & BmsMosfetState.DischargeOn) != 0;

        var chargeData     = new byte[DalyProtocol.DefaultDataLen]; chargeData[7] = chargeOn ? (byte)0x01 : (byte)0x00;
        var dischargeData  = new byte[DalyProtocol.DefaultDataLen]; dischargeData[7] = dischargeOn ? (byte)0x01 : (byte)0x00;

        var chargeReq    = DalyProtocol.BuildRequest(DalyProtocol.CmdSetChargeMosfet, Options.DeviceAddress, chargeData);
        var dischargeReq = DalyProtocol.BuildRequest(DalyProtocol.CmdSetDischargeMosfet, Options.DeviceAddress, dischargeData);

        await SendWithRetryAsync(chargeReq, cancellationToken).ConfigureAwait(false);
        await SendWithRetryAsync(dischargeReq, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override async Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default)
    {
        var data = new byte[DalyProtocol.DefaultDataLen];
        data[7] = enable ? (byte)0x01 : (byte)0x00;
        var request = DalyProtocol.BuildRequest(DalyProtocol.CmdSetBalancing, Options.DeviceAddress, data);
        await SendWithRetryAsync(request, cancellationToken).ConfigureAwait(false);
    }

    #endregion

    #region Private Helpers

    private async Task<byte[]> ReadStatusInfoRawAsync(CancellationToken ct)
    {
        var req = DalyProtocol.BuildRequest(DalyProtocol.CmdReadStatusInfo, Options.DeviceAddress);
        var rsp = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        return DalyProtocol.UnwrapResponse(rsp, DalyProtocol.CmdReadStatusInfo);
    }

    private async Task<byte[]> ReadCellInfoRawAsync(CancellationToken ct)
    {
        var req = DalyProtocol.BuildRequest(DalyProtocol.CmdReadCellInfo, Options.DeviceAddress);
        var rsp = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        return DalyProtocol.UnwrapResponse(rsp, DalyProtocol.CmdReadCellInfo);
    }

    private async Task<byte[]> ReadMosfetStatusRawAsync(CancellationToken ct)
    {
        var req = DalyProtocol.BuildRequest(DalyProtocol.CmdReadMosfetStatus, Options.DeviceAddress);
        var rsp = await SendWithRetryAsync(req, ct).ConfigureAwait(false);
        return DalyProtocol.UnwrapResponse(rsp, DalyProtocol.CmdReadMosfetStatus);
    }

private static BmsAlarmFlags ParseAlarms(byte[] data)
    {
        if (data.Length < 7) return BmsAlarmFlags.None;
        var flags = BmsAlarmFlags.None;
        var b0 = data[0]; var b1 = data[1]; var b2 = data[2]; var b3 = data[3];

        if ((b0 & 0x01) != 0) flags |= BmsAlarmFlags.CellOverVoltage;
        if ((b0 & 0x02) != 0) flags |= BmsAlarmFlags.CellUnderVoltage;
        if ((b0 & 0x04) != 0) flags |= BmsAlarmFlags.PackOverVoltage;
        if ((b0 & 0x08) != 0) flags |= BmsAlarmFlags.PackUnderVoltage;
        if ((b1 & 0x01) != 0) flags |= BmsAlarmFlags.ChargeOverCurrent;
        if ((b1 & 0x02) != 0) flags |= BmsAlarmFlags.DischargeOverCurrent;
        if ((b1 & 0x04) != 0) flags |= BmsAlarmFlags.ChargingOverTemperature;
        if ((b1 & 0x08) != 0) flags |= BmsAlarmFlags.DischargingOverTemperature;
        if ((b2 & 0x01) != 0) flags |= BmsAlarmFlags.CellImbalance;
        if ((b2 & 0x02) != 0) flags |= BmsAlarmFlags.SocLow;
        return flags;
    }

    private static BmsProtectionFlags ParseProtections(byte[] data)
    {
        if (data.Length < 7) return BmsProtectionFlags.None;
        var flags = BmsProtectionFlags.None;
        var b4 = data[4]; var b5 = data[5]; var b6 = data[6];

        if ((b4 & 0x01) != 0) flags |= BmsProtectionFlags.CellOverVoltageProtection;
        if ((b4 & 0x02) != 0) flags |= BmsProtectionFlags.CellUnderVoltageProtection;
        if ((b4 & 0x04) != 0) flags |= BmsProtectionFlags.PackOverVoltageProtection;
        if ((b4 & 0x08) != 0) flags |= BmsProtectionFlags.PackUnderVoltageProtection;
        if ((b5 & 0x01) != 0) flags |= BmsProtectionFlags.ChargeOverCurrentProtection;
        if ((b5 & 0x02) != 0) flags |= BmsProtectionFlags.DischargeOverCurrentProtection;
        if ((b5 & 0x04) != 0) flags |= BmsProtectionFlags.ChargingOverTemperatureProtection;
        if ((b5 & 0x08) != 0) flags |= BmsProtectionFlags.DischargingOverTemperatureProtection;
        if ((b6 & 0x01) != 0) flags |= BmsProtectionFlags.ShortCircuitProtection;
        return flags;
    }

    #endregion
}
