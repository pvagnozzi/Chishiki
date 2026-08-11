// -----------------------------------------------------------------------------
// File:        IModbusSlaveDataStore.cs
// Author:      Piergiorgio Vagnozzi
// Description: Four-table in-memory data model for a Modbus slave.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>
/// Represents the four Modbus object tables (Modbus spec §4.3):
/// coils, discrete inputs, holding registers, and input registers.
/// </summary>
public interface IModbusSlaveDataStore
{
    /// <summary>Gets the coil outputs (read/write, 1-bit, FC01/FC05/FC15).</summary>
    IModbusDataCollection<bool> Coils { get; }

    /// <summary>Gets the discrete input states (read-only, 1-bit, FC02).</summary>
    IModbusDataCollection<bool> DiscreteInputs { get; }

    /// <summary>Gets the holding registers (read/write, 16-bit, FC03/FC06/FC16/FC23).</summary>
    IModbusDataCollection<ushort> HoldingRegisters { get; }

    /// <summary>Gets the input registers (read-only, 16-bit, FC04).</summary>
    IModbusDataCollection<ushort> InputRegisters { get; }
}
