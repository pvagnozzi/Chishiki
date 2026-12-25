// -----------------------------------------------------------------------------
// File:        BmsOptions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Common BMS master polling options.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>Common options for BMS master implementations.</summary>
public sealed class BmsOptions
{
    /// <summary>Gets the per-command response timeout. Default: 2 s.</summary>
    public TimeSpan ResponseTimeout { get; init; } = TimeSpan.FromSeconds(2);
    /// <summary>Gets the inter-byte silence that marks end-of-frame during reading. Default: 15 ms.</summary>
    public TimeSpan InterFrameDelay { get; init; } = TimeSpan.FromMilliseconds(15);
    /// <summary>Gets the number of retries after a failed command (0 = fail immediately). Default: 1.</summary>
    public int Retries { get; init; } = 1;
    /// <summary>Gets the delay between retry attempts. Default: 200 ms.</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(200);
    /// <summary>Gets the device address on the bus (1–247; default 1).</summary>
    public byte DeviceAddress { get; init; } = 1;
}
