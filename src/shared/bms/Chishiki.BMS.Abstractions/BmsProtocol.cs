// -----------------------------------------------------------------------------
// File:        BmsProtocol.cs
// Author:      Piergiorgio Vagnozzi
// Description: BMS protocol variant enumeration.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>BMS communication protocol variant.</summary>
public enum BmsProtocol
{
    /// <summary>Daly BMS RS485/UART protocol.</summary>
    Daly,
    /// <summary>Jikong (JKBMS) protocol over UART or BLE.</summary>
    JK,
    /// <summary>Pylontech RS485 CAN-like protocol (US2000/US3000/UP2500 etc.).</summary>
    Pylontech,
    /// <summary>Seplos RS485 BMS protocol.</summary>
    Seplos,
}
