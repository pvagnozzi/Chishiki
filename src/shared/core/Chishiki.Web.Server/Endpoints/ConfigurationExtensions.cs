// -----------------------------------------------------------------------------
// File:        ConfigurationExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for ConfigurationExtensions.
// Created:     2026-09-27
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Reflection;
using Chishiki.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Chishiki.Web.Server.Endpoints;

/// <summary>
/// API Configuration extensions.
/// </summary>
public static class ConfigurationExtensions
{
    /// <summary>Stores endpoints for this type's operations.</summary>
    private static readonly List<Type> _endpoints = [];

    /// <summary>
    /// Adds the swagger information.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <returns></returns>
    public static IServiceCollection AddSwagger(this IServiceCollection services) =>
        services
            .AddEndpointsApiExplorer();

    /// <summary>
    /// Uses the swagger support.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="app">The application.</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMethodReturnValue.Global
    public static T UseSwaggerSupport<T>(this T app)
        where T : IApplicationBuilder
    {
        _ = app
            .UseSwagger()
            .UseSwaggerUI();
        return app;
    }

    /// <summary>
    /// Registers the endpoints.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="type">The type.</param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException">Type {type.FullName} does not implement {nameof(IEndpoint)}</exception>
    // ReSharper disable once MemberCanBePrivate.Global
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Type type)
    {
        if (!type.IsAssignableTo(typeof(IEndpoint)))
        {
            throw new InvalidOperationException($"Type {type.FullName} does not implement {nameof(IEndpoint)}");
        }

        _endpoints.Add(type);
        type.InvokeStaticMethod("RegisterServices", typeof(IServiceCollection), services);
        return services;
    }

    /// <summary>
    /// Adds the endpoints.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="types">The types.</param>
    /// <returns></returns>
    // ReSharper disable once MemberCanBePrivate.Global
    public static IServiceCollection AddEndpoints(this IServiceCollection services, IEnumerable<Type> types)
    {
        foreach (var type in types)
        {
            _ = services.AddEndpoints(type);
        }

        return services;
    }

    /// <summary>
    /// Adds the endpoints.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="assembly">The assembly.</param>
    /// <returns></returns>
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly? assembly = null) =>
        services.AddEndpoints((assembly ?? Assembly.GetEntryAssembly()!).GetTypesImplementing(typeof(IEndpoint)));

    /// <summary>
    /// Adds the endpoints.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="assemblies">The assemblies.</param>
    /// <returns></returns>
    public static IServiceCollection AddEndpoints(this IServiceCollection services, IEnumerable<Assembly> assemblies)
    {
        foreach (var asm in assemblies)
        {
            _ = services.AddEndpoints(asm);
        }

        return services;
    }

    /// <summary>
    /// Uses the endpoints.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="host">The host.</param>
    /// <returns></returns>
    public static T UseEndpoints<T>(this T host) where T : IEndpointRouteBuilder
    {
        foreach (var type in _endpoints)
        {
            type.InvokeStaticMethod("RegisterEndpoints", typeof(IEndpointRouteBuilder), host);
        }

        return host;
    }
}
