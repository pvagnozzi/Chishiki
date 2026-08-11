// -----------------------------------------------------------------------------
// File:        IBmsTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: Transport abstraction for BMS serial communication.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>
/// Abstracts the raw byte exchange layer used by all BMS protocol implementations.
/// All BMS protocols follow the pattern: send a command frame, receive a response frame.
/// </summary>
public interface IBmsTransport : IDisposable
{
    /// <summary>Gets the BMS protocol this transport encodes.</summary>
    BmsProtocol Protocol { get; }
    /// <summary>Gets whether the underlying serial connection is open.</summary>
    bool IsConnected { get; }
    /// <summary>Opens the underlying connection.</summary>
    Task ConnectAsync(CancellationToken cancellationToken = default);
    /// <summary>Closes the underlying connection.</summary>
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Sends <paramref name="command"/> and returns the raw response frame.
    /// Implementations are responsible for all framing (start bytes, checksum, end byte).
    /// </summary>
    Task<byte[]> ExchangeAsync(byte[] command, CancellationToken cancellationToken = default);
}
