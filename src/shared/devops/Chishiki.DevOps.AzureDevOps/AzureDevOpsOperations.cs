// -----------------------------------------------------------------------------
// File:        AzureDevOpsOperations.cs
// Author:      Piergiorgio Vagnozzi
// Description: Common typed Azure DevOps operations and extensible response models.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Common Azure DevOps entity fields without discarding evolving response data.</summary>
public sealed class AzureDevOpsEntity
{
    /// <summary>Gets or sets the identifier; APIs may use strings, GUIDs or integers.</summary>
    public JsonElement Id { get; set; }
    /// <summary>Gets or sets the name, when present.</summary>
    public string? Name { get; set; }
    /// <summary>Gets or sets the REST URL.</summary>
    public string? Url { get; set; }
    /// <summary>Gets or sets unmodeled response fields, including status, links and nested objects.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalFields { get; set; } = [];
}

/// <summary>Convenience methods over the unrestricted Azure DevOps REST transport.</summary>
public sealed partial class AzureDevOpsClient
{
    /// <summary>Enumerates organization projects.</summary>
    /// <param name="query">Optional list filters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Projects across continuation pages.</returns>
    public IAsyncEnumerable<AzureDevOpsEntity> EnumerateProjectsAsync(IReadOnlyDictionary<string, string>? query = null,
        CancellationToken cancellationToken = default) => EnumerateAsync<AzureDevOpsEntity>("_apis/projects", query, cancellationToken: cancellationToken);

    /// <summary>Queues a build using the caller's complete documented request.</summary>
    /// <param name="project">Project identifier or name.</param>
    /// <param name="request">Build definition, parameters, source branch and other fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The queued build; this does not wait for completion.</returns>
    public Task<DevOpsResponse<AzureDevOpsEntity>> QueueBuildAsync(string project, object request, CancellationToken cancellationToken = default) =>
        Project(project, "build", "builds").SendAsync<AzureDevOpsEntity>(HttpMethod.Post, request, cancellationToken: cancellationToken);

    /// <summary>Starts a YAML pipeline run.</summary>
    /// <param name="project">Project identifier or name.</param>
    /// <param name="pipelineId">Pipeline identifier.</param>
    /// <param name="request">Resources, variables, template parameters or preview settings.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The acknowledged pipeline run or preview response.</returns>
    public Task<DevOpsResponse<AzureDevOpsEntity>> RunPipelineAsync(string project, string pipelineId, object request,
        CancellationToken cancellationToken = default) => Project(project, "pipelines", Segment(pipelineId) + "/runs")
            .SendAsync<AzureDevOpsEntity>(HttpMethod.Post, request, cancellationToken: cancellationToken);

    /// <summary>Creates a work item using the required JSON Patch representation.</summary>
    /// <param name="project">Project identifier or name.</param>
    /// <param name="type">Work item type, such as Bug or User Story.</param>
    /// <param name="operations">Documented JSON Patch operations, including fields and relations.</param>
    /// <param name="query">Optional validation, bypass-rules and notification switches.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created work item and HTTP metadata.</returns>
    public Task<DevOpsResponse<AzureDevOpsEntity>> CreateWorkItemAsync(string project, string type, IReadOnlyList<object> operations,
        IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operations);
        cancellationToken.ThrowIfCancellationRequested();
        var path = Project(project, "wit", "workitems/$" + Segment(type)).Path;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(operations, JsonOptions);
        if (bytes.Length > Options.MaximumRequestBytes)
            throw new InvalidDataException("The JSON Patch request exceeds the configured byte limit.");
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json-patch+json");
        return SendContentAsync<AzureDevOpsEntity>(HttpMethod.Post, path, content, query, cancellationToken: cancellationToken);
    }
}
