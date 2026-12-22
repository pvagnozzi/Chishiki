// -----------------------------------------------------------------------------
// File:        GitHubServiceRegistration.cs
// Author:      Piergiorgio Vagnozzi
// Description: Registers long-lived GitHub clients with application-owned credentials.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Chishiki.DevOps.GitHub;

/// <summary>Registers reusable GitHub REST and GraphQL transports.</summary>
public static class GitHubServiceRegistration
{
    /// <summary>Registers one REST client; the service provider owns its transport lifetime.</summary>
    /// <param name="services">Application services.</param>
    /// <param name="options">Trusted root, credentials and limits.</param>
    /// <param name="handlerFactory">Optional factory producing a new owned redirect-disabled handler.</param>
    /// <param name="apiVersion">Supported GitHub REST version.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddGitHubClient(this IServiceCollection services, DevOpsClientOptions options,
        Func<HttpMessageHandler>? handlerFactory = null, string apiVersion = "2022-11-28")
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton(provider => new GitHubClient(options, handlerFactory?.Invoke(), provider.GetService<ILogger<GitHubClient>>(), apiVersion));
        return services;
    }

    /// <summary>Registers a GraphQL client at its explicit public or Enterprise API root.</summary>
    /// <param name="services">Application services.</param>
    /// <param name="options">GraphQL root, credentials and limits.</param>
    /// <param name="handlerFactory">Optional owned-handler factory.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddGitHubGraphQLClient(this IServiceCollection services, DevOpsClientOptions options,
        Func<HttpMessageHandler>? handlerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton(_ => new GitHubGraphQLClient(options, handlerFactory?.Invoke()));
        return services;
    }
}
