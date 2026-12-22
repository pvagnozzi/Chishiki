// -----------------------------------------------------------------------------
// File:        GrainModels.cs
// Author:      Piergiorgio Vagnozzi
// Description: Shared data transfer objects and state records used across all Orleans grains.
// Created:     2026-07-20
// Modified:    2026-07-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Orleans.Contracts.Models;

// ── Chat / Session ────────────────────────────────────────────────────────────

/// <summary>Represents a single message in a conversation.</summary>
[Alias("ConversationMessage")]
[GenerateSerializer]
public sealed record ConversationMessage
{
    /// <summary>Gets the role of the message sender.</summary>
    [Id(0)] public string Role { get; init; } = string.Empty;

    /// <summary>Gets the text content of the message.</summary>
    [Id(1)] public string Content { get; init; } = string.Empty;

    /// <summary>Gets the UTC timestamp when the message was created.</summary>
    [Id(2)] public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>Persisted state for an <see cref="Interfaces.IAgentSessionGrain"/>.</summary>
[Alias("AgentSessionState")]
[GenerateSerializer]
public sealed class AgentSessionState
{
    /// <summary>Gets or sets the conversation message history.</summary>
    [Id(0)] public List<ConversationMessage> Messages { get; set; } = [];

    /// <summary>Gets or sets the model alias used in this session.</summary>
    [Id(1)] public string Model { get; set; } = "default";

    /// <summary>Gets or sets the session language code (e.g. "en", "it").</summary>
    [Id(2)] public string Language { get; set; } = "en";

    /// <summary>Gets or sets the UTC timestamp of the last activity.</summary>
    [Id(3)] public DateTimeOffset LastActivity { get; set; } = DateTimeOffset.UtcNow;
}

// ── LLM Job ───────────────────────────────────────────────────────────────────

/// <summary>Persisted state for an <see cref="Interfaces.ILlmJobGrain"/>.</summary>
[Alias("LlmJobState")]
[GenerateSerializer]
public sealed class LlmJobState
{
    /// <summary>Gets or sets the accumulated token text so far.</summary>
    [Id(0)] public List<string> Tokens { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether the job has completed.</summary>
    [Id(1)] public bool IsComplete { get; set; }

    /// <summary>Gets or sets the model used for this job.</summary>
    [Id(2)] public string Model { get; set; } = string.Empty;

    /// <summary>Gets or sets the error message if the job failed.</summary>
    [Id(3)] public string? Error { get; set; }
}

// ── RAG ───────────────────────────────────────────────────────────────────────

/// <summary>Represents the result of a RAG query.</summary>
[Alias("RagResult")]
[GenerateSerializer]
public sealed record RagResult
{
    /// <summary>Gets the generated answer text.</summary>
    [Id(0)] public string Answer { get; init; } = string.Empty;

    /// <summary>Gets the list of source document identifiers used to generate the answer.</summary>
    [Id(1)] public IReadOnlyList<string> SourceIds { get; init; } = [];
}

// ── DMS ───────────────────────────────────────────────────────────────────────

/// <summary>Metadata for a document managed by the DMS grain.</summary>
[Alias("DocumentMetadata")]
[GenerateSerializer]
public sealed record DocumentMetadata
{
    /// <summary>Gets the unique document identifier.</summary>
    [Id(0)] public Guid Id { get; init; }

    /// <summary>Gets the original filename.</summary>
    [Id(1)] public string FileName { get; init; } = string.Empty;

    /// <summary>Gets the MIME type of the document.</summary>
    [Id(2)] public string MimeType { get; init; } = string.Empty;

    /// <summary>Gets the MinIO object key for the stored content.</summary>
    [Id(3)] public string ObjectKey { get; init; } = string.Empty;

    /// <summary>Gets the document size in bytes.</summary>
    [Id(4)] public long SizeBytes { get; init; }

    /// <summary>Gets the UTC timestamp when the document was uploaded.</summary>
    [Id(5)] public DateTimeOffset UploadedAt { get; init; } = DateTimeOffset.UtcNow;
}

// ── File System ───────────────────────────────────────────────────────────────

/// <summary>Represents an entry in the agent virtual file system.</summary>
[Alias("FileEntry")]
[GenerateSerializer]
public sealed record FileEntry
{
    /// <summary>Gets the virtual path of the file.</summary>
    [Id(0)] public string Path { get; init; } = string.Empty;

    /// <summary>Gets the MinIO object key for the file content.</summary>
    [Id(1)] public string ObjectKey { get; init; } = string.Empty;

    /// <summary>Gets the file size in bytes.</summary>
    [Id(2)] public long SizeBytes { get; init; }

    /// <summary>Gets the UTC timestamp when the file was last written.</summary>
    [Id(3)] public DateTimeOffset LastModified { get; init; } = DateTimeOffset.UtcNow;
}

// ── Wiki ─────────────────────────────────────────────────────────────────────

/// <summary>Represents a page in the LLMWiki.</summary>
[Alias("WikiPage")]
[GenerateSerializer]
public sealed record WikiPage
{
    /// <summary>Gets the unique page identifier.</summary>
    [Id(0)] public Guid Id { get; init; }

    /// <summary>Gets the page title.</summary>
    [Id(1)] public string Title { get; init; } = string.Empty;

    /// <summary>Gets the Markdown content of the page.</summary>
    [Id(2)] public string Content { get; init; } = string.Empty;

    /// <summary>Gets the language code of the page (e.g. "en", "it").</summary>
    [Id(3)] public string Language { get; init; } = "en";

    /// <summary>Gets the canonical page identifier shared across language variants.</summary>
    [Id(4)] public Guid CanonicalId { get; init; }

    /// <summary>Gets the comma-separated tags for the page.</summary>
    [Id(5)] public string Tags { get; init; } = string.Empty;

    /// <summary>Gets the UTC timestamp of the last update.</summary>
    [Id(6)] public DateTimeOffset UpdatedAt { get; init; } = DateTimeOffset.UtcNow;
}
