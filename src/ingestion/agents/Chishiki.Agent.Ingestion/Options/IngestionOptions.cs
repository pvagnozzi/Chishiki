// -----------------------------------------------------------------------------
// File:        IngestionOptions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Configuration options for the Kafka ingestion pipeline.
// Created:     2026-07-20
// Modified:    2026-07-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Agent.Ingestion.Options;

/// <summary>Configuration settings for the Chishiki ingestion pipeline (bound from "Ingestion" section).</summary>
public sealed class IngestionOptions
{
    /// <summary>Gets or sets the Kafka bootstrap servers address.</summary>
    public string BootstrapServers { get; set; } = "redpanda:9092";

    /// <summary>Gets or sets the Kafka topic for raw ingestion events.</summary>
    public string RawTopic { get; set; } = "chishiki.ingestion.raw";

    /// <summary>Gets or sets the Kafka topic for completed ingestion notifications.</summary>
    public string CompletedTopic { get; set; } = "chishiki.ingestion.completed";

    /// <summary>Gets or sets the dead-letter queue topic for failed ingestion events.</summary>
    public string DlqTopic { get; set; } = "chishiki.ingestion.dlq";

    /// <summary>Gets or sets the target chunk size in tokens (approximate word count).</summary>
    public int ChunkSize { get; set; } = 512;

    /// <summary>Gets or sets the number of overlapping tokens between consecutive chunks.</summary>
    public int ChunkOverlap { get; set; } = 64;

    /// <summary>Gets or sets the Kafka consumer group identifier.</summary>
    public string ConsumerGroup { get; set; } = "chishiki-ingestion";
}
