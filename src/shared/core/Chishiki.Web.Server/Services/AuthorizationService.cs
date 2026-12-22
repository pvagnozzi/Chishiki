// -----------------------------------------------------------------------------
// File:        AuthorizationService.cs
// Author:      Piergiorgio Vagnozzi
// Description: Provides the authorization service and logs authorization outcomes.
// Created:     2026-09-27
// Modified:    2026-10-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Chishiki.Web.Server.Services;

/// <summary>
/// Authorization service.
/// </summary>
/// <seealso cref="Service" />
public partial class AuthorizationService(ILogger<AuthorizationService> logger) : Service(logger)
{
    /// <summary>
    /// Determines whether [is authorized asynchronous] [the specified context].
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    ///   <c>true</c> if [is authorized] true; otherwise, <c>false</c>.
    /// </returns>
    public async Task<bool> IsAuthorizedAsync(HttpContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            LogAuthorizationCheckStarted(context);
            var result = await CheckAuthorizationAsync(context, cancellationToken);

            if (result)
            {
                LogAuthorizationGranted(context);
            }
            else
            {
                LogAuthorizationDenied(context);
            }

            return result;
        }
        catch (Exception ex)
        {
            LogAuthorizationCheckFailed(context, ex);
            return false;
        }
    }

    /// <summary>
    /// Checks the authorization asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns></returns>
    protected virtual Task<bool> CheckAuthorizationAsync(HttpContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    /// <summary>Logs that an authorization check has started.</summary>
    [LoggerMessage(EventId = 1, Level = LogLevel.Trace, Message = "Checking authorization for {HttpContext}")]
    private partial void LogAuthorizationCheckStarted(object? httpContext);

    /// <summary>Logs that an authorization check granted access.</summary>
    [LoggerMessage(EventId = 2, Level = LogLevel.Trace, Message = "Checking authorization for {HttpContext}: ok")]
    private partial void LogAuthorizationGranted(object? httpContext);

    /// <summary>Logs that an authorization check denied access.</summary>
    [LoggerMessage(EventId = 3, Level = LogLevel.Warning, Message = "Checking authorization for {HttpContext}: denied")]
    private partial void LogAuthorizationDenied(object? httpContext);

    /// <summary>Logs an authorization check failure.</summary>
    [LoggerMessage(EventId = 4, Level = LogLevel.Critical, Message = "Checking authorization for {HttpContext} failed.")]
    private partial void LogAuthorizationCheckFailed(object? httpContext, Exception exception);
}
