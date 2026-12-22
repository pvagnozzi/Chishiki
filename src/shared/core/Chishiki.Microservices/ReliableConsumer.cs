// -----------------------------------------------------------------------------
// File:        ReliableConsumer.cs
// Author:      Piergiorgio Vagnozzi
// Description: Reusable consumers and compensating saga activity foundations.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using MassTransit;
using Microsoft.Extensions.Logging;

namespace Chishiki.Microservices;

/// <summary>Retries transient failures using durable delayed broker delivery, not long in-memory sleeps.</summary>
/// <typeparam name="TMessage">The versioned message contract.</typeparam>
/// <param name="logger">The diagnostics sink.</param>
public abstract partial class ReliableConsumer<TMessage>(ILogger logger) : IConsumer<TMessage>
    where TMessage : class
{
    /// <inheritdoc />
    public async Task Consume(ConsumeContext<TMessage> context)
    {
        try
        {
            await HandleAsync(context).ConfigureAwait(false);
        }
        catch (Exception exception) when (!context.CancellationToken.IsCancellationRequested
            && RetryPolicy.IsTransient(exception))
        {
            var delay = RetryPolicy.Delay(context.GetRedeliveryCount(), exception);
            Retrying(logger, typeof(TMessage).Name, delay.TotalSeconds);
            // Rethrow to the redelivery middleware OUTSIDE the inbox/outbox. Returning successfully here
            // would mark the original MessageId as consumed and suppress the redelivery as a duplicate.
            throw;
        }
    }

    /// <summary>Processes one idempotent unit of work. Publish follow-up messages through the consume context.</summary>
    /// <param name="context">Message metadata, scoped outbox and cancellation.</param>
    /// <returns>A task representing completion of durable work.</returns>
    protected abstract Task HandleAsync(ConsumeContext<TMessage> context);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Redelivering {MessageType} after {DelaySeconds} seconds")]
    private static partial void Retrying(ILogger logger, string messageType, double delaySeconds);
}

/// <summary>Reusable Courier activity foundation for durable forward execution and reverse-order compensation.</summary>
/// <remarks>Implement idempotent steps and compensation; use persisted routing slips, never in-memory undo lists.
/// Compensation failures are distinct failures requiring recovery, not successful rollback.</remarks>
/// <typeparam name="TArguments">Forward step arguments.</typeparam>
/// <typeparam name="TLog">Persisted compensation data, excluding secrets.</typeparam>
public abstract class CompensatingActivity<TArguments, TLog> : IActivity<TArguments, TLog>
    where TArguments : class where TLog : class
{
    /// <inheritdoc />
    public abstract Task<ExecutionResult> Execute(ExecuteContext<TArguments> context);

    /// <inheritdoc />
    public abstract Task<CompensationResult> Compensate(CompensateContext<TLog> context);
}
