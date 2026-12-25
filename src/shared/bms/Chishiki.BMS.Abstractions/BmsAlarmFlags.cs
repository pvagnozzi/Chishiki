// -----------------------------------------------------------------------------
// File:        BmsAlarmFlags.cs
// Author:      Piergiorgio Vagnozzi
// Description: [Flags] enum for BMS alarm conditions.
// Created:     2026-07-14
// Modified:    2026-08-10
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>Bitfield of BMS alarm conditions (level-1 warnings).</summary>
#pragma warning disable CA1711 // 'Flags' suffix is conventional for [Flags] enums
[Flags]
public enum BmsAlarmFlags : uint
{
    /// <summary>No alarms active.</summary>
    None = 0,
    /// <summary>Cell voltage too high.</summary>
    CellOverVoltage = 1 << 0,
    /// <summary>Cell voltage too low.</summary>
    CellUnderVoltage = 1 << 1,
    /// <summary>Pack voltage too high.</summary>
    PackOverVoltage = 1 << 2,
    /// <summary>Pack voltage too low.</summary>
    PackUnderVoltage = 1 << 3,
    /// <summary>Charge current too high.</summary>
    ChargeOverCurrent = 1 << 4,
    /// <summary>Discharge current too high.</summary>
    DischargeOverCurrent = 1 << 5,
    /// <summary>Cell or environment temperature too high during charging.</summary>
    ChargingOverTemperature = 1 << 6,
    /// <summary>Cell or environment temperature too low during charging.</summary>
    ChargingUnderTemperature = 1 << 7,
    /// <summary>Cell or environment temperature too high during discharging.</summary>
    DischargingOverTemperature = 1 << 8,
    /// <summary>Cell or environment temperature too low during discharging.</summary>
    DischargingUnderTemperature = 1 << 9,
    /// <summary>State of charge below low warning threshold.</summary>
    SocLow = 1 << 10,
    /// <summary>Imbalance between cells detected.</summary>
    CellImbalance = 1 << 11,
    /// <summary>MOS temperature too high.</summary>
    MosOverTemperature = 1 << 12,
    /// <summary>Internal communication error.</summary>
    CommunicationError = 1 << 13,
    /// <summary>Full charge detected (used as informational flag by some BMS).</summary>
    FullCharge = 1 << 14,
}
