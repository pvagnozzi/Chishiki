// -----------------------------------------------------------------------------
// File:        AzureDevOpsWorkItemsClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: Manages work items, WIQL, saved queries, history, comments, relations and attachments.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Manages work items, WIQL, saved queries, history, comments, relations and attachments.</summary>
/// <param name="client">The owner transport; this facade does not own its lifetime.</param>
public sealed class AzureDevOpsWorkItemsClient(AzureDevOpsClient client)
{
    /// <summary>Gets a work item with optional fields, asOf and relation expansion.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<AzureDevOpsWorkItem>> GetAsync(string project, int id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<AzureDevOpsWorkItem>(HttpMethod.Get, $"{S(project)}/_apis/wit/workitems/{Id(id)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Gets up to 200 work items with documented fields and error policy.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="ids">Work-item identifiers; maximum 200 per batch.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<AzureDevOpsList<AzureDevOpsWorkItem>>> GetBatchAsync(string project, IReadOnlyList<int> ids, IReadOnlyDictionary<string, object?>? request = null, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<AzureDevOpsList<AzureDevOpsWorkItem>>(HttpMethod.Post, $"{S(project)}/_apis/wit/workitemsbatch", Batch(ids, request), query, cancellationToken: cancellationToken);

    /// <summary>Creates a work item using JSON Patch and optional rule/notification switches.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="type">Work-item type.</param>
    /// <param name="operations">JSON Patch operations, including revision tests for optimistic concurrency.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<AzureDevOpsWorkItem>> CreateAsync(string project, string type, IReadOnlyList<AzureDevOpsPatchOperation> operations, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendJsonAsync<AzureDevOpsWorkItem>(HttpMethod.Post, $"{S(project)}/_apis/wit/workitems/${S(type)}", Patch(operations, null), "application/json-patch+json", query, cancellationToken: cancellationToken);

    /// <summary>Updates fields or relations with optional optimistic revision protection.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="operations">JSON Patch operations, including revision tests for optimistic concurrency.</param>
    /// <param name="expectedRevision">Expected work-item revision; a test operation prevents lost updates.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<AzureDevOpsWorkItem>> UpdateAsync(string project, int id, IReadOnlyList<AzureDevOpsPatchOperation> operations, int? expectedRevision = null, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendJsonAsync<AzureDevOpsWorkItem>(HttpMethod.Patch, $"{S(project)}/_apis/wit/workitems/{Id(id)}", Patch(operations, expectedRevision), "application/json-patch+json", query, cancellationToken: cancellationToken);

    /// <summary>Deletes a work item; permanent destruction requires an explicit documented query switch.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteAsync(string project, int id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Delete, $"{S(project)}/_apis/wit/workitems/{Id(id)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Executes WIQL without inventing or rewriting the query language.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="wiql">The complete WIQL query; queries are not rewritten.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> QueryAsync(string project, string wiql, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/_apis/wit/wiql", new { query = wiql }, query, cancellationToken: cancellationToken);

    /// <summary>Executes an existing saved query.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="queryId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> ExecuteSavedQueryAsync(string project, string queryId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/wiql/{S(queryId)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Gets work-item history with explicit $top/$skip paging.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetRevisionsAsync(string project, int id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/workitems/{Id(id)}/revisions", null, query, cancellationToken: cancellationToken);

    /// <summary>Gets work-item history with explicit $top/$skip paging.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetUpdatesAsync(string project, int id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/workitems/{Id(id)}/updates", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages work-item comments using the comments API preview contract.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCommentsAsync(string project, int id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/workitems/{Id(id)}/comments", null, CommentsQuery(query), cancellationToken: cancellationToken);

    /// <summary>Manages work-item comments using the comments API preview contract.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="commentId">Comment identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCommentAsync(string project, int id, int commentId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/workitems/{Id(id)}/comments/{Id(commentId)}", null, CommentsQuery(query), cancellationToken: cancellationToken);

    /// <summary>Manages work-item comments using the comments API preview contract.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> AddCommentAsync(string project, int id, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/_apis/wit/workitems/{Id(id)}/comments", request, CommentsQuery(query), cancellationToken: cancellationToken);

    /// <summary>Manages work-item comments using the comments API preview contract.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="commentId">Comment identifier.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateCommentAsync(string project, int id, int commentId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/_apis/wit/workitems/{Id(id)}/comments/{Id(commentId)}", request, CommentsQuery(query), cancellationToken: cancellationToken);

    /// <summary>Manages work-item comments using the comments API preview contract.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="commentId">Comment identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteCommentAsync(string project, int id, int commentId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Delete, $"{S(project)}/_apis/wit/workitems/{Id(id)}/comments/{Id(commentId)}", null, CommentsQuery(query), cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetQueriesAsync(string project, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/queries", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="queryId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetQueryAsync(string project, string queryId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/queries/{S(queryId)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="parentId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateQueryAsync(string project, string parentId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/_apis/wit/queries/{S(parentId)}", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="queryId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateQueryAsync(string project, string queryId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/_apis/wit/queries/{S(queryId)}", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="queryId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteQueryAsync(string project, string queryId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Delete, $"{S(project)}/_apis/wit/queries/{S(queryId)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetFieldsAsync(string project, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/fields", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetTypesAsync(string project, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/workitemtypes", null, query, cancellationToken: cancellationToken);

    /// <summary>Gets organization-level work-item relation types.</summary>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The supported relation types and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> GetRelationTypesAsync(IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, "_apis/wit/workitemrelationtypes", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetDeletedAsync(string project, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/recyclebin", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> RestoreAsync(string project, int id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/_apis/wit/recyclebin/{Id(id)}", new { isDeleted = false }, query, cancellationToken: cancellationToken);

    /// <summary>Manages work tracking metadata, saved queries or explicitly selected recycle-bin operations.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> DestroyDeletedAsync(string project, int id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Delete, $"{S(project)}/_apis/wit/recyclebin/{Id(id)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Adds a typed relation using an optional revision test.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="relationType">Documented relation type.</param>
    /// <param name="url">Relation target URL; only supplied as JSON, never visited by the transport.</param>
    /// <param name="expectedRevision">Expected work-item revision; a test operation prevents lost updates.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<AzureDevOpsWorkItem>> AddRelationAsync(string project, int id, string relationType, string url, int? expectedRevision = null, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendJsonAsync<AzureDevOpsWorkItem>(HttpMethod.Patch, $"{S(project)}/_apis/wit/workitems/{Id(id)}", Patch([new AzureDevOpsPatchOperation("add", "/relations/-", new { rel = relationType, url })], expectedRevision), "application/json-patch+json", query, cancellationToken: cancellationToken);

    /// <summary>Removes a relation by its latest expanded-work-item index, with optional revision protection.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="id">Positive work-item or resource identifier.</param>
    /// <param name="relationIndex">Zero-based relation index from the latest expanded work item.</param>
    /// <param name="expectedRevision">Expected work-item revision; a test operation prevents lost updates.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<AzureDevOpsWorkItem>> RemoveRelationAsync(string project, int id, int relationIndex, int? expectedRevision = null, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendJsonAsync<AzureDevOpsWorkItem>(HttpMethod.Patch, $"{S(project)}/_apis/wit/workitems/{Id(id)}", Patch([new AzureDevOpsPatchOperation("remove", "/relations/" + (relationIndex >= 0 ? relationIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) : throw new ArgumentOutOfRangeException(nameof(relationIndex))))], expectedRevision), "application/json-patch+json", query, cancellationToken: cancellationToken);

    /// <summary>Uploads owned binary attachment content; linking to a work item is a separate relation update.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="filename">Attachment file name.</param>
    /// <param name="content">Owned attachment bytes or stream with an application-enforced upload limit.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UploadAttachmentAsync(string project, string filename, HttpContent content, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendContentAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/_apis/wit/attachments", content, MergeFileQuery(query, filename), cancellationToken: cancellationToken);

    /// <summary>Uploads bounded attachment bytes; linking the returned URL to a work item is a separate relation update.</summary>
    /// <param name="project">Project identifier.</param>
    /// <param name="filename">Required file name.</param>
    /// <param name="content">Attachment bytes, bounded by the owner transport request limit.</param>
    /// <param name="query">Optional upload switches.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The attachment identifier and URL.</returns>
    public Task<DevOpsResponse<JsonElement>> UploadAttachmentAsync(string project, string filename, ReadOnlyMemory<byte> content,
        IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendBytesAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/_apis/wit/attachments", content,
            query: MergeFileQuery(query, filename), cancellationToken: cancellationToken);

    /// <summary>Assigns a work item to a sprint's full project iteration path with optional revision protection.</summary>
    /// <param name="project">Project identifier.</param>
    /// <param name="id">Positive work-item identifier.</param>
    /// <param name="iterationPath">Full iteration field value, including the project and parent nodes.</param>
    /// <param name="expectedRevision">Optional concurrency revision.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated work item.</returns>
    public Task<DevOpsResponse<AzureDevOpsWorkItem>> AssignToSprintAsync(string project, int id, string iterationPath, int? expectedRevision = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(iterationPath);
        return UpdateAsync(project, id, [new("add", "/fields/System.IterationPath", iterationPath)], expectedRevision, cancellationToken: cancellationToken);
    }

    /// <summary>Downloads an attachment as bounded binary content.</summary>
    /// <param name="project">Project identifier.</param>
    /// <param name="attachmentId">Attachment GUID.</param>
    /// <param name="query">Optional download switches.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Bounded attachment bytes and HTTP metadata.</returns>
    public Task<DevOpsResponse<byte[]>> DownloadAttachmentAsync(string project, string attachmentId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.DownloadAsync($"{S(project)}/_apis/wit/attachments/{S(attachmentId)}", query, cancellationToken: cancellationToken);

    /// <summary>Uses the work-item comments API preview unless explicitly overridden.</summary>
    /// <param name="query">Optional query values.</param>
    /// <returns>The combined versioned query.</returns>
    private static Dictionary<string, string> CommentsQuery(IReadOnlyDictionary<string, string>? query)
    {
        var values = query is null ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) : new Dictionary<string, string>(query, StringComparer.OrdinalIgnoreCase);
        _ = values.TryAdd("api-version", "7.1-preview.4");
        return values;
    }

    /// <summary>Validates a positive numeric resource identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>Invariant identifier text.</returns>
    private static string Id(int id) => id > 0 ? id.ToString(System.Globalization.CultureInfo.InvariantCulture) : throw new ArgumentOutOfRangeException(nameof(id));
    /// <summary>Escapes a required resource segment.</summary>
    /// <param name="value">The identifier.</param>
    /// <returns>The escaped segment.</returns>
    private static string S(string value) => DevOpsClientBase.Segment(value);
    /// <summary>Validates the service's 200-item batch limit and retains expansion switches.</summary>
    /// <param name="ids">Positive identifiers.</param>
    /// <param name="request">Optional documented batch fields.</param>
    /// <returns>A complete batch request.</returns>
    private static Dictionary<string, object?> Batch(IReadOnlyList<int> ids, IReadOnlyDictionary<string, object?>? request)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count is < 1 or > 200 || ids.Any(id => id <= 0))
            throw new ArgumentOutOfRangeException(nameof(ids));
        var body = request is null ? new Dictionary<string, object?>() : new Dictionary<string, object?>(request);
        body["ids"] = ids;
        return body;
    }
    /// <summary>Prepends a revision test to a nonempty JSON Patch update.</summary>
    /// <param name="operations">The requested patch.</param>
    /// <param name="expectedRevision">Optional expected revision.</param>
    /// <returns>The validated patch document.</returns>
    private static IReadOnlyList<AzureDevOpsPatchOperation> Patch(IReadOnlyList<AzureDevOpsPatchOperation> operations, int? expectedRevision)
    {
        ArgumentNullException.ThrowIfNull(operations);
        if (operations.Count == 0)
            throw new ArgumentException("The patch must not be empty.", nameof(operations));
        if (expectedRevision is <= 0)
            throw new ArgumentOutOfRangeException(nameof(expectedRevision));
        foreach (var op in operations)
        {
            if (op.Op is not ("add" or "remove" or "replace" or "move" or "copy" or "test") || string.IsNullOrEmpty(op.Path) || !op.Path.StartsWith('/'))
                throw new ArgumentException("Invalid JSON Patch operation.", nameof(operations));
        }
        return expectedRevision is null ? operations : new[] { new AzureDevOpsPatchOperation("test", "/rev", expectedRevision.Value) }.Concat(operations).ToArray();
    }
    /// <summary>Adds a URI-escaped attachment filename to query options.</summary>
    /// <param name="query">Optional query values.</param>
    /// <param name="filename">Required file name.</param>
    /// <returns>The combined query.</returns>
    private static Dictionary<string, string> MergeFileQuery(IReadOnlyDictionary<string, string>? query, string filename)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);
        var values = query is null ? new Dictionary<string, string>() : new Dictionary<string, string>(query);
        values["fileName"] = filename;
        return values;
    }
}
