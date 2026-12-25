// -----------------------------------------------------------------------------
// File:        IModbusDataCollection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Thread-safe indexed data collection used by a Modbus slave data store.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>
/// Indexed, thread-safe collection of Modbus data points (coils, discrete inputs,
/// holding registers, or input registers).
/// </summary>
/// <typeparam name="T"><see cref="bool"/> for coils / discrete inputs; <see cref="ushort"/> for registers.</typeparam>
#pragma warning disable CA1711 // 'Collection' suffix is intentional domain vocabulary for Modbus data registers
public interface IModbusDataCollection<T>
{
    /// <summary>Gets or sets the value at the specified 0-based data address.</summary>
    /// <param name="address">Zero-based address within the collection.</param>
    T this[ushort address] { get; set; }

    /// <summary>Gets the total number of addressable data points.</summary>
    int Count { get; }

    /// <summary>Reads a contiguous range of values starting at <paramref name="startAddress"/>.</summary>
    /// <param name="startAddress">Zero-based starting address.</param>
    /// <param name="count">Number of values to read.</param>
    /// <returns>An array of <paramref name="count"/> values.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the requested range exceeds the collection bounds.
    /// </exception>
    T[] GetValues(ushort startAddress, ushort count);

    /// <summary>Writes a contiguous range of values starting at <paramref name="startAddress"/>.</summary>
    /// <remarks>
    /// Implementations must validate the entire range before changing any value and perform the write atomically
    /// with respect to other operations on the same collection.
    /// </remarks>
    /// <param name="startAddress">Zero-based starting address.</param>
    /// <param name="values">Values to write.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the write would exceed the collection bounds.
    /// </exception>
    void SetValues(ushort startAddress, T[] values);
}
#pragma warning restore CA1711
