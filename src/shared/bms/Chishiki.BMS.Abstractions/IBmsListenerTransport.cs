// -----------------------------------------------------------------------------
// File:        IBmsListenerTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: Transport operations for receiving and answering BMS requests.
// Created:     2026-11-22
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.BMS.Abstractions;

/// <summary>Provides the independent receive and send operations required by BMS slaves.</summary>
public interface IBmsListenerTransport
{
    /// <summary>Receives one request without discarding buffered input.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The received request.</returns>
    Task<byte[]> ReceiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Sends a response without waiting for another response.</summary>
    /// <param name="response">The response bytes.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SendAsync(byte[] response, CancellationToken cancellationToken = default);
}
