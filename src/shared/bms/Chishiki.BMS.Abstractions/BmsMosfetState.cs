// -----------------------------------------------------------------------------
// File:        BmsMosfetState.cs
// Author:      Piergiorgio Vagnozzi
// Description: Charge and discharge MOSFET state flags.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>Desired or current state of the charge and discharge MOSFETs.</summary>
[Flags]
public enum BmsMosfetState : byte
{
    /// <summary>Both FETs open (no charge, no discharge).</summary>
    None = 0,
    /// <summary>Charge MOSFET closed (charging allowed).</summary>
    ChargeOn = 1 << 0,
    /// <summary>Discharge MOSFET closed (discharging allowed).</summary>
    DischargeOn = 1 << 1,
    /// <summary>Both charge and discharge FETs closed.</summary>
    BothOn = ChargeOn | DischargeOn,
}
