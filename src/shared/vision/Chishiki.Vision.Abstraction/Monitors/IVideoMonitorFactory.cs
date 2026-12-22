// -----------------------------------------------------------------------------
// File:        IVideoMonitorFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstraction for creating configured video source monitors.
// Created:     2026-06-07
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Vision.Abstraction.Monitors;

/// <summary>Creates <see cref="IVideoMonitor"/> instances from configuration.</summary>
public interface IVideoMonitorFactory
{
    /// <summary>Creates a configured <see cref="IVideoMonitor"/> instance.</summary>
    /// <param name="options">Configuration describing the video source monitor to create.</param>
    /// <returns>The configured <see cref="IVideoMonitor"/> instance.</returns>
    IVideoMonitor Create(ManagedVideoSourceOptions options);
}
