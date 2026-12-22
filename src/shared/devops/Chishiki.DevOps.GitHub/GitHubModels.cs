// -----------------------------------------------------------------------------
// File:        GitHubModels.cs
// Author:      Piergiorgio Vagnozzi
// Description: Common GitHub response models retaining evolving API fields.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chishiki.DevOps.GitHub;

/// <summary>Retains identifiers and provider-specific fields for common GitHub entities.</summary>
public class GitHubEntity
{
    /// <summary>Gets or sets the numeric identifier.</summary>
    public long Id { get; set; }
    /// <summary>Gets or sets the GraphQL node identifier.</summary>
    [JsonPropertyName("node_id")]
    public string? NodeId { get; set; }
    /// <summary>Gets or sets fields not declared by this model; no response information is discarded.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalFields { get; set; } = [];
}

/// <summary>Represents a repository with all unmodeled fields retained.</summary>
public sealed class GitHubRepository : GitHubEntity
{
    /// <summary>Gets or sets the repository name.</summary>
    public string? Name { get; set; }
    /// <summary>Gets or sets the owner-qualified name.</summary>
    [JsonPropertyName("full_name")]
    public string? FullName { get; set; }
    /// <summary>Gets or sets whether the repository is private.</summary>
    public bool Private { get; set; }
    /// <summary>Gets or sets the default branch.</summary>
    [JsonPropertyName("default_branch")]
    public string? DefaultBranch { get; set; }
}

/// <summary>Represents an issue or pull request with provider-specific fields retained.</summary>
public sealed class GitHubIssue : GitHubEntity
{
    /// <summary>Gets or sets the repository-local issue or pull request number.</summary>
    public int Number { get; set; }
    /// <summary>Gets or sets the title.</summary>
    public string? Title { get; set; }
    /// <summary>Gets or sets the lifecycle state.</summary>
    public string? State { get; set; }
    /// <summary>Gets or sets the Markdown body.</summary>
    public string? Body { get; set; }
}

/// <summary>Represents an Actions workflow run.</summary>
public sealed class GitHubWorkflowRun : GitHubEntity
{
    /// <summary>Gets or sets the run status.</summary>
    public string? Status { get; set; }
    /// <summary>Gets or sets the result conclusion.</summary>
    public string? Conclusion { get; set; }
    /// <summary>Gets or sets the head commit SHA.</summary>
    [JsonPropertyName("head_sha")]
    public string? HeadSha { get; set; }
}
