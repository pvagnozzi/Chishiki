// -----------------------------------------------------------------------------
// File:        PluginBase.Logging.cs
// Author:      Piergiorgio Vagnozzi
// Description: Logging methods for PluginBase (partial).
// Created:     2026-06-28
// Modified:    2026-06-28
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.Agent.Plugins.Sdk.Base;

/// <summary>Logging methods for plugin lifecycle and capability discovery.</summary>
public partial class PluginBase
{
    /// <summary>Emitted when a plugin begins initialization.</summary>
    [LoggerMessage(EventId = 1000, Level = LogLevel.Information, Message = "Plugin {PluginId} is initializing.")]
    partial void LogPluginInitializing(string pluginId);

    /// <summary>Emitted after successful plugin initialization.</summary>
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Plugin {PluginId} initialized successfully.")]
    partial void LogPluginInitialized(string pluginId);

    /// <summary>Emitted when a plugin begins shutdown.</summary>
    [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "Plugin {PluginId} is shutting down.")]
    partial void LogPluginShuttingDown(string pluginId);

    /// <summary>Emitted after successful plugin shutdown.</summary>
    [LoggerMessage(EventId = 1003, Level = LogLevel.Information, Message = "Plugin {PluginId} shut down successfully.")]
    partial void LogPluginShutDown(string pluginId);

    /// <summary>Emitted when a plugin capability is discovered.</summary>
    [LoggerMessage(EventId = 1004, Level = LogLevel.Debug, Message = "Discovered capability {CapabilityName} on plugin {PluginId}.")]
    partial void LogCapabilityDiscovered(string capabilityName, string pluginId);

    /// <summary>Emitted when plugin initialization fails.</summary>
    [LoggerMessage(EventId = 1005, Level = LogLevel.Error, Message = "Plugin {PluginId} failed during initialization.")]
    partial void LogInitializationFailed(string pluginId, Exception exception);
}
