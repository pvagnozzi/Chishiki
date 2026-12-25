// -----------------------------------------------------------------------------
// File:        EndpointsExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for EndpointsExtensions.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Web.Server.Payloads.Query;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Chishiki.Web.Server.Endpoints;

/// <summary>
/// Endpoints extensions.
/// </summary>
// ReSharper disable once UnusedType.Global
public static class EndpointsExtensions
{
    /// <summary>
    /// Adds policy names and tasks.
    /// </summary>
    /// <param name="builder">builder.</param>
    /// <param name="tags">Tags.</param>
    /// <param name="policyNames">Policy names</param>
    /// <returns></returns>
    public static RouteHandlerBuilder AddTagsAndPolicyNames(
        this RouteHandlerBuilder builder,
        string[]? tags = null,
        string[]? policyNames = null)
    {
        if (tags is not null)
        {
            _ = builder.WithTags(tags);
        }

        if (policyNames is not null)
        {
            _ = builder.RequireAuthorization(policyNames);
        }

        return builder;
    }

    /// <summary>
    /// Maps the paged list endpoints.
    /// </summary>
    /// <typeparam name="TKey">The key model type.</typeparam>
    /// <typeparam name="TModel">The detail model type.</typeparam>
    /// <param name="endpoints">The endpoints.</param>
    /// <param name="path">The path.</param>
    /// <param name="action">The action.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="policyNames">Policy names</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static IEndpointRouteBuilder MapGetById<TKey, TModel>(
        this IEndpointRouteBuilder endpoints,
        string path,
        Func<HttpContext, TKey, Guid, Task<TModel?>> action,
        string[]? tags = null,
        string[]? policyNames = null)
    {
        // GetById //
        var getByIdPath = $"{path}/{{id}}?correlationId={{correlationId}}";
        _ = endpoints
            .MapGet(getByIdPath, action)
            .AddTagsAndPolicyNames(tags, policyNames);
        return endpoints;
    }

    /// <summary>
    /// Maps the paged list endpoints.
    /// </summary>
    /// <typeparam name="TModel">Detail model type.</typeparam>
    /// <param name="endpoints">The endpoints.</param>
    /// <param name="path">The path.</param>
    /// <param name="action">The action.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="policyNames">Policy names</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static IEndpointRouteBuilder MapList<TModel>(
        this IEndpointRouteBuilder endpoints,
        string path,
        Func<HttpContext, ListQuery, Task<TModel[]>> action,
        string[]? tags = null,
        string[]? policyNames = null)
    {
        var listPath = $"{path}/list";
        _ = endpoints.MapPost(listPath,
            (HttpContext context, [FromBody] ListQuery model) =>
                action(context, model))
            .AddTagsAndPolicyNames(tags, policyNames);
        return endpoints;
    }

    /// <summary>
    /// Maps the paged list endpoints.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    /// <param name="endpoints">The endpoints.</param>
    /// <param name="path">The path.</param>
    /// <param name="action">The action.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="policyNames">Policy names</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static IEndpointRouteBuilder MapPagedList<TModel>(
        this IEndpointRouteBuilder endpoints,
        string path,
        Func<HttpContext, PagedListQuery, Task<PagedList<TModel>>> action,
        string[]? tags = null,
        string[]? policyNames = null)
    {
        var pagedListPath = $"{path}/list/paged";
        _ = endpoints.MapPost(pagedListPath,
            (HttpContext context, [FromBody] PagedListQuery model) =>
                action(context, model))
            .AddTagsAndPolicyNames(tags, policyNames);
        return endpoints;
    }

    /// <summary>
    /// Maps the model endpoints.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="endpoints">The endpoints.</param>
    /// <param name="path">The path.</param>
    /// <param name="action">The action.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="policyNames">Policy names</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static IEndpointRouteBuilder MapCreate<TModel>(
        this IEndpointRouteBuilder endpoints,
        string path,
        Func<HttpContext, TModel, Guid, Task> action,
        string[]? tags = null,
        string[]? policyNames = null)
    {
        var updatePath = $"{path}/{{id}}";
        _ = endpoints.MapPost(updatePath,
            (HttpContext context, [FromBody] TModel model,
                    [FromQuery(Name = "correlationId")] Guid? correlationId) =>
                action(context, model, correlationId ?? Guid.NewGuid()))
            .AddTagsAndPolicyNames(tags, policyNames);
        return endpoints;
    }

    /// <summary>
    /// Maps the model update endpoint.
    /// </summary>
    /// <typeparam name="TKey">Key type.</typeparam>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="endpoints">The endpoints.</param>
    /// <param name="path">The path.</param>
    /// <param name="action">The action.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="policyNames">Policy names</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static IEndpointRouteBuilder MapUpdate<TKey, TModel>(
        this IEndpointRouteBuilder endpoints,
        string path,
        Func<HttpContext, TKey, TModel, Guid, Task> action,
        string[]? tags = null,
        string[]? policyNames = null)
    {
        var updatePath = $"{path}/{{id}}";
        var endPoint = endpoints.MapPut(updatePath,
            (HttpContext context, TKey id, [FromBody] TModel model,
                    [FromQuery(Name = "correlationId")] Guid? correlationId) =>
                action(context, id, model, correlationId ?? Guid.NewGuid()))
            .AddTagsAndPolicyNames(tags, policyNames);
        return endpoints;
    }

    /// <summary>
    /// Maps the model delete endpoints.
    /// </summary>
    /// <typeparam name="TKey">Key type</typeparam>
    /// <param name="endpoints">The endpoints.</param>
    /// <param name="path">The path.</param>
    /// <param name="action">The action.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="policyNames">Policy names</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static IEndpointRouteBuilder MapDeleteByKey<TKey>(
        this IEndpointRouteBuilder endpoints,
        string path,
        Func<HttpContext, TKey, Guid, Task> action,
        string[]? tags = null,
        string[]? policyNames = null)
    {
        var deletePath = $"{path}/{{id}}";
        var endPoint = endpoints.MapDelete(deletePath,
            (HttpContext context, TKey id, [FromQuery(Name = "correlationId")] Guid? correlationId) =>
                action(context, id, correlationId ?? Guid.NewGuid()))
            .AddTagsAndPolicyNames(tags, policyNames);
        return endpoints;
    }

    /// <summary>
    /// Gets the client IP address from the HTTP context.
    /// Handles proxies, load balancers, and direct connections.
    /// </summary>
    /// <param name="httpContext">The HTTP context.</param>
    /// <returns>The client IP address.</returns>
    public static string GetClientIpAddress(this HttpContext httpContext)
    {
        // Check for X-Forwarded-For header (used by proxies and load balancers)
        var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            // X-Forwarded-For can contain multiple IPs (client, proxy1, proxy2, ...)
            // The first one is the original client
            var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (ips.Length > 0)
            {
                return ips[0].Trim();
            }
        }

        // Check for X-Real-IP header (used by some reverse proxies like nginx)
        var realIp = httpContext.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp))
        {
            return realIp.Trim();
        }

        // Fallback to RemoteIpAddress from connection
        var remoteIp = httpContext.Connection.RemoteIpAddress;
        if (remoteIp != null)
        {
            // Handle IPv6 localhost
            if (remoteIp.ToString() == "::1")
            {
                return "127.0.0.1";
            }

            // Map IPv6 to IPv4 if possible
            return remoteIp.IsIPv4MappedToIPv6 ? remoteIp.MapToIPv4().ToString() : remoteIp.ToString();
        }

        // Ultimate fallback
        return "0.0.0.0";
    }
}
