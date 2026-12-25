// -----------------------------------------------------------------------------
// File:        IBmsMaster.cs
// Author:      Piergiorgio Vagnozzi
// Description: BMS master (client) interface — polls BMS for data and sends commands.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>
/// BMS master that polls a battery management system over a serial connection.
/// One instance communicates with one BMS device.
/// </summary>
public interface IBmsMaster : IDisposable
{
    /// <summary>Gets the BMS protocol used by this master.</summary>
    BmsProtocol Protocol { get; }
    /// <summary>Gets whether the transport is connected.</summary>
    bool IsConnected { get; }

    /// <summary>Opens the serial connection to the BMS.</summary>
    Task ConnectAsync(CancellationToken cancellationToken = default);
    /// <summary>Closes the serial connection.</summary>
    Task DisconnectAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads a complete BMS snapshot (all measurements in one call).</summary>
    Task<BmsSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads only cell voltages.</summary>
    Task<IReadOnlyList<float>> ReadCellVoltagesAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads temperature sensor values.</summary>
    Task<IReadOnlyList<float>> ReadTemperaturesAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads active alarm and protection flags.</summary>
    Task<(BmsAlarmFlags Alarms, BmsProtectionFlags Protections)> ReadAlarmsAsync(CancellationToken cancellationToken = default);

    /// <summary>Sets the charge and/or discharge MOSFET state.</summary>
    Task SetMosfetStateAsync(BmsMosfetState state, CancellationToken cancellationToken = default);

    /// <summary>Enables or disables active cell balancing.</summary>
    Task SetBalancingAsync(bool enable, CancellationToken cancellationToken = default);
}
