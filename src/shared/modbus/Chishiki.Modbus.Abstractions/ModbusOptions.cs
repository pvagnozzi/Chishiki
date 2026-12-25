// -----------------------------------------------------------------------------
// File:        ModbusOptions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Common Modbus master configuration options.
// Created:     2026-07-14
// Modified:    2026-08-10
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>Configuration options common to all Modbus master implementations.</summary>
public sealed class ModbusOptions
{
    /// <summary>Gets the read timeout per transaction. Default: 1 second.</summary>
    public TimeSpan ReadTimeout { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>Gets the write timeout per transaction. Default: 1 second.</summary>
    public TimeSpan WriteTimeout { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets the number of retries after a failed transaction.
    /// <c>0</c> means no retries (fail immediately on first error). Default: 0.
    /// </summary>
    public int Retries { get; init; }

    /// <summary>Gets the delay between retry attempts. Default: 200 ms.</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// Gets the maximum number of registers that can be read in a single FC03/FC04 request.
    /// Default: 125 (Modbus specification maximum).
    /// </summary>
    public ushort MaxReadRegisters { get; init; } = 125;

    /// <summary>
    /// Gets the maximum number of coils that can be read in a single FC01/FC02 request.
    /// Default: 2000 (Modbus specification maximum).
    /// </summary>
    public ushort MaxReadCoils { get; init; } = 2000;
}
