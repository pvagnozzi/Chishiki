// -----------------------------------------------------------------------------
// File:        ServiceCollectionExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Registers configured agent providers, model routes, and orchestration services.
// Created:     2026-11-23
// Modified:    2026-11-23
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Globalization;
using System.Net.Http.Headers;
using Chishiki.Agent.Abstractions.Interfaces;
using Chishiki.Agent.Abstractions.Models;
using Chishiki.Agent.Core.Routing;
using Chishiki.Agent.Core.Services;
using Chishiki.Agent.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Chishiki.Agent.Core.Extensions;

/// <summary>Provides dependency-injection registration for the Chishiki agent runtime.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers OpenAI-compatible providers, configured model routes, and the orchestrator.</summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">Application configuration containing the <c>Agent</c> section.</param>
    /// <returns>The configured service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when provider or route configuration is invalid.</exception>
    public static IServiceCollection AddChishikiAgent(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var providerSections = configuration.GetSection("Agent:Providers").GetChildren().ToArray();
        if (providerSections.Length == 0)
        {
            throw new InvalidOperationException("At least one provider must be configured under Agent:Providers.");
        }

        var providerIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var section in providerSections)
        {
            RegisterProvider(services, section, providerIds);
        }

        var routes = ReadRoutes(configuration, providerIds);
        _ = services.AddSingleton<IModelRouter>(serviceProvider =>
            new ModelRouter(serviceProvider.GetRequiredService<IEnumerable<IProvider>>(), routes));
        _ = services.AddSingleton<IOrchestrator, AgentOrchestrator>();

        return services;
    }

    /// <summary>Registers one validated OpenAI-compatible provider with a named HTTP client.</summary>
    /// <param name="services">The service collection receiving the provider.</param>
    /// <param name="section">The configuration section for the provider.</param>
    /// <param name="providerIds">The set used to reject duplicate provider identifiers.</param>
    /// <exception cref="InvalidOperationException">Thrown when the provider configuration is invalid.</exception>
    private static void RegisterProvider(
        IServiceCollection services,
        IConfigurationSection section,
        HashSet<string> providerIds)
    {
        var providerId = section.Key.Trim();
        if (providerId.Length == 0 || !providerIds.Add(providerId))
        {
            throw new InvalidOperationException($"Provider identifier '{section.Key}' is empty or duplicated.");
        }

        var baseAddressValue = section["BaseUrl"];
        if (!Uri.TryCreate(baseAddressValue, UriKind.Absolute, out var baseAddress)
            || (baseAddress.Scheme != Uri.UriSchemeHttp && baseAddress.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                $"Provider '{providerId}' must have an absolute HTTP or HTTPS BaseUrl.");
        }

        var apiKey = section["ApiKey"];
        var displayName = section["DisplayName"];
        var clientName = $"chishiki-agent-{providerId}";

        _ = services.AddHttpClient(clientName, client =>
        {
            client.BaseAddress = EnsureTrailingSlash(baseAddress);
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            }
        });

        _ = services.AddSingleton<IProvider>(serviceProvider =>
            new OpenAiProvider(
                serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(clientName),
                providerId,
                string.IsNullOrWhiteSpace(displayName) ? providerId : displayName,
                serviceProvider.GetRequiredService<ILogger<OpenAiProvider>>()));
    }

    /// <summary>Reads model route declarations and validates their provider and fallback references.</summary>
    /// <param name="configuration">Application configuration containing the <c>Agent:Routes</c> section.</param>
    /// <param name="providerIds">The registered provider identifiers.</param>
    /// <returns>A case-insensitive route map.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a route is malformed or references an unknown provider.</exception>
    private static Dictionary<string, RouteConfig> ReadRoutes(
        IConfiguration configuration,
        HashSet<string> providerIds)
    {
        var routes = new Dictionary<string, RouteConfig>(StringComparer.OrdinalIgnoreCase);
        foreach (var section in configuration.GetSection("Agent:Routes").GetChildren())
        {
            var provider = section["Provider"]?.Trim();
            var model = section["Model"]?.Trim();
            var fallback = section["Fallback"]?.Trim();
            var weightValue = section["Weight"];
            var weight = 1.0;

            if (string.IsNullOrWhiteSpace(provider) || !providerIds.Contains(provider))
            {
                throw new InvalidOperationException(
                    $"Route '{section.Key}' must reference a configured provider.");
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new InvalidOperationException($"Route '{section.Key}' must specify a model.");
            }

            if (!string.IsNullOrWhiteSpace(weightValue)
                && (!double.TryParse(weightValue, CultureInfo.InvariantCulture, out weight)
                    || !double.IsFinite(weight)
                    || weight <= 0))
            {
                throw new InvalidOperationException(
                    $"Route '{section.Key}' must have a positive, finite Weight.");
            }

            if (!routes.TryAdd(section.Key, new RouteConfig(provider, model, weight, fallback)))
            {
                throw new InvalidOperationException($"Route alias '{section.Key}' is duplicated.");
            }
        }

        foreach (var (alias, route) in routes)
        {
            if (route.Fallback is not null && !routes.ContainsKey(route.Fallback))
            {
                throw new InvalidOperationException(
                    $"Route '{alias}' references unknown fallback alias '{route.Fallback}'.");
            }
        }

        return routes;
    }

    /// <summary>Ensures relative provider request paths are combined beneath the configured API path.</summary>
    /// <param name="baseAddress">The validated provider base address.</param>
    /// <returns>A base address ending in a slash.</returns>
    private static Uri EnsureTrailingSlash(Uri baseAddress) =>
        baseAddress.AbsoluteUri.EndsWith('/')
            ? baseAddress
            : new Uri($"{baseAddress.AbsoluteUri}/", UriKind.Absolute);
}
