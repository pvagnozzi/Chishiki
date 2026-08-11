// -----------------------------------------------------------------------------
// File:        ServiceCollectionExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI registration for Chishiki.Agent.UI.Shared services.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.UI.Shared.Models;
using Chishiki.Agent.UI.Shared.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Chishiki.Agent.UI.Shared;

/// <summary>Registers UI services into the DI container.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Chishiki chat UI services: state, HTTP client, and chat service.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="apiBaseAddress">Base URL of the Chishiki Agent WebAPI.</param>
    /// <returns>The same <paramref name="services"/> for chaining.</returns>
    public static IServiceCollection AddChishikiUi(
        this IServiceCollection services,
        Uri apiBaseAddress)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(apiBaseAddress);

        services.AddSingleton<ChatAppState>();
        services.AddHttpClient<AgentApiClient>(client =>
        {
            client.BaseAddress = apiBaseAddress;
            client.Timeout = TimeSpan.FromMinutes(5);
        });
        services.AddScoped<ChatService>();

        return services;
    }
}
