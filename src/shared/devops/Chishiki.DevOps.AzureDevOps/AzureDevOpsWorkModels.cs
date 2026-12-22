// -----------------------------------------------------------------------------
// File:        AzureDevOpsWorkModels.cs
// Author:      Piergiorgio Vagnozzi
// Description: Lossless work-tracking response models and JSON Patch requests.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Represents an extensible work item, including fields, relations and server-specific metadata.</summary>
public sealed class AzureDevOpsWorkItem
{
    /// <summary>Gets or sets the work-item identifier.</summary>
    public int Id { get; set; }
    /// <summary>Gets or sets the revision used for optimistic concurrency tests.</summary>
    public int Rev { get; set; }
    /// <summary>Gets or sets the REST URL.</summary>
    public string? Url { get; set; }
    /// <summary>Gets or sets all built-in and custom work-item fields.</summary>
    public Dictionary<string, JsonElement> Fields { get; set; } = [];
    /// <summary>Gets or sets expanded relations; relation indices are valid only for this revision.</summary>
    public List<AzureDevOpsWorkItemRelation> Relations { get; set; } = [];
    /// <summary>Gets or sets additional provider-specific response fields.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalFields { get; set; } = [];
}

/// <summary>Represents a work-item link or attachment relation.</summary>
public sealed class AzureDevOpsWorkItemRelation
{
    /// <summary>Gets or sets the relation type.</summary>
    public string? Rel { get; set; }
    /// <summary>Gets or sets the target URL; this model does not authorize outbound HTTP requests.</summary>
    public string? Url { get; set; }
    /// <summary>Gets or sets relation attributes such as name, comment and lock state.</summary>
    public Dictionary<string, JsonElement> Attributes { get; set; } = [];
    /// <summary>Gets or sets unmodeled relation data.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalFields { get; set; } = [];
}

/// <summary>Retains items and metadata from an Azure DevOps list envelope.</summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class AzureDevOpsList<T>
{
    /// <summary>Gets or sets the reported count.</summary>
    public int Count { get; set; }
    /// <summary>Gets or sets the returned items.</summary>
    public List<T> Value { get; set; } = [];
    /// <summary>Gets or sets provider-specific metadata.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalFields { get; set; } = [];
}

/// <summary>Represents JSON Patch, including explicit null field values and revision tests.</summary>
/// <param name="Op">add, remove, replace, move, copy or test.</param>
/// <param name="Path">JSON Pointer target; escape slash as ~1 and tilde as ~0 inside field names.</param>
/// <param name="Value">The JSON value, including null to clear a field.</param>
/// <param name="From">Source JSON Pointer for move/copy.</param>
public sealed record AzureDevOpsPatchOperation(string Op, string Path, object? Value = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? From = null);
