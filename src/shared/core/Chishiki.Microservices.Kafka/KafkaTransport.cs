// -----------------------------------------------------------------------------
// File:        KafkaTransport.cs
// Author:      Piergiorgio Vagnozzi
// Description: Reusable Kafka configuration and acknowledged event publishing.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Confluent.Kafka;

namespace Chishiki.Microservices.Kafka;

/// <summary>Configures isolated Kafka consumers and secure broker connectivity.</summary>
public sealed class KafkaOptions
{
    /// <summary>Gets or sets bootstrap servers.</summary>
    public string BootstrapServers { get; set; } = "localhost:9092";
    /// <summary>Gets or sets the versioned change topic.</summary>
    public string Topic { get; set; } = "chishiki.security.imported.v1";
    /// <summary>Gets or sets the normalization consumer group.</summary>
    public string GroupId { get; set; } = "chishiki-security-normalization-v1";
    /// <summary>Gets or sets transport security; use SASL SSL outside trusted local networks.</summary>
    public SecurityProtocol SecurityProtocol { get; set; } = SecurityProtocol.Plaintext;
    /// <summary>Gets or sets the authentication mechanism.</summary>
    public SaslMechanism? SaslMechanism { get; set; }
    /// <summary>Gets or sets the secret-provider supplied username.</summary>
    public string? SaslUsername { get; set; }
    /// <summary>Gets or sets the secret-provider supplied password.</summary>
    public string? SaslPassword { get; set; }

    /// <summary>Builds an idempotent all-replica-acknowledged producer configuration.</summary>
    /// <returns>The producer settings.</returns>
    public ProducerConfig Producer() => new()
    {
        BootstrapServers = BootstrapServers,
        SecurityProtocol = SecurityProtocol,
        SaslMechanism = SaslMechanism,
        SaslUsername = SaslUsername,
        SaslPassword = SaslPassword,
        EnableIdempotence = true,
        Acks = Acks.All,
        MessageTimeoutMs = 30000,
        AllowAutoCreateTopics = false
    };

    /// <summary>Builds a manual-commit consumer; offsets are never acknowledged before durable processing.</summary>
    /// <returns>The consumer settings.</returns>
    public ConsumerConfig Consumer() => new()
    {
        BootstrapServers = BootstrapServers,
        SecurityProtocol = SecurityProtocol,
        SaslMechanism = SaslMechanism,
        SaslUsername = SaslUsername,
        SaslPassword = SaslPassword,
        GroupId = GroupId,
        EnableAutoCommit = false,
        EnableAutoOffsetStore = false,
        AutoOffsetReset = AutoOffsetReset.Earliest,
        AllowAutoCreateTopics = false,
        MaxPollIntervalMs = 300000
    };
}

/// <summary>Publishes small immutable-record references; the caller owns its transactional database outbox.</summary>
/// <param name="options">Kafka configuration.</param>
public sealed class KafkaPublisher(KafkaOptions options) : Disposable
{
    private readonly IProducer<string, string> _producer = new ProducerBuilder<string, string>(options.Producer()).Build();

    /// <summary>Waits for broker acknowledgement before returning.</summary>
    /// <param name="key">Stable source-record key for partition affinity.</param>
    /// <param name="value">Bounded versioned event JSON, excluding source payloads and credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing acknowledged delivery.</returns>
    public async Task PublishAsync(string key, string value, CancellationToken cancellationToken)
    {
        _ = await _producer.ProduceAsync(options.Topic, new Message<string, string> { Key = key, Value = value },
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void DisposeManaged() => _producer.Dispose();
}
