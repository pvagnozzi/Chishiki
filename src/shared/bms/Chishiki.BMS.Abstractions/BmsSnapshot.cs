// -----------------------------------------------------------------------------
// File:        BmsSnapshot.cs
// Author:      Piergiorgio Vagnozzi
// Description: Immutable snapshot of full BMS state at a point in time.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>
/// Immutable, transport-agnostic snapshot of the complete BMS state.
/// All physical quantities use SI units: volts, amperes, ampere-hours, watts, °C.
/// </summary>
public sealed record BmsSnapshot
{
    #region Timestamp
    /// <summary>UTC instant when this snapshot was captured.</summary>
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    #endregion

    #region Pack-level measurements
    /// <summary>Total pack voltage in volts.</summary>
    public float PackVoltageV { get; init; }
    /// <summary>Pack current in amperes. Positive = charging, negative = discharging.</summary>
    public float PackCurrentA { get; init; }
    /// <summary>Instantaneous power in watts (derived from voltage × current).</summary>
    public float PackPowerW => PackVoltageV * PackCurrentA;
    #endregion

    #region Capacity and state
    /// <summary>State of charge, 0.0 (empty) … 1.0 (full).</summary>
    public float StateOfCharge { get; init; }
    /// <summary>State of health, 0.0 (dead) … 1.0 (new). Not all BMS report this.</summary>
    public float StateOfHealth { get; init; } = 1f;
    /// <summary>Remaining usable capacity in ampere-hours.</summary>
    public float RemainingCapacityAh { get; init; }
    /// <summary>Rated total capacity in ampere-hours.</summary>
    public float TotalCapacityAh { get; init; }
    /// <summary>Full charge / discharge cycle count.</summary>
    public int CycleCount { get; init; }
    #endregion

    #region Cell-level measurements
    /// <summary>Individual cell voltages in volts, indexed 0 … N-1.</summary>
    public IReadOnlyList<float> CellVoltagesV { get; init; } = [];
    /// <summary>Temperature sensor readings in °C, indexed 0 … M-1.</summary>
    public IReadOnlyList<float> TemperaturesC { get; init; } = [];
    /// <summary>Per-cell balance-active flags, same length as <see cref="CellVoltagesV"/>.</summary>
    public IReadOnlyList<bool> CellBalancing { get; init; } = [];
    #endregion

    #region Limits
    /// <summary>Maximum charge current allowed by the BMS in amperes.</summary>
    public float MaxChargeCurrentA { get; init; }
    /// <summary>Maximum discharge current allowed by the BMS in amperes.</summary>
    public float MaxDischargeCurrentA { get; init; }
    /// <summary>Maximum charge voltage in volts.</summary>
    public float MaxChargeVoltageV { get; init; }
    /// <summary>Minimum discharge cut-off voltage in volts.</summary>
    public float MinDischargeVoltageV { get; init; }
    #endregion

    #region Control state
    /// <summary>Whether the charge MOSFET is currently on.</summary>
    public bool ChargeMosfetOn { get; init; }
    /// <summary>Whether the discharge MOSFET is currently on.</summary>
    public bool DischargeMosfetOn { get; init; }
    /// <summary>Whether active cell balancing is running.</summary>
    public bool BalancingActive { get; init; }
    #endregion

    #region Alarms and protections
    /// <summary>Active level-1 alarm conditions (warnings).</summary>
    public BmsAlarmFlags Alarms { get; init; }
    /// <summary>Active level-2 protection-trip conditions (FET shut-off).</summary>
    public BmsProtectionFlags Protections { get; init; }
    #endregion

    #region Computed helpers
    /// <summary>Highest single cell voltage in volts.</summary>
    public float CellVoltageMaxV => CellVoltagesV.Count > 0 ? CellVoltagesV.Max() : 0f;
    /// <summary>Lowest single cell voltage in volts.</summary>
    public float CellVoltageMinV => CellVoltagesV.Count > 0 ? CellVoltagesV.Min() : 0f;
    /// <summary>Voltage delta between highest and lowest cell.</summary>
    public float CellVoltageDeltaV => CellVoltageMaxV - CellVoltageMinV;
    /// <summary>Highest temperature reading in °C.</summary>
    public float TemperatureMaxC => TemperaturesC.Count > 0 ? TemperaturesC.Max() : 0f;
    #endregion
}
