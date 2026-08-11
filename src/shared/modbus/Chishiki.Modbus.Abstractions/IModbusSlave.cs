// -----------------------------------------------------------------------------
// File:        IModbusSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus slave (server) that handles requests from a master.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>
/// Represents a Modbus slave (server) that listens for requests from a master,
/// reads/writes the local data store, and sends responses.
/// </summary>
public interface IModbusSlave : IDisposable
{
    /// <summary>Gets the Modbus unit identifier of this slave (1–247).</summary>
    byte UnitId { get; }

    /// <summary>Gets the four-table data store exposed by this slave.</summary>
    IModbusSlaveDataStore DataStore { get; }

    /// <summary>Gets a value indicating whether the slave is currently listening.</summary>
    bool IsListening { get; }

    /// <summary>
    /// Asynchronously starts the slave loop, processing incoming requests until
    /// <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <param name="cancellationToken">Token to signal that the slave should stop listening.</param>
    Task ListenAsync(CancellationToken cancellationToken = default);
}
