// -----------------------------------------------------------------------------
// File:        RateLimitHandler.cs
// Author:      Piergiorgio Vagnozzi
// Description: Converts HTTP provider cooldowns into broker-redelivery signals.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Globalization;
using System.Net;

namespace Chishiki.Microservices;

/// <summary>Recognizes 429 and GitHub's exhausted-quota 403 without logging response bodies or credentials.</summary>
/// <remarks>Framework DelegatingHandler supplies disposal. Install outside resilience handlers so cooldowns
/// reach the broker rather than being retried immediately. A fresh request is constructed on each delivery.</remarks>
public sealed class RateLimitHandler : DelegatingHandler
{
    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var exhausted = response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining)
            && remaining.Any(value => value == "0");
        if (response.StatusCode != HttpStatusCode.TooManyRequests
            && !(response.StatusCode == HttpStatusCode.Forbidden && exhausted))
        {
            return response;
        }

        var delay = GetCooldown(response, DateTimeOffset.UtcNow);
        response.Dispose();
        throw new RateLimitException(delay);
    }

    /// <summary>Reads Retry-After and reset headers conservatively, including absolute HTTP dates.</summary>
    /// <param name="response">The provider response.</param>
    /// <param name="now">The current UTC time.</param>
    /// <returns>The longest advertised cooldown, or one minute when no valid header exists.</returns>
    public static TimeSpan GetCooldown(HttpResponseMessage response, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(response);
        var delay = response.Headers.RetryAfter?.Delta
            ?? (response.Headers.RetryAfter?.Date is { } date ? date - now : TimeSpan.Zero);
        if (response.Headers.TryGetValues("X-RateLimit-Reset", out var resets)
            && long.TryParse(resets.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var epoch)
            && epoch is >= 0 and <= 253402300799)
        {
            var resetDelay = DateTimeOffset.FromUnixTimeSeconds(epoch) - now;
            if (resetDelay > delay)
                delay = resetDelay;
        }
        return delay > TimeSpan.Zero ? delay + TimeSpan.FromSeconds(1) : TimeSpan.FromMinutes(1);
    }
}
