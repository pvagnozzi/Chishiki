// -----------------------------------------------------------------------------
// File:        HttpHandlerExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Configures HTTP handler pipelines without implicit redirect traversal.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki;

/// <summary>Provides shared configuration for driver-owned HTTP transports.</summary>
public static class HttpHandlerExtensions
{
    /// <summary>Disables redirects on the standard transport at the end of a handler pipeline.</summary>
    /// <param name="handler">The handler pipeline to configure before its first request.</param>
    /// <remarks>Custom transports remain responsible for not following redirects.</remarks>
    public static void DisableAutomaticRedirects(this HttpMessageHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        while (true)
        {
            switch (handler)
            {
                case HttpClientHandler clientHandler:
                    clientHandler.AllowAutoRedirect = false;
                    return;
                case SocketsHttpHandler socketsHandler:
                    socketsHandler.AllowAutoRedirect = false;
                    return;
                case DelegatingHandler delegatingHandler when delegatingHandler.InnerHandler is not null:
                    handler = delegatingHandler.InnerHandler;
                    break;
                default:
                    return;
            }
        }
    }
}
