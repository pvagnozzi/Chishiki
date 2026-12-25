// -----------------------------------------------------------------------------
// File:        ModbusSlaveDataStore.cs
// Author:      Piergiorgio Vagnozzi
// Description: Default in-memory implementation of IModbusSlaveDataStore.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Common;

/// <summary>
/// Default in-memory implementation of <see cref="IModbusSlaveDataStore"/> with four
/// independently sized data tables. All tables are zero-initialised.
/// </summary>
public sealed class ModbusSlaveDataStore : IModbusSlaveDataStore
{
    /// <summary>Initialises all four tables with <paramref name="size"/> entries each.</summary>
    /// <param name="size">Number of addressable data points per table. Default: 65535.</param>
    public ModbusSlaveDataStore(ushort size = 65535)
    {
        Coils = new ModbusDataCollection<bool>(size);
        DiscreteInputs = new ModbusDataCollection<bool>(size);
        HoldingRegisters = new ModbusDataCollection<ushort>(size);
        InputRegisters = new ModbusDataCollection<ushort>(size);
    }

    /// <summary>
    /// Initialises each table from explicit collection instances. Useful for tests
    /// or when different tables need different sizes.
    /// </summary>
    public ModbusSlaveDataStore(
        IModbusDataCollection<bool> coils,
        IModbusDataCollection<bool> discreteInputs,
        IModbusDataCollection<ushort> holdingRegisters,
        IModbusDataCollection<ushort> inputRegisters)
    {
        ArgumentNullException.ThrowIfNull(coils);
        ArgumentNullException.ThrowIfNull(discreteInputs);
        ArgumentNullException.ThrowIfNull(holdingRegisters);
        ArgumentNullException.ThrowIfNull(inputRegisters);

        Coils = coils;
        DiscreteInputs = discreteInputs;
        HoldingRegisters = holdingRegisters;
        InputRegisters = inputRegisters;
    }

    /// <inheritdoc/>
    public IModbusDataCollection<bool> Coils { get; }

    /// <inheritdoc/>
    public IModbusDataCollection<bool> DiscreteInputs { get; }

    /// <inheritdoc/>
    public IModbusDataCollection<ushort> HoldingRegisters { get; }

    /// <inheritdoc/>
    public IModbusDataCollection<ushort> InputRegisters { get; }
}
