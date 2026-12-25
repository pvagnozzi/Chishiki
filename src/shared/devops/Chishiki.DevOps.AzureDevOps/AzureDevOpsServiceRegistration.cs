// -----------------------------------------------------------------------------
// File:        AzureDevOpsServiceRegistration.cs
// Author:      Piergiorgio Vagnozzi
// Description: Registers long-lived Azure DevOps clients at explicit service roots.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Registers reusable Azure DevOps clients.</summary>
public static class AzureDevOpsServiceRegistration
{
    /// <summary>Registers a singleton client owned by the service provider.</summary>
    /// <param name="services">Application services.</param>
    /// <param name="options">Explicit trusted service or collection root, credentials and limits.</param>
    /// <param name="handlerFactory">Optional factory producing a new owned handler.</param>
    /// <param name="apiVersion">REST version, preview version or null for OData.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddAzureDevOpsClient(this IServiceCollection services, DevOpsClientOptions options,
        Func<HttpMessageHandler>? handlerFactory = null, string? apiVersion = "7.1")
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton(provider => new AzureDevOpsClient(options, handlerFactory?.Invoke(),
            provider.GetService<ILogger<AzureDevOpsClient>>(), apiVersion));
        return services;
    }
}
