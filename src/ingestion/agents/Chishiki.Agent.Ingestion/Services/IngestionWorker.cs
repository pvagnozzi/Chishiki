// -----------------------------------------------------------------------------
// File:        IngestionWorker.cs
// Author:      Piergiorgio Vagnozzi
// Description: BackgroundService that consumes raw ingestion events from Kafka and processes them.
// Created:     2026-07-20
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Diagnostics;
using Chishiki.Agent.Ingestion.Models;
using Chishiki.Agent.Ingestion.Options;
using Chishiki.Core;

namespace Chishiki.Agent.Ingestion.Services;

/// <summary>
/// Hosted background service that consumes <see cref="IngestionEvent"/> messages from the
/// raw Kafka topic, chunks the referenced document text, and publishes a completion event.
/// </summary>
internal sealed partial class IngestionWorker(
    IOptions<IngestionOptions> options,
    DocumentIngestionProcessor processor,
    ILogger<IngestionWorker> logger) : BackgroundService
{
    /// <summary>The validated Kafka settings.</summary>
    private readonly IngestionOptions _options = options.Value;

    #region LoggerMessage

    /// <summary>Logs the subscribed source topic.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "IngestionWorker started — subscribing to topic '{Topic}'")]
    private partial void LogWorkerStarted(string topic);

    /// <summary>Logs a decoded document request.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Received ingestion event {RequestId}")]
    private partial void LogEventReceived(Guid requestId);

    /// <summary>Logs durable document completion.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Processed ingestion event {RequestId}: {ChunkCount} chunks produced")]
    private partial void LogEventProcessed(Guid requestId, int chunkCount);

    /// <summary>Logs a request forwarded to the dead-letter queue.</summary>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to process ingestion event {RequestId} ({FailureKind}) — sending to DLQ")]
    private partial void LogEventFailed(Guid requestId, string failureKind);

    /// <summary>Logs the end of the consumer lifecycle.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "IngestionWorker stopped")]
    private partial void LogWorkerStopped();

    /// <summary>Logs a Kafka consumer failure.</summary>
    [LoggerMessage(Level = LogLevel.Error, Message = "Kafka consume error — stopping worker")]
    private partial void LogWorkerError(Exception ex);

    #endregion

    /// <summary>Executes the Kafka consumer loop until cancellation is requested.</summary>
    /// <param name="stoppingToken">Token signalled when the host is shutting down.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.ConsumerGroup,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
        };

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            EnableIdempotence = true,
            Acks = Acks.All,
        };

        LogWorkerStarted(_options.RawTopic);

        using var consumer = new ConsumerBuilder<Ignore, string>(consumerConfig).Build();
        using var dlqProducer = new ProducerBuilder<Null, string>(producerConfig).Build();

        consumer.Subscribe(_options.RawTopic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<Ignore, string>? result = null;

                try
                {
                    result = consumer.Consume(TimeSpan.FromSeconds(1));
                }
                catch (ConsumeException ex)
                {
                    LogWorkerError(ex);
                    throw;
                }

                if (result is null)
                    continue;
                if (result.Message?.Value is null)
                {
                    // Kafka tombstones contain no ingestion request but still need an acknowledged offset.
                    consumer.Commit(result);
                    continue;
                }

                IngestionEvent? evt = null;

                try
                {
                    evt = JsonSerializer.Deserialize<IngestionEvent>(result.Message.Value);
                }
                catch (JsonException ex)
                {
                    LogEventFailed(Guid.Empty, ex.GetType().Name);
                    _ = await dlqProducer.ProduceAsync(_options.DlqTopic,
                        new Message<Null, string> { Value = result.Message.Value }, stoppingToken);
                    consumer.Commit(result);
                    continue;
                }

                if (evt is null)
                {
                    LogEventFailed(Guid.Empty, "NullPayload");
                    _ = await dlqProducer.ProduceAsync(_options.DlqTopic,
                        new Message<Null, string> { Value = result.Message.Value }, stoppingToken);
                    consumer.Commit(result);
                    continue;
                }

                LogEventReceived(evt.RequestId);
                using var activity = IngestionTelemetry.Start("kafka-document");
                var started = Stopwatch.GetTimestamp();

                try
                {
                    var completed = await processor.ProcessAsync(evt, stoppingToken);
                    _ = await dlqProducer.ProduceAsync(_options.CompletedTopic,
                        new Message<Null, string> { Value = JsonSerializer.Serialize(completed) }, stoppingToken);
                    consumer.Commit(result);
                    IngestionTelemetry.Record("kafka-document", "success", started);
                    LogEventProcessed(evt.RequestId, completed.ChunkCount);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    IngestionTelemetry.Record("kafka-document", "failure", started);
                    LogEventFailed(evt.RequestId, ex.GetType().Name);

                    // Forward to DLQ so the message is not silently lost.
                    var dlqPayload = result.Message.Value;
                    _ = await dlqProducer.ProduceAsync(
                        _options.DlqTopic,
                        new Message<Null, string> { Value = dlqPayload },
                        stoppingToken);

                    consumer.Commit(result);
                }
            }
        }
        finally
        {
            consumer.Close();
            LogWorkerStopped();
        }
    }
}
