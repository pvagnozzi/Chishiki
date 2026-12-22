// -----------------------------------------------------------------------------
// File:        ModbusDataCollection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Thread-safe default implementation of IModbusDataCollection<T>.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Common;

/// <summary>
/// Default thread-safe array-backed implementation of <see cref="IModbusDataCollection{T}"/>.
/// Range reads and writes are performed under a single lock.
/// </summary>
/// <typeparam name="T"><see cref="bool"/> for coils/discrete inputs; <see cref="ushort"/> for registers.</typeparam>
#pragma warning disable CA1711 // 'Collection' suffix is intentional domain vocabulary for Modbus data registers
public sealed class ModbusDataCollection<T> : IModbusDataCollection<T>
{
    /// <summary>Stores data for this type's operations.</summary>
    private readonly T[] _data;
    /// <summary>Stores lock for this type's operations.</summary>
    private readonly Lock _lock = new();

    /// <summary>Initialises a collection with <paramref name="size"/> zero-initialised entries.</summary>
    /// <param name="size">Number of addressable data points (1–65535).</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="size"/> is zero.</exception>
    public ModbusDataCollection(ushort size = 65535)
    {
        if (size == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "Size must be at least 1.");
        }

        _data = new T[size];
    }

    /// <inheritdoc/>
    public int Count => _data.Length;

    /// <inheritdoc/>
    public T this[ushort address]
    {
        get
        {
            ValidateAddress(address);
            lock (_lock)
            {
                return _data[address];
            }
        }
        set
        {
            ValidateAddress(address);
            lock (_lock)
            {
                _data[address] = value;
            }
        }
    }

    /// <inheritdoc/>
    public T[] GetValues(ushort startAddress, ushort count)
    {
        if (count == 0)
        {
            return [];
        }

        ValidateRange(startAddress, count);

        lock (_lock)
        {
            var result = new T[count];
            Array.Copy(_data, startAddress, result, 0, count);
            return result;
        }
    }

    /// <inheritdoc/>
    public void SetValues(ushort startAddress, T[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Length == 0)
        {
            return;
        }

        ValidateRange(startAddress, values.Length);

        lock (_lock)
        {
            Array.Copy(values, 0, _data, startAddress, values.Length);
        }
    }

    /// <summary>Validates an individual address against the collection bounds.</summary>
    private void ValidateAddress(ushort address)
    {
        if (address >= _data.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(address),
                $"Address {address} is out of range (max: {_data.Length - 1}).");
        }
    }

    /// <summary>Validates a range without narrowing the value count.</summary>
    private void ValidateRange(ushort startAddress, int count)
    {
        if (count > _data.Length - startAddress)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count),
                $"Range [{startAddress}..{(long)startAddress + count - 1}] exceeds collection size {_data.Length}.");
        }
    }
}
#pragma warning restore CA1711
