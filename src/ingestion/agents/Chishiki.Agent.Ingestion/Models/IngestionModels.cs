// -----------------------------------------------------------------------------
// File:        IngestionModels.cs
// Author:      Piergiorgio Vagnozzi
// Description: Data transfer records for the Kafka-based ingestion pipeline.
// Created:     2026-07-20
// Modified:    2026-07-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Agent.Ingestion.Models;

/// <summary>Represents an incoming request to ingest a document into the knowledge base.</summary>
/// <param name="TenantId">The tenant that owns this ingestion request.</param>
/// <param name="CorpusId">The corpus (knowledge base partition) to ingest into.</param>
/// <param name="SourceUri">URI of the source document (HTTP URL, file path, or object key).</param>
/// <param name="MimeType">MIME type of the source document (e.g. <c>application/pdf</c>).</param>
/// <param name="FileName">Original filename of the document.</param>
public sealed record IngestionRequest(
    string TenantId,
    string CorpusId,
    string SourceUri,
    string MimeType,
    string FileName);

/// <summary>Kafka event published to <c>chishiki.ingestion.raw</c> when a document is queued for ingestion.</summary>
/// <param name="RequestId">Unique identifier for this ingestion request.</param>
/// <param name="TenantId">The tenant that owns this event.</param>
/// <param name="CorpusId">The target corpus identifier.</param>
/// <param name="SourceUri">URI of the source document.</param>
/// <param name="MimeType">MIME type of the source document.</param>
/// <param name="FileName">Original filename of the document.</param>
/// <param name="ReceivedAt">UTC timestamp when the event was created.</param>
public sealed record IngestionEvent(
    Guid RequestId,
    string TenantId,
    string CorpusId,
    string SourceUri,
    string MimeType,
    string FileName,
    DateTimeOffset ReceivedAt);

/// <summary>Represents a single text chunk produced during document ingestion, ready for embedding.</summary>
/// <param name="ChunkId">Unique identifier for this chunk (e.g. <c>{documentId}_{chunkIndex}</c>).</param>
/// <param name="TenantId">The tenant that owns this chunk.</param>
/// <param name="CorpusId">The target corpus identifier.</param>
/// <param name="DocumentId">The parent document identifier.</param>
/// <param name="ChunkIndex">Zero-based index of this chunk within the document.</param>
/// <param name="Text">The text content of this chunk.</param>
/// <param name="Metadata">Optional key-value metadata attached to the chunk (e.g. page number, section).</param>
public sealed record ChunkMessage(
    string ChunkId,
    string TenantId,
    string CorpusId,
    Guid DocumentId,
    int ChunkIndex,
    string Text,
    Dictionary<string, string> Metadata);

/// <summary>Kafka event published to <c>chishiki.ingestion.completed</c> when all chunks have been ingested.</summary>
/// <param name="DocumentId">The document identifier that was fully ingested.</param>
/// <param name="TenantId">The tenant that owns this document.</param>
/// <param name="CorpusId">The corpus the document was ingested into.</param>
/// <param name="ChunkCount">Total number of chunks produced from the document.</param>
/// <param name="CompletedAt">UTC timestamp when ingestion completed.</param>
public sealed record IngestionCompletedEvent(
    Guid DocumentId,
    string TenantId,
    string CorpusId,
    int ChunkCount,
    DateTimeOffset CompletedAt);
