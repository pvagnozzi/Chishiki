// -----------------------------------------------------------------------------
// File:        VideoMonitorManager.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orchestrates video source monitors and aggregates their detection events.
// Created:     2025-01-01
// Modified:    2026-10-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Collections.Concurrent;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Monitors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Chishiki.Vision.Common.Monitors;

/// <summary>Manages a collection of <see cref="IVideoMonitor"/> instances, starting and stopping them concurrently via <see>
///         <cref>Task.WhenAll</cref>
///     </see>
///     and aggregating their <see cref="IVideoMonitor.MotionDetected"/> events into a single surface event. All registration operations are thread-safe via a <see cref="ConcurrentDictionary{TKey, TValue}"/>.</summary>
/// <remarks>Initializes a new empty <see cref="VideoMonitorManager"/>.</remarks>
/// <param name="logger">Logger used for diagnostics.</param>
public partial class VideoMonitorManager(ILogger<VideoMonitorManager> logger) : AsyncDisposable, IVideoMonitorManager
{
    /// <summary>Initializes a new <see cref="VideoMonitorManager"/> and registers the video sources defined in configuration.</summary>
    /// <param name="configuration">Application configuration containing the managed video sources section.</param>
    /// <param name="videoSourceMonitorFactory">Factory used to create monitors from configuration.</param>
    /// <param name="logger">Logger used for diagnostics.</param>
    public VideoMonitorManager(
        IConfiguration configuration,
        IVideoMonitorFactory videoSourceMonitorFactory,
        ILogger<VideoMonitorManager> logger)
        : this(logger)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(videoSourceMonitorFactory);

        RegisterConfiguredMonitors(configuration, videoSourceMonitorFactory);
    }

    /// <summary>
    /// Monitors are stored in a thread-safe concurrent dictionary keyed by their unique camera ID. This allows for safe registration and unregistration of monitors from multiple threads without risking
    /// </summary>
    private readonly ConcurrentDictionary<string, IVideoMonitor> _monitors = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public IReadOnlyCollection<string> CameraIds => [.. _monitors.Keys];

    /// <inheritdoc/>
    public IReadOnlyCollection<IVideoMonitor> Monitors => [.. _monitors.Values];

    /// <inheritdoc/>
    public event EventHandler<DetectionEventArgs>? MotionDetected;

    /// <inheritdoc/>
    public virtual void Register(IVideoMonitor monitor)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        CheckDisposed();
        var cameraId = GetCameraId(monitor);

        if (!_monitors.TryAdd(cameraId, monitor))
        {
            throw new InvalidOperationException($"A monitor with video source ID '{cameraId}' is already registered.");
        }

        monitor.MotionDetected += OnCameraMotionDetected;
        LogCameraRegistered(cameraId);
    }

    /// <inheritdoc/>
    public async Task UnregisterAsync(string cameraId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cameraId);
        CheckDisposed();

        if (!_monitors.TryRemove(cameraId, out var monitor))
        {
            LogCameraNotFound(cameraId);
            return;
        }

        monitor.MotionDetected -= OnCameraMotionDetected;

        if (monitor.IsRunning)
        {
            await monitor.StopAsync();
        }

        await monitor.DisposeAsync();
        LogCameraUnregistered(cameraId);
    }

    /// <inheritdoc/>
    public async Task StartAllAsync(CancellationToken cancellationToken = default)
    {
        CheckDisposed();

        var monitors = _monitors.Values.ToArray();
        LogStartingAll(monitors.Length);

        var startTasks = monitors
            .Select(m => StartSafeAsync(m, cancellationToken))
            .ToArray();

        await Task.WhenAll(startTasks);
        LogAllStarted(monitors.Length);
    }

    /// <inheritdoc/>
    public async Task StopAllAsync()
    {
        CheckDisposed();

        var monitors = _monitors.Values.ToArray();
        LogStoppingAll(monitors.Length);

        var stopTasks = monitors
            .Where(m => m.IsRunning)
            .Select(StopSafeAsync)
            .ToArray();

        await Task.WhenAll(stopTasks);
        LogAllStopped(monitors.Length);
    }

    /// <summary>
    /// Disposes all registered monitors and clears the collection. This method is called by the base <see cref="AsyncDisposable"/> implementation when the manager itself is being disposed. It ensures that all monitors are properly cleaned up, even if they are still running, and that any exceptions during disposal are logged without preventing the cleanup of sibling monitors.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task representing the asynchronous disposal of managed resources.</returns>
    protected override async ValueTask DisposeManagedAsync(CancellationToken cancellationToken = default)
    {
        var disposeAll = _monitors.Values
            .Select(async m =>
            {
                m.MotionDetected -= OnCameraMotionDetected;
                await m.DisposeAsync();
            });

        await Task.WhenAll(disposeAll);
        _monitors.Clear();
        await base.DisposeManagedAsync(cancellationToken);
    }

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    /// <summary>Registers the monitors described in configuration.</summary>
    /// <param name="configuration">Application configuration containing the managed video sources section.</param>
    /// <param name="videoSourceMonitorFactory">Factory used to create monitors from configuration.</param>
    private void RegisterConfiguredMonitors(IConfiguration configuration, IVideoMonitorFactory videoSourceMonitorFactory)
    {
        var section = configuration.GetSection(ManagedVideoSourceOptions.SectionName);

        if (!section.Exists())
        {
            LogConfiguredVideoSourcesSectionNotFound(ManagedVideoSourceOptions.SectionName);
            return;
        }

        var configuredVideoSources = section.Get<List<ManagedVideoSourceOptions>>();

        if (configuredVideoSources is not { Count: > 0 })
        {
            LogNoConfiguredVideoSources(ManagedVideoSourceOptions.SectionName);
            return;
        }

        foreach (var configuredVideoSource in configuredVideoSources)
        {
            var monitor = videoSourceMonitorFactory.Create(configuredVideoSource);
            Register(monitor);
        }

        LogConfiguredVideoSourcesRegistered(configuredVideoSources.Count, ManagedVideoSourceOptions.SectionName);
    }

    /// <summary>Forwards detector events from individual monitors to the aggregated surface event.</summary>
    /// <param name="sender">The monitor that raised the event.</param>
    /// <param name="e">The detection event data to forward.</param>
    private void OnCameraMotionDetected(object? sender, DetectionEventArgs e) =>
        MotionDetected?.Invoke(this, e);

    /// <summary>Gets the source identifier used to register and report a monitor.</summary>
    /// <param name="monitor">The monitor whose video source is being identified.</param>
    /// <returns>The identifier of the monitor's first video source.</returns>
    private static string GetCameraId(IVideoMonitor monitor)
    {
        var source = monitor.VideoSources.FirstOrDefault();
        return source?.VideoSourceId ?? throw new InvalidOperationException("A video monitor must expose at least one source.");
    }

    /// <summary>Starts a monitor and logs failures so sibling monitors can still start.</summary>
    /// <param name="monitor">The monitor to start.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    private async Task StartSafeAsync(IVideoMonitor monitor, CancellationToken cancellationToken)
    {
        try
        {
            await monitor.StartAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            LogStartError(GetCameraId(monitor), ex);
        }
    }

    /// <summary>Stops a monitor, swallowing and logging any exceptions to avoid aborting sibling stops.</summary>
    /// <param name="monitor">The monitor to stop.</param>
    private async Task StopSafeAsync(IVideoMonitor monitor)
    {
        try
        {
            await monitor.StopAsync();
        }
        catch (Exception ex)
        {
            LogStopError(GetCameraId(monitor), ex);
        }
    }

    // -------------------------------------------------------------------------
    // Compile-time logging
    // -------------------------------------------------------------------------

    /// <summary>Emitted when a camera monitor is registered.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Camera '{CameraId}' registered.")]
    private partial void LogCameraRegistered(string cameraId);

    /// <summary>Emitted when a camera monitor is unregistered and disposed.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Camera '{CameraId}' unregistered and disposed.")]
    private partial void LogCameraUnregistered(string cameraId);

    /// <summary>Emitted when an unregistered camera ID is referenced during unregister.</summary>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Camera '{CameraId}' not found during unregister.")]
    private partial void LogCameraNotFound(string cameraId);

    /// <summary>Emitted before starting all monitors.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Count} camera monitor(s).")]
    private partial void LogStartingAll(int count);

    /// <summary>Emitted after all monitors have been started.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} camera monitor(s) started.")]
    private partial void LogAllStarted(int count);

    /// <summary>Emitted before stopping all monitors.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Stopping {Count} camera monitor(s).")]
    private partial void LogStoppingAll(int count);

    /// <summary>Emitted after all monitors have been stopped.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} camera monitor(s) stopped.")]
    private partial void LogAllStopped(int count);

    /// <summary>Emitted when a configured video source section is not present.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Configured video sources section '{SectionName}' was not found.")]
    private partial void LogConfiguredVideoSourcesSectionNotFound(string sectionName);

    /// <summary>Emitted when no configured video sources are present in the section.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "No configured video sources were found in section '{SectionName}'.")]
    private partial void LogNoConfiguredVideoSources(string sectionName);

    /// <summary>Emitted after configured video sources have been registered.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Registered {Count} configured video source monitor(s) from section '{SectionName}'.")]
    private partial void LogConfiguredVideoSourcesRegistered(int count, string sectionName);

    /// <summary>Emitted when a monitor fails to start.</summary>
    [LoggerMessage(Level = LogLevel.Error, Message = "Camera '{CameraId}' failed to start.")]
    private partial void LogStartError(string cameraId, Exception ex);

    /// <summary>Emitted when a monitor fails to stop.</summary>
    [LoggerMessage(Level = LogLevel.Error, Message = "Camera '{CameraId}' failed to stop.")]
    private partial void LogStopError(string cameraId, Exception ex);
}
