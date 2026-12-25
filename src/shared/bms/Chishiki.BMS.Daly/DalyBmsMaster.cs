// -----------------------------------------------------------------------------
// File:        DalyBmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: Daly BMS master — polls all data from the Daly BMS over RS485.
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
/// Daly BMS master. Communicates with a Daly BMS over RS485 / UART using the
/// Daly binary protocol. Control commands are unavailable until their protocol
/// variants and acknowledgements have been verified.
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
        var statusInfo = await ReadStatusInfoRawAsync(cancellationToken).ConfigureAwait(false);
        var cellInfo = await ReadCellInfoRawAsync(cancellationToken).ConfigureAwait(false);
        var cellVoltages = await ReadCellVoltagesAsync(cellInfo[0], cancellationToken).ConfigureAwait(false);
        var temperatures = await ReadTemperaturesAsync(cellInfo[1], cancellationToken).ConfigureAwait(false);
        var (alarms, protections) = await ReadAlarmsAsync(cancellationToken).ConfigureAwait(false);
        var mosfetInfo = await ReadMosfetStatusRawAsync(cancellationToken).ConfigureAwait(false);

        // statusInfo: [packVoltHi][packVoltLo][gatherVoltHi][gatherVoltLo][currHi][currLo][socHi][socLo]
        var packVoltage = DalyProtocol.ReadPackVoltage(statusInfo[0], statusInfo[1]);
        var current = DalyProtocol.ReadCurrent(statusInfo[4], statusInfo[5]);
        var soc = DalyProtocol.ReadSoc(statusInfo[6], statusInfo[7]);

        if (mosfetInfo[1] > 1 || mosfetInfo[2] > 1)
            throw new BmsException(BmsProtocol.Daly, "Daly MOSFET status contains an invalid state.");

        var remainingMah = ((uint)mosfetInfo[4] << 24) | ((uint)mosfetInfo[5] << 16) |
            ((uint)mosfetInfo[6] << 8) | mosfetInfo[7];
        var chargeFetOn = mosfetInfo[1] == 0x01;
        var dischargeFetOn = mosfetInfo[2] == 0x01;

        return new BmsSnapshot
        {
            Timestamp = DateTimeOffset.UtcNow,
            PackVoltageV = packVoltage,
            PackCurrentA = current,
            StateOfCharge = soc,
            RemainingCapacityAh = remainingMah / 1000f,
            CellVoltagesV = cellVoltages,
            TemperaturesC = temperatures,
            ChargeMosfetOn = chargeFetOn,
            DischargeMosfetOn = dischargeFetOn,
            Alarms = alarms,
            Protections = protections,
        };
    }

    #endregion

    #region IBmsMaster — Targeted Reads

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadCellVoltagesAsync(
        CancellationToken cancellationToken = default)
    {
        var status = await ReadCellInfoRawAsync(cancellationToken).ConfigureAwait(false);
        return await ReadCellVoltagesAsync(status[0], cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadTemperaturesAsync(
        CancellationToken cancellationToken = default)
    {
        var status = await ReadCellInfoRawAsync(cancellationToken).ConfigureAwait(false);
        return await ReadTemperaturesAsync(status[1], cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override async Task<(BmsAlarmFlags Alarms, BmsProtectionFlags Protections)> ReadAlarmsAsync(
        CancellationToken cancellationToken = default)
    {
        var request = DalyProtocol.BuildRequest(DalyProtocol.CmdReadAlarms, DalyProtocol.HostAddress);
        var response = await SendWithRetryAsync(request, cancellationToken).ConfigureAwait(false);
        var data = DalyProtocol.UnwrapResponse(response, DalyProtocol.CmdReadAlarms);

        if (data.Length != DalyProtocol.DefaultDataLen)
            throw new BmsException(BmsProtocol.Daly, "Daly alarm response must contain eight data bytes.");
        if ((data[2] & 0xB0) != 0 || (data[3] & 0xFE) != 0 || (data[4] & 0xFC) != 0 ||
            (data[5] & 0x3F) != 0 || data[6] != 0 || data[7] != 0)
        {
            throw new BmsException(BmsProtocol.Daly, "Daly reported faults not represented by the alarm model.");
        }

        var alarms = ParseAlarms(data);
        var protections = ParseProtections(data);
        return (alarms, protections);
    }

    #endregion

    #region IBmsMaster — Write Commands

    /// <inheritdoc/>
    public override Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("MOSFET control is not supported by the current Daly implementation.");

    /// <inheritdoc/>
    public override Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Balancing control is not supported by the current Daly implementation.");

    #endregion

    #region Private Helpers

    /// <summary>Reads all reported cell voltages from the multi-frame response.</summary>
    /// <param name="count">The number of cells reported by the BMS.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The cell voltages in volts.</returns>
    private async Task<IReadOnlyList<float>> ReadCellVoltagesAsync(byte count, CancellationToken cancellationToken)
    {
        if (count is 0 or > 48)
            throw new BmsException(BmsProtocol.Daly, "Daly reported an invalid cell count.");

        var frames = await ReadFramesAsync(DalyProtocol.CmdReadCellVoltages, (count + 2) / 3, cancellationToken)
            .ConfigureAwait(false);
        var voltages = new List<float>(count);
        foreach (var frame in frames)
        {
            for (var i = 0; i < 3 && voltages.Count < count; i++)
                voltages.Add(DalyProtocol.ReadCellVoltage(frame[1 + (i * 2)], frame[2 + (i * 2)]));
        }
        return voltages;
    }

    /// <summary>Reads all reported sensor temperatures from the multi-frame response.</summary>
    /// <param name="count">The number of sensors reported by the BMS.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The sensor temperatures in degrees Celsius.</returns>
    private async Task<IReadOnlyList<float>> ReadTemperaturesAsync(byte count, CancellationToken cancellationToken)
    {
        if (count > 21)
            throw new BmsException(BmsProtocol.Daly, "Daly reported an invalid temperature sensor count.");
        if (count == 0)
            return [];

        var frames = await ReadFramesAsync(DalyProtocol.CmdReadTemperatures, (count + 6) / 7, cancellationToken)
            .ConfigureAwait(false);
        var temperatures = new List<float>(count);
        foreach (var frame in frames)
        {
            for (var i = 1; i <= 7 && temperatures.Count < count; i++)
                temperatures.Add(DalyProtocol.ReadTemperature(frame[i]));
        }
        return temperatures;
    }

    /// <summary>Validates every frame in a multi-frame response before returning its payloads.</summary>
    /// <param name="command">The Daly command.</param>
    /// <param name="count">The expected number of response frames.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The validated frame payloads in sequence.</returns>
    private async Task<List<byte[]>> ReadFramesAsync(byte command, int count, CancellationToken cancellationToken)
    {
        var request = DalyProtocol.BuildRequest(command, DalyProtocol.HostAddress);
        var response = await SendWithRetryAsync(request, cancellationToken).ConfigureAwait(false);
        const int frameLength = DalyProtocol.DefaultDataLen + 5;
        if (response.Length != count * frameLength)
            throw new BmsException(BmsProtocol.Daly, "Daly multi-frame response has an invalid length.");

        var frames = new List<byte[]>(count);
        var firstIndex = -1;
        for (var i = 0; i < count; i++)
        {
            var data = DalyProtocol.UnwrapResponse(response.AsSpan(i * frameLength, frameLength), command);
            if (data.Length != DalyProtocol.DefaultDataLen)
                throw new BmsException(BmsProtocol.Daly, "Daly multi-frame payload must contain eight bytes.");
            if (i == 0)
                firstIndex = data[0];
            if (firstIndex is not (0 or 1) || data[0] != firstIndex + i)
                throw new BmsException(BmsProtocol.Daly, "Daly multi-frame response is out of sequence.");
            frames.Add(data);
        }
        return frames;
    }

    /// <summary>Reads the pack voltage, current and state-of-charge payload.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The validated response payload.</returns>
    private async Task<byte[]> ReadStatusInfoRawAsync(CancellationToken cancellationToken)
    {
        var req = DalyProtocol.BuildRequest(DalyProtocol.CmdReadStatusInfo, DalyProtocol.HostAddress);
        var rsp = await SendWithRetryAsync(req, cancellationToken).ConfigureAwait(false);
        return UnwrapSingleResponse(rsp, DalyProtocol.CmdReadStatusInfo);
    }

    /// <summary>Reads the reported cell and sensor counts.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The validated response payload.</returns>
    private async Task<byte[]> ReadCellInfoRawAsync(CancellationToken cancellationToken)
    {
        var req = DalyProtocol.BuildRequest(DalyProtocol.CmdReadCellInfo, DalyProtocol.HostAddress);
        var rsp = await SendWithRetryAsync(req, cancellationToken).ConfigureAwait(false);
        return UnwrapSingleResponse(rsp, DalyProtocol.CmdReadCellInfo);
    }

    /// <summary>Reads the MOSFET status and remaining capacity payload.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The validated response payload.</returns>
    private async Task<byte[]> ReadMosfetStatusRawAsync(CancellationToken cancellationToken)
    {
        var req = DalyProtocol.BuildRequest(DalyProtocol.CmdReadMosfetStatus, DalyProtocol.HostAddress);
        var rsp = await SendWithRetryAsync(req, cancellationToken).ConfigureAwait(false);
        return UnwrapSingleResponse(rsp, DalyProtocol.CmdReadMosfetStatus);
    }

    /// <summary>Validates a single eight-byte Daly response payload.</summary>
    /// <param name="response">The raw response frame.</param>
    /// <param name="command">The expected command.</param>
    /// <returns>The validated payload.</returns>
    private static byte[] UnwrapSingleResponse(byte[] response, byte command)
    {
        var data = DalyProtocol.UnwrapResponse(response, command);
        return data.Length != DalyProtocol.DefaultDataLen
            ? throw new BmsException(BmsProtocol.Daly, "Daly response must contain eight data bytes.")
            : data;
    }

    /// <summary>Decodes supported Daly level-one alarms.</summary>
    /// <param name="data">The validated alarm payload.</param>
    /// <returns>The supported alarm flags.</returns>
    private static BmsAlarmFlags ParseAlarms(byte[] data)
    {
        var flags = BmsAlarmFlags.None;
        if ((data[0] & 0x01) != 0)
            flags |= BmsAlarmFlags.CellOverVoltage;
        if ((data[0] & 0x04) != 0)
            flags |= BmsAlarmFlags.CellUnderVoltage;
        if ((data[0] & 0x10) != 0)
            flags |= BmsAlarmFlags.PackOverVoltage;
        if ((data[0] & 0x40) != 0)
            flags |= BmsAlarmFlags.PackUnderVoltage;
        if ((data[1] & 0x01) != 0)
            flags |= BmsAlarmFlags.ChargingOverTemperature;
        if ((data[1] & 0x04) != 0)
            flags |= BmsAlarmFlags.ChargingUnderTemperature;
        if ((data[1] & 0x10) != 0)
            flags |= BmsAlarmFlags.DischargingOverTemperature;
        if ((data[1] & 0x40) != 0)
            flags |= BmsAlarmFlags.DischargingUnderTemperature;
        if ((data[2] & 0x01) != 0)
            flags |= BmsAlarmFlags.ChargeOverCurrent;
        if ((data[2] & 0x04) != 0)
            flags |= BmsAlarmFlags.DischargeOverCurrent;
        if ((data[2] & 0x40) != 0)
            flags |= BmsAlarmFlags.SocLow;
        if ((data[3] & 0x01) != 0)
            flags |= BmsAlarmFlags.CellImbalance;
        if ((data[4] & 0x03) != 0)
            flags |= BmsAlarmFlags.MosOverTemperature;
        if ((data[5] & 0xC0) != 0)
            flags |= BmsAlarmFlags.CommunicationError;
        return flags;
    }

    /// <summary>Decodes supported Daly level-two protections.</summary>
    /// <param name="data">The validated alarm payload.</param>
    /// <returns>The supported protection flags.</returns>
    private static BmsProtectionFlags ParseProtections(byte[] data)
    {
        var flags = BmsProtectionFlags.None;
        if ((data[0] & 0x02) != 0)
            flags |= BmsProtectionFlags.CellOverVoltageProtection;
        if ((data[0] & 0x08) != 0)
            flags |= BmsProtectionFlags.CellUnderVoltageProtection;
        if ((data[0] & 0x20) != 0)
            flags |= BmsProtectionFlags.PackOverVoltageProtection;
        if ((data[0] & 0x80) != 0)
            flags |= BmsProtectionFlags.PackUnderVoltageProtection;
        if ((data[1] & 0x02) != 0)
            flags |= BmsProtectionFlags.ChargingOverTemperatureProtection;
        if ((data[1] & 0x08) != 0)
            flags |= BmsProtectionFlags.ChargingUnderTemperatureProtection;
        if ((data[1] & 0x20) != 0)
            flags |= BmsProtectionFlags.DischargingOverTemperatureProtection;
        if ((data[1] & 0x80) != 0)
            flags |= BmsProtectionFlags.DischargingUnderTemperatureProtection;
        if ((data[2] & 0x02) != 0)
            flags |= BmsProtectionFlags.ChargeOverCurrentProtection;
        if ((data[2] & 0x08) != 0)
            flags |= BmsProtectionFlags.DischargeOverCurrentProtection;
        return flags;
    }

    #endregion
}
