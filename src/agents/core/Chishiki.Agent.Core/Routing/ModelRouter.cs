// -----------------------------------------------------------------------------
// File:        ModelRouter.cs
// Author:      Piergiorgio Vagnozzi
// Description: Resolves model aliases to available providers and follows configured fallback routes.
// Created:     2026-11-23
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using Chishiki.Agent.Abstractions.Exceptions;
using Chishiki.Agent.Abstractions.Interfaces;
using Chishiki.Agent.Abstractions.Models;

namespace Chishiki.Agent.Core.Routing;

/// <summary>Resolves model aliases against provider availability and configured fallback routes.</summary>
internal sealed class ModelRouter : IModelRouter
{
    /// <summary>Stores providers for this type's operations.</summary>
    private readonly Dictionary<string, IProvider> _providers;
    /// <summary>Stores routes for this type's operations.</summary>
    private readonly ConcurrentDictionary<string, RouteConfig> _routes;

    /// <summary>Initializes a router with registered providers and configured routes.</summary>
    /// <param name="providers">The providers available to route requests to.</param>
    /// <param name="routes">The configured model aliases.</param>
    /// <exception cref="ArgumentException">Thrown when provider identifiers are duplicated.</exception>
    public ModelRouter(IEnumerable<IProvider> providers, IReadOnlyDictionary<string, RouteConfig> routes)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(routes);

        _providers = providers.ToDictionary(provider => provider.Id, StringComparer.OrdinalIgnoreCase);
        _routes = new ConcurrentDictionary<string, RouteConfig>(routes, StringComparer.OrdinalIgnoreCase);
        Routes = new ReadOnlyDictionary<string, RouteConfig>(_routes);
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, RouteConfig> Routes { get; }

    /// <inheritdoc/>
    public Task<(IProvider Provider, string Model)> ResolveAsync(
        string modelAlias,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(modelAlias))
        {
            throw new ModelNotFoundException(modelAlias ?? string.Empty);
        }

        var visitedAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var currentAlias = modelAlias;
        while (visitedAliases.Add(currentAlias))
        {
            if (!_routes.TryGetValue(currentAlias, out var route))
            {
                throw new ModelNotFoundException(modelAlias);
            }

            if (_providers.TryGetValue(route.Provider, out var provider) && provider.IsAvailable)
            {
                return Task.FromResult((provider, route.Model));
            }

            if (string.IsNullOrWhiteSpace(route.Fallback))
            {
                break;
            }

            currentAlias = route.Fallback;
        }

        throw new ModelNotFoundException(
            modelAlias,
            $"Model alias '{modelAlias}' could not be resolved because no configured route is available.");
    }

    /// <inheritdoc/>
    public void RegisterRoute(string modelAlias, RouteConfig config)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelAlias);
        ArgumentNullException.ThrowIfNull(config);
        if (string.IsNullOrWhiteSpace(config.Provider)
            || string.IsNullOrWhiteSpace(config.Model)
            || !double.IsFinite(config.Weight)
            || config.Weight <= 0
            || (config.Fallback is not null && string.IsNullOrWhiteSpace(config.Fallback)))
        {
            throw new ArgumentException("The route configuration is invalid.", nameof(config));
        }

        if (!_providers.ContainsKey(config.Provider))
        {
            throw new ArgumentException(
                $"Provider '{config.Provider}' is not registered.",
                nameof(config));
        }

        _routes[modelAlias] = config;
    }
}
