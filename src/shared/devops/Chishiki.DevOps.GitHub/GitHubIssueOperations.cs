// -----------------------------------------------------------------------------
// File:        GitHubIssueOperations.cs
// Author:      Piergiorgio Vagnozzi
// Description: Issue comments, labels, assignment, locking, timeline and sub-issue operations.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.GitHub;

/// <summary>Provides named issue collaboration operations with complete query/version switches.</summary>
public sealed partial class GitHubIssuesClient
{
    /// <summary>GetComments through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCommentsAsync(string owner, string repository, int number, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/comments").SendAsync<JsonElement>(HttpMethod.Get, null, query, cancellationToken: cancellationToken);

    /// <summary>AddComment through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="request">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> AddCommentAsync(string owner, string repository, int number, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/comments").SendAsync<JsonElement>(HttpMethod.Post, request, query, cancellationToken: cancellationToken);

    /// <summary>UpdateComment through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="commentId">Documented scope identifier or request value.</param>
    /// <param name="request">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateCommentAsync(string owner, string repository, int commentId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/comments/{Number(commentId)}").SendAsync<JsonElement>(HttpMethod.Patch, request, query, cancellationToken: cancellationToken);

    /// <summary>DeleteComment through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="commentId">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteCommentAsync(string owner, string repository, int commentId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/comments/{Number(commentId)}").SendAsync<JsonElement>(HttpMethod.Delete, null, query, cancellationToken: cancellationToken);

    /// <summary>GetLabels through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> GetLabelsAsync(string owner, string repository, int number, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/labels").SendAsync<JsonElement>(HttpMethod.Get, null, query, cancellationToken: cancellationToken);

    /// <summary>AddLabels through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="labels">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> AddLabelsAsync(string owner, string repository, int number, IReadOnlyList<string> labels, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/labels").SendAsync<JsonElement>(HttpMethod.Post, new { labels }, query, cancellationToken: cancellationToken);

    /// <summary>ReplaceLabels through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="labels">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> ReplaceLabelsAsync(string owner, string repository, int number, IReadOnlyList<string> labels, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/labels").SendAsync<JsonElement>(HttpMethod.Put, new { labels }, query, cancellationToken: cancellationToken);

    /// <summary>RemoveLabel through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="label">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> RemoveLabelAsync(string owner, string repository, int number, string label, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/labels/{DevOpsClientBase.Segment(label)}").SendAsync<JsonElement>(HttpMethod.Delete, null, query, cancellationToken: cancellationToken);

    /// <summary>ClearLabels through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> ClearLabelsAsync(string owner, string repository, int number, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/labels").SendAsync<JsonElement>(HttpMethod.Delete, null, query, cancellationToken: cancellationToken);

    /// <summary>AddAssignees through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="assignees">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> AddAssigneesAsync(string owner, string repository, int number, IReadOnlyList<string> assignees, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/assignees").SendAsync<JsonElement>(HttpMethod.Post, new { assignees }, query, cancellationToken: cancellationToken);

    /// <summary>RemoveAssignees through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="assignees">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> RemoveAssigneesAsync(string owner, string repository, int number, IReadOnlyList<string> assignees, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/assignees").SendAsync<JsonElement>(HttpMethod.Delete, new { assignees }, query, cancellationToken: cancellationToken);

    /// <summary>Lock through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="reason">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> LockAsync(string owner, string repository, int number, string? reason = null, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/lock").SendAsync<JsonElement>(HttpMethod.Put, new { lock_reason = reason }, query, cancellationToken: cancellationToken);

    /// <summary>Unlock through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> UnlockAsync(string owner, string repository, int number, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/lock").SendAsync<JsonElement>(HttpMethod.Delete, null, query, cancellationToken: cancellationToken);

    /// <summary>GetTimeline through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> GetTimelineAsync(string owner, string repository, int number, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/timeline").SendAsync<JsonElement>(HttpMethod.Get, null, query, cancellationToken: cancellationToken);

    /// <summary>GetSubIssues through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> GetSubIssuesAsync(string owner, string repository, int number, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/sub_issues").SendAsync<JsonElement>(HttpMethod.Get, null, query, cancellationToken: cancellationToken);

    /// <summary>AddSubIssue through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="subIssueId">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> AddSubIssueAsync(string owner, string repository, int number, int subIssueId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/sub_issues").SendAsync<JsonElement>(HttpMethod.Post, new { sub_issue_id = int.Parse(Number(subIssueId), System.Globalization.CultureInfo.InvariantCulture) }, query, cancellationToken: cancellationToken);

    /// <summary>RemoveSubIssue through the repository issue API.</summary>
    /// <param name="owner">Documented scope identifier or request value.</param>
    /// <param name="repository">Documented scope identifier or request value.</param>
    /// <param name="number">Documented scope identifier or request value.</param>
    /// <param name="subIssueId">Documented scope identifier or request value.</param>
    /// <param name="query">Optional pagination and API query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> RemoveSubIssueAsync(string owner, string repository, int number, int subIssueId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, $"issues/{Number(number)}/sub_issue").SendAsync<JsonElement>(HttpMethod.Delete, new { sub_issue_id = int.Parse(Number(subIssueId), System.Globalization.CultureInfo.InvariantCulture) }, query, cancellationToken: cancellationToken);

}
