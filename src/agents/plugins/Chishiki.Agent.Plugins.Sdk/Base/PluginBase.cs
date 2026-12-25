// -----------------------------------------------------------------------------
// File:        PluginBase.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base class for Chishiki plugins, providing lifecycle management and capability discovery via reflection.
// Created:     2026-06-28
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Reflection;
using Chishiki.Agent.Abstractions.Interfaces;
using Chishiki.Agent.Abstractions.Models;
using Chishiki.Agent.Plugins.Sdk.Attributes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Chishiki.Agent.Plugins.Sdk.Base;

/// <summary>
/// Abstract base class for Chishiki agent plugins.
/// Manages the plugin lifecycle (initialize / shutdown / dispose), exposes the
/// <see cref="Logger"/> and <see cref="Context"/> to subclasses, and automatically
/// discovers public instance methods decorated with <see cref="CapabilityAttribute"/>
/// to register them as <see cref="IPluginCapability"/> entries.
/// </summary>
/// <remarks>
/// Subclasses should decorate the class with <see cref="PluginAttribute"/> to supply metadata,
/// and override <see cref="OnInitializeAsync"/> and <see cref="OnShutdownAsync"/> to handle
/// custom lifecycle work.
/// </remarks>
public abstract partial class PluginBase : AsyncDisposable, IPlugin
{
    #region Private Fields

    /// <summary>Stores capabilities for this type's operations.</summary>
    private readonly List<IPluginCapability> _capabilities = [];
    /// <summary>Stores context for this type's operations.</summary>
    private IPluginContext? _context;
    /// <summary>Stores initialized for this type's operations.</summary>
    private bool _initialized;
    /// <summary>Stores disposed for this type's operations.</summary>
    private bool _disposed;

    /// <summary>Logger field for [LoggerMessage] source generation.</summary>
    private ILogger _logger = NullLogger.Instance;

    #endregion

    #region Properties

    /// <summary>Gets the unique identifier for this plugin. Reads from <see cref="PluginAttribute"/> when present; falls back to the type name.</summary>
    public virtual string Id => GetPluginAttribute()?.Id ?? GetType().Name;

    /// <summary>Gets the human-readable display name for this plugin. Reads from <see cref="PluginAttribute"/> when present; falls back to the type name.</summary>
    public virtual string DisplayName => GetPluginAttribute()?.DisplayName ?? GetType().Name;

    /// <summary>Gets the semantic version string for this plugin. Reads from <see cref="PluginAttribute"/> when present; defaults to <c>1.0.0</c>.</summary>
    public virtual string Version => GetPluginAttribute()?.Version ?? "1.0.0";

    /// <summary>Gets a brief description of this plugin. Reads from <see cref="PluginAttribute"/> when present; defaults to an empty string.</summary>
    public virtual string Description => GetPluginAttribute()?.Description ?? string.Empty;

    /// <summary>Gets the list of capabilities discovered and registered for this plugin.</summary>
    public IReadOnlyList<IPluginCapability> Capabilities => _capabilities;

    /// <summary>
    /// Gets the logger provided by the host context. Returns <see cref="NullLogger.Instance"/> before the
    /// plugin has been initialized.
    /// </summary>
    protected ILogger Logger => _context?.Logger ?? NullLogger.Instance;

    /// <summary>Gets the plugin context after initialization.</summary>
    /// <exception cref="InvalidOperationException">Thrown when accessed before <see cref="InitializeAsync"/> has completed.</exception>
    protected IPluginContext Context => _context
        ?? throw new InvalidOperationException($"Plugin '{Id}' has not been initialized. Access Context only after InitializeAsync has completed.");

    #endregion

    #region Async Methods

    /// <summary>
    /// Initializes the plugin: stores the context, discovers reflection-based capabilities,
    /// and invokes <see cref="OnInitializeAsync"/> for subclass-specific setup.
    /// </summary>
    /// <param name="context">The plugin context providing services, configuration, and logging.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <exception cref="ObjectDisposedException">Thrown when the plugin has already been disposed.</exception>
    public async Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _context = context;
        _logger = context.Logger;
        DiscoverCapabilities();

        LogPluginInitializing(Id);

        try
        {
            await OnInitializeAsync(cancellationToken).ConfigureAwait(false);
            _initialized = true;
            LogPluginInitialized(Id);
        }
        catch (Exception ex)
        {
            LogInitializationFailed(Id, ex);
            throw;
        }
    }

    /// <summary>
    /// Shuts the plugin down gracefully, invoking <see cref="OnShutdownAsync"/> for subclass-specific cleanup.
    /// No-op when the plugin has not been initialized.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        if (!_initialized)
        {
            return;
        }

        LogPluginShuttingDown(Id);
        await OnShutdownAsync(cancellationToken).ConfigureAwait(false);
        _initialized = false;
        LogPluginShutDown(Id);
    }

    /// <summary>
    /// Disposes the plugin by invoking <see cref="ShutdownAsync"/> if still initialized, then
    /// calling <see cref="OnDispose"/> for subclass-specific resource release.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task representing plugin shutdown and resource cleanup.</returns>
    protected override async ValueTask DisposeManagedAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_initialized)
        {
            await ShutdownAsync(cancellationToken).ConfigureAwait(false);
        }

        OnDispose();
    }

    #endregion

    #region Protected Virtual Methods

    /// <summary>
    /// Override to perform subclass-specific initialization work after the context has been stored
    /// and capabilities have been discovered.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    protected virtual Task OnInitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Override to perform subclass-specific shutdown work before the plugin is marked as uninitialized.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    protected virtual Task OnShutdownAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Override to release unmanaged or managed resources during disposal. Called after <see cref="OnShutdownAsync"/>.</summary>
    protected virtual void OnDispose() { }

    #endregion

    #region Private Helpers

    /// <summary>Performs the get plugin attribute operation using the supplied arguments.</summary>
    /// <returns>The operation result as PluginAttribute?.</returns>
    private PluginAttribute? GetPluginAttribute() =>
        GetType().GetCustomAttribute<PluginAttribute>();

    /// <summary>Performs the discover capabilities operation using the supplied arguments.</summary>
    private void DiscoverCapabilities()
    {
        _capabilities.Clear();

        var methods = GetType()
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<CapabilityAttribute>() is not null);

        foreach (var method in methods)
        {
            var attr = method.GetCustomAttribute<CapabilityAttribute>()!;
            var capability = new ReflectedCapability(attr.Name, attr.Description, method, this);
            _capabilities.Add(capability);
            LogCapabilityDiscovered(attr.Name, Id);
        }
    }

    #endregion

    #region Nested Types

    /// <summary>Wraps a method discovered via reflection as an <see cref="IPluginCapability"/>.</summary>
    private sealed class ReflectedCapability : IPluginCapability
    {
        /// <summary>Stores method for this type's operations.</summary>
        private readonly MethodInfo _method;
        /// <summary>Stores plugin for this type's operations.</summary>
        private readonly PluginBase _plugin;

        /// <summary>Initializes a new ReflectedCapability instance with the supplied dependencies.</summary>
        /// <param name="name">The name argument.</param>
        /// <param name="description">The description argument.</param>
        /// <param name="method">The method argument.</param>
        /// <param name="plugin">The plugin argument.</param>
        internal ReflectedCapability(string name, string description, MethodInfo method, PluginBase plugin)
        {
            Name = name;
            Description = description;
            _method = method;
            _plugin = plugin;
            ParameterSchema = BuildSchema(method);
        }

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public string Description { get; }

        /// <inheritdoc/>
        public IReadOnlyDictionary<string, string> ParameterSchema { get; }

        /// <inheritdoc/>
        public Task<CapabilityResult> ExecuteAsync(CapabilityRequest request, CancellationToken cancellationToken = default)
        {
            var result = _method.Invoke(_plugin, [request, cancellationToken]);

            return result is Task<CapabilityResult> task
                ? task
                : Task.FromResult(CapabilityResult.Fail(
                $"Capability method '{Name}' returned an unexpected type. Expected Task<CapabilityResult>."));
        }

        /// <summary>Performs the build schema operation using the supplied arguments.</summary>
        /// <param name="method">The method argument.</param>
        /// <returns>The operation result as Dictionary&lt;string, string&gt;.</returns>
        private static Dictionary<string, string> BuildSchema(MethodInfo method)
        {
            var schema = new Dictionary<string, string>();

            foreach (var param in method.GetParameters())
            {
                var attr = param.GetCustomAttribute<ParameterAttribute>();
                if (attr is not null)
                {
                    schema[attr.Name] = attr.Description;
                }
            }

            return schema;
        }
    }

    #endregion
}
