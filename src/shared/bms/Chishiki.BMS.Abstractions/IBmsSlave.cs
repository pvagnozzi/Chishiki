// -----------------------------------------------------------------------------
// File:        IBmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: BMS slave interface — exposes BMS data to an inverter or energy manager.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>
/// BMS slave that presents battery data to an inverter, charge controller, or
/// energy management system. The slave listens for requests and responds
/// using the configured BMS protocol framing.
/// </summary>
public interface IBmsSlave : IDisposable
{
    /// <summary>Gets the BMS protocol this slave speaks.</summary>
    BmsProtocol Protocol { get; }
    /// <summary>Gets whether the slave is actively listening.</summary>
    bool IsListening { get; }
    /// <summary>Gets the mutable data store the slave reads when answering requests.</summary>
    BmsSnapshot Data { get; set; }
    /// <summary>
    /// Starts the slave listen loop. Blocks until <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    Task ListenAsync(CancellationToken cancellationToken = default);
}
