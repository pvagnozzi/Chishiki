// -----------------------------------------------------------------------------
// File:        BmsProtectionFlags.cs
// Author:      Piergiorgio Vagnozzi
// Description: [Flags] enum for BMS protection-trip conditions.
// Created:     2026-07-14
// Modified:    2026-08-10
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>Bitfield of active BMS protection trips (level-2 — FET shut-off).</summary>
#pragma warning disable CA1711 // 'Flags' suffix is conventional for [Flags] enums
[Flags]
public enum BmsProtectionFlags : uint
{
    /// <summary>No protections active.</summary>
    None = 0,
    /// <summary>Cell voltage too high (protection trip).</summary>
    CellOverVoltageProtection    = 1 << 0,
    /// <summary>Cell voltage too low (protection trip).</summary>
    CellUnderVoltageProtection   = 1 << 1,
    /// <summary>Pack voltage too high (protection trip).</summary>
    PackOverVoltageProtection    = 1 << 2,
    /// <summary>Pack voltage too low (protection trip).</summary>
    PackUnderVoltageProtection   = 1 << 3,
    /// <summary>Charge current too high (protection trip).</summary>
    ChargeOverCurrentProtection  = 1 << 4,
    /// <summary>Discharge current too high (protection trip).</summary>
    DischargeOverCurrentProtection = 1 << 5,
    /// <summary>Temperature too high during charging (protection trip).</summary>
    ChargingOverTemperatureProtection  = 1 << 6,
    /// <summary>Temperature too low during charging (protection trip).</summary>
    ChargingUnderTemperatureProtection = 1 << 7,
    /// <summary>Temperature too high during discharging (protection trip).</summary>
    DischargingOverTemperatureProtection  = 1 << 8,
    /// <summary>Temperature too low during discharging (protection trip).</summary>
    DischargingUnderTemperatureProtection = 1 << 9,
    /// <summary>Short circuit detected (protection trip).</summary>
    ShortCircuitProtection       = 1 << 10,
    /// <summary>MOS temperature too high (protection trip).</summary>
    MosOverTemperatureProtection = 1 << 11,
}
#pragma warning restore CA1711
