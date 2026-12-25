// -----------------------------------------------------------------------------
// File:        ModbusRtuOptions.cs
// Author:      Piergiorgio Vagnozzi
// Description: RTU-specific options for Modbus serial transport.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Serial;

/// <summary>Configuration options specific to Modbus RTU serial transport.</summary>
public sealed class ModbusRtuOptions
{
    /// <summary>Gets the inter-frame silence delay after which the RTU read loop considers a frame complete. Default: 10 ms.</summary>
    /// <remarks>
    /// The Modbus spec requires 3.5 character times of silence (≈ 1–4 ms at typical baud rates).
    /// Using a conservative 10 ms avoids false frame boundaries on slow hosts.
    /// </remarks>
    public TimeSpan InterFrameDelay { get; init; } = TimeSpan.FromMilliseconds(10);

    /// <summary>Gets the maximum time to wait for the first byte of a response. Default: 1 second.</summary>
    public TimeSpan ResponseTimeout { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>Gets the maximum RTU frame size (ADU = 1 addr + up to 253 PDU + 2 CRC = 256). Default: 256.</summary>
    public int MaxFrameSize { get; init; } = 256;

    /// <summary>Gets the base <see cref="ModbusOptions"/> to apply to the master. Default: new instance.</summary>
    public ModbusOptions MasterOptions { get; init; } = new();
}
