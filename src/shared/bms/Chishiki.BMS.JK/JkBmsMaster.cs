// -----------------------------------------------------------------------------
// File:        JkBmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: JK (Jikong) BMS master.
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

namespace Chishiki.BMS.JK;

/// <summary>JK (Jikong) BMS master over RS485 or BLE-serial bridge.</summary>
public sealed class JkBmsMaster : BmsMaster
{
    /// <summary>Initialises a new <see cref="JkBmsMaster"/>.</summary>
    /// <param name="transport">The protocol transport.</param>
    /// <param name="options">Optional polling options.</param>
    /// <param name="logger">Optional logger.</param>
    public JkBmsMaster(IBmsTransport transport, BmsOptions? options = null, ILogger<JkBmsMaster>? logger = null)
        : base(transport, options, logger) { }

    /// <inheritdoc/>
    public override async Task<BmsSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var req = JkProtocol.BuildRequest(JkProtocol.CmdGetBmsInfo, source: JkProtocol.SourceRs485);
        var raw = await SendWithRetryAsync(req, cancellationToken).ConfigureAwait(false);
        var data = JkProtocol.UnwrapResponse(raw, JkProtocol.CmdGetBmsInfo);
        return ParseJkData(data);
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadCellVoltagesAsync(CancellationToken cancellationToken = default)
    {
        var snap = await ReadSnapshotAsync(cancellationToken);
        return snap.CellVoltagesV;
    }

    /// <inheritdoc/>
    public override async Task<IReadOnlyList<float>> ReadTemperaturesAsync(CancellationToken cancellationToken = default)
    {
        var snap = await ReadSnapshotAsync(cancellationToken);
        return snap.TemperaturesC;
    }

    /// <inheritdoc/>
    public override async Task<(BmsAlarmFlags Alarms, BmsProtectionFlags Protections)> ReadAlarmsAsync(CancellationToken cancellationToken = default)
    {
        var snap = await ReadSnapshotAsync(cancellationToken);
        return (snap.Alarms, snap.Protections);
    }

    /// <inheritdoc/>
    public override Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default)
    {
        // JK uses register writes via CmdSetValue — build appropriately
        // Charge MOS register: 0x1D, Discharge MOS: 0x1E, value 0x00=off 0x01=on
        var chargeOn = (state & BmsMosfetState.ChargeOn) != 0;
        var dischargeOn = (state & BmsMosfetState.DischargeOn) != 0;
        var tasks = new List<Task>();
        tasks.Add(SetRegisterAsync(0x1D, chargeOn ? (byte)0x01 : (byte)0x00, cancellationToken));
        tasks.Add(SetRegisterAsync(0x1E, dischargeOn ? (byte)0x01 : (byte)0x00, cancellationToken));
        return Task.WhenAll(tasks);
    }

    /// <inheritdoc/>
    public override Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default)
        => SetRegisterAsync(0x2C, enable ? (byte)0x01 : (byte)0x00, cancellationToken);

    /// <summary>Performs the set register async operation using the supplied arguments.</summary>
    /// <param name="register">The register argument.</param>
    /// <param name="value">The value argument.</param>
    /// <param name="ct">Token observed to cancel the operation.</param>
    /// <returns>The operation result as Task.</returns>
    private async Task SetRegisterAsync(byte register, byte value, CancellationToken ct)
    {
        var data = new byte[] { 0x00, register, value };
        var req = JkProtocol.BuildRequest(JkProtocol.CmdSetValue, data, source: JkProtocol.SourceRs485);
        await SendWithRetryAsync(req, ct).ConfigureAwait(false);
    }

    /// <summary>Performs the parse jk data operation using the supplied arguments.</summary>
    /// <param name="data">The data argument.</param>
    /// <returns>The operation result as BmsSnapshot.</returns>
    private static BmsSnapshot ParseJkData(byte[] data)
    {
        if (data.Length < 10)
            return new BmsSnapshot();
        // JK BMS info frame contains cells then pack info
        // Simplified: parse first cells, then pack voltage / current / SOC
        var offset = 0;
        var cellCount = data.Length > 0 ? (int)data[offset++] : 0;
        var cells = new List<float>();
        for (var i = 0; i < cellCount && offset + 1 < data.Length; i++, offset += 2)
            cells.Add(JkProtocol.ReadCellVoltage(data[offset], data[offset + 1]));

        float packV = 0, curr = 0, soc = 0;
        if (offset + 8 < data.Length)
        {
            packV = JkProtocol.ReadPackVoltage(data[offset], data[offset + 1], data[offset + 2], data[offset + 3]);
            curr = JkProtocol.ReadCurrent(data[offset + 4], data[offset + 5], data[offset + 6], data[offset + 7]);
            offset += 8;
        }
        if (offset + 1 < data.Length)
            soc = JkProtocol.ReadSoc(data[offset]);

        return new BmsSnapshot
        {
            Timestamp = DateTimeOffset.UtcNow,
            PackVoltageV = packV,
            PackCurrentA = curr,
            StateOfCharge = soc,
            CellVoltagesV = cells,
        };
    }
}
