// -----------------------------------------------------------------------------
// File:        AuthorizationConfig.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for AuthorizationConfig.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Web.Server;

/// <summary>
/// Authorization configuration.
/// </summary>
public record AuthorizationConfig
{
    /// <summary>
    /// Gets the authority.
    /// </summary>
    /// <value>
    /// The authority.
    /// </value>
    public string Authority { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether if <see cref="AuthorizationConfig"/> validate the data.
    /// </summary>
    /// <value>
    ///   <c>true</c> if true validates the data; otherwise, <c>false</c>.
    /// </value>
    public bool Validate { get; init; }
}
