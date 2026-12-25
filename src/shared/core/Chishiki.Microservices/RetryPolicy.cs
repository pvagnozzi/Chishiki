// -----------------------------------------------------------------------------
// File:        RetryPolicy.cs
// Author:      Piergiorgio Vagnozzi
// Description: Shared transient-failure classification and provider cooldown policy.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;

namespace Chishiki.Microservices;

/// <summary>Signals a provider cooldown without consuming a worker slot while waiting.</summary>
/// <param name="retryAfter">Minimum delay required by the provider.</param>
public sealed class RateLimitException(TimeSpan retryAfter) : Exception("The provider requires a cooldown.")
{
    /// <summary>Gets the required cooldown.</summary>
    public TimeSpan RetryAfter { get; } = retryAfter > TimeSpan.Zero ? retryAfter : TimeSpan.FromMinutes(1);
}

/// <summary>Classifies retryable faults and computes bounded exponential backoff with jitter.</summary>
public static class RetryPolicy
{
    /// <summary>Determines whether a fault can be retried without changing its input.</summary>
    /// <param name="exception">The observed failure.</param>
    /// <returns>True for rate limits, transport failures and temporary server failures.</returns>
    public static bool IsTransient(Exception exception) => exception switch
    {
        RateLimitException => true,
        HttpRequestException { StatusCode: null } => true,
        HttpRequestException { StatusCode: HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests } => true,
        HttpRequestException { StatusCode: { } status } => (int)status >= 500,
        TimeoutException => true,
        System.Data.Common.DbException { IsTransient: true } => true,
        Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException => true,
        _ => false
    };

    /// <summary>Calculates retry delay; provider cooldowns are never shortened by the backoff cap.</summary>
    /// <param name="attempt">Zero-based redelivery attempt.</param>
    /// <param name="exception">The observed failure.</param>
    /// <returns>The delay before the next broker delivery.</returns>
    public static TimeSpan Delay(int attempt, Exception exception)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(attempt);
        var backoff = TimeSpan.FromSeconds(Math.Min(3600, 5 * Math.Pow(2, Math.Min(attempt, 10)))
            + (Random.Shared.NextDouble() * 5));
        return exception is RateLimitException limit && limit.RetryAfter > backoff ? limit.RetryAfter : backoff;
    }
}
