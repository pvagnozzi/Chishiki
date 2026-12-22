// -----------------------------------------------------------------------------
// File:        ProviderRetryPolicy.cs
// Author:      Piergiorgio Vagnozzi
// Description: Broker redelivery policy preserving provider cooldowns and retry bounds.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using MassTransit;
using MassTransit.RetryPolicies;

namespace Chishiki.Microservices;

/// <summary>Schedules at most twelve transient redeliveries, preserving the provider's minimum cooldown.</summary>
public sealed class ProviderRetryPolicy : IRetryPolicy
{
    /// <inheritdoc />
    public bool IsHandled(Exception exception) => RetryPolicy.IsTransient(exception);
    /// <inheritdoc />
    public void Probe(ProbeContext context) => context.Set(new { Policy = "ProviderCooldown", Limit = 12 });
    /// <inheritdoc />
    public RetryPolicyContext<T> CreatePolicyContext<T>(T context) where T : class, PipeContext =>
        new PolicyContext<T>(this, context);

    private sealed class PolicyContext<T>(ProviderRetryPolicy policy, T context)
        : Chishiki.Disposable, RetryPolicyContext<T> where T : class, PipeContext
    {
        private readonly CancellationTokenSource _cancellation =
            CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
        public T Context { get; } = context;
        public bool CanRetry(Exception exception, out RetryContext<T> retryContext)
        {
            retryContext = new Attempt<T>(Context, exception, 0, _cancellation.Token);
            return policy.IsHandled(exception) && !_cancellation.IsCancellationRequested;
        }
        public Task RetryFaulted(Exception exception) => Task.CompletedTask;
        public void Cancel() => _cancellation.Cancel();
        protected override void Dispose(bool disposing)
        {
            if (disposing && !DisposedValue)
                _cancellation.Dispose();
            base.Dispose(disposing);
        }
    }

    private sealed class Attempt<T>(T context, Exception exception, int count, CancellationToken cancellationToken)
        : BaseRetryContext<T>(context, exception, count, cancellationToken), RetryContext<T> where T : class, PipeContext
    {
        public override TimeSpan? Delay => RetryPolicy.Delay(RetryCount, Exception);
        bool RetryContext<T>.CanRetry(Exception nextException, out RetryContext<T> retryContext)
        {
            retryContext = new Attempt<T>(Context, nextException, RetryCount + 1, CancellationToken);
            return RetryAttempt < 12 && RetryPolicy.IsTransient(nextException);
        }
    }
}
