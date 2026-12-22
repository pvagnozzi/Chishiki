// -----------------------------------------------------------------------------
// File:        DevOpsHttpClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: Generic trusted HTTP client for custom service roots and signed downloads.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.DevOps;

/// <summary>Uses the shared transport without provider-specific headers or query defaults.</summary>
/// <remarks>For signed storage URLs use anonymous credentials and an explicitly authorized HTTPS root; never reuse API credentials across hosts.</remarks>
public sealed class DevOpsHttpClient : DevOpsClientBase
{
    /// <summary>Creates a client for an application-trusted HTTPS root.</summary>
    /// <param name="options">Explicit root, authentication and limits.</param>
    /// <param name="handler">Optional owned handler.</param>
    /// <param name="logger">Optional safe diagnostics.</param>
    public DevOpsHttpClient(DevOpsClientOptions options, HttpMessageHandler? handler = null, ILogger<DevOpsHttpClient>? logger = null)
        : base(options, handler, logger) { }
}
