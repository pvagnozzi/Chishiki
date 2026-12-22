// -----------------------------------------------------------------------------
// File:        IEndpoint.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IEndpoint.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Chishiki.Web.Server.Endpoints;

/// <summary>
/// Endpoint interface.
/// </summary>
public interface IEndpoint
{
    /// <summary>
    /// Registers the services.
    /// </summary>
    /// <param name="services">The services.</param>
    // ReSharper disable once UnusedMember.Global
    static abstract void RegisterServices(IServiceCollection services);

    /// <summary>
    /// Registers the endpoints.
    /// </summary>
    /// <param name="endpoints">The endpoints.</param>
    // ReSharper disable once UnusedMember.Global
    static abstract void RegisterEndpoints(IEndpointRouteBuilder endpoints);
}
