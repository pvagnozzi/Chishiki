// -----------------------------------------------------------------------------
// File:        AzureDevOpsManagementOperations.cs
// Author:      Piergiorgio Vagnozzi
// Description: Named source control, automation, security and collaboration management actions.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Provides named operations beyond collection CRUD; every documented query and safe header remains available.</summary>
public sealed partial class AzureDevOpsClient
{
    /// <summary>GetRefs using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetRefsAsync(string project, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/refs", null, query, headers, cancellationToken);

    /// <summary>UpdateRefs using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateRefsAsync(string project, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/refs", request, query, headers, cancellationToken);

    /// <summary>GetCommits using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCommitsAsync(string project, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/commits", null, query, headers, cancellationToken);

    /// <summary>GetCommit using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="commitId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCommitAsync(string project, string repository, string commitId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/commits/{Segment(commitId)}", null, query, headers, cancellationToken);

    /// <summary>Push using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> PushAsync(string project, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pushes", request, query, headers, cancellationToken);

    /// <summary>GetPushes using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetPushesAsync(string project, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pushes", null, query, headers, cancellationToken);

    /// <summary>GetItems using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetItemsAsync(string project, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/items", null, query, headers, cancellationToken);

    /// <summary>GetBranches using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBranchesAsync(string project, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/stats/branches", null, query, headers, cancellationToken);

    /// <summary>CreateAnnotatedTag using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateAnnotatedTagAsync(string project, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/annotatedtags", request, query, headers, cancellationToken);

    /// <summary>GetPullRequestThreads using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetPullRequestThreadsAsync(string project, string repository, string pullRequestId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/threads", null, query, headers, cancellationToken);

    /// <summary>CreatePullRequestThread using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreatePullRequestThreadAsync(string project, string repository, string pullRequestId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/threads", request, query, headers, cancellationToken);

    /// <summary>UpdatePullRequestThread using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="threadId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdatePullRequestThreadAsync(string project, string repository, string pullRequestId, string threadId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/threads/{Segment(threadId)}", request, query, headers, cancellationToken);

    /// <summary>GetPullRequestReviewers using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetPullRequestReviewersAsync(string project, string repository, string pullRequestId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/reviewers", null, query, headers, cancellationToken);

    /// <summary>UpdatePullRequestReviewer using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="reviewerId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdatePullRequestReviewerAsync(string project, string repository, string pullRequestId, string reviewerId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/reviewers/{Segment(reviewerId)}", request, query, headers, cancellationToken);

    /// <summary>RemovePullRequestReviewer using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="reviewerId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RemovePullRequestReviewerAsync(string project, string repository, string pullRequestId, string reviewerId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/reviewers/{Segment(reviewerId)}", null, query, headers, cancellationToken);

    /// <summary>GetPullRequestStatuses using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetPullRequestStatusesAsync(string project, string repository, string pullRequestId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/statuses", null, query, headers, cancellationToken);

    /// <summary>CreatePullRequestStatus using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreatePullRequestStatusAsync(string project, string repository, string pullRequestId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Segment(project)}/_apis/git/repositories/{Segment(repository)}/pullrequests/{Segment(pullRequestId)}/statuses", request, query, headers, cancellationToken);

    /// <summary>GetBuildTimeline using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="buildId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBuildTimelineAsync(string project, string buildId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/build/builds/{Segment(buildId)}/timeline", null, query, headers, cancellationToken);

    /// <summary>GetBuildLogs using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="buildId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBuildLogsAsync(string project, string buildId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/build/builds/{Segment(buildId)}/logs", null, query, headers, cancellationToken);

    /// <summary>GetBuildArtifacts using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="buildId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBuildArtifactsAsync(string project, string buildId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/build/builds/{Segment(buildId)}/artifacts", null, query, headers, cancellationToken);

    /// <summary>CancelBuild using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="buildId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CancelBuildAsync(string project, string buildId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"{Segment(project)}/_apis/build/builds/{Segment(buildId)}", new { status = "cancelling" }, query, headers, cancellationToken);

    /// <summary>PreviewPipeline using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="pipelineId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> PreviewPipelineAsync(string project, string pipelineId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Segment(project)}/_apis/pipelines/{Segment(pipelineId)}/preview", request, query, headers, cancellationToken);

    /// <summary>RunManagedPipeline using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="pipelineId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RunManagedPipelineAsync(string project, string pipelineId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Segment(project)}/_apis/pipelines/{Segment(pipelineId)}/runs", request, query, headers, cancellationToken);

    /// <summary>GetReleaseApprovals using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetReleaseApprovalsAsync(string project, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/release/approvals", null, query, headers, cancellationToken);

    /// <summary>UpdateReleaseApproval using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="approvalId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateReleaseApprovalAsync(string project, string approvalId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"{Segment(project)}/_apis/release/approvals/{Segment(approvalId)}", request, query, headers, cancellationToken);

    /// <summary>UpdateReleaseEnvironment using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="releaseId">Required identifier or complete documented request.</param>
    /// <param name="environmentId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateReleaseEnvironmentAsync(string project, string releaseId, string environmentId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"{Segment(project)}/_apis/release/releases/{Segment(releaseId)}/environments/{Segment(environmentId)}", request, query, headers, cancellationToken);

    /// <summary>GetWikiPages using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="wikiId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetWikiPagesAsync(string project, string wikiId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"{Segment(project)}/_apis/wiki/wikis/{Segment(wikiId)}/pages", null, query, headers, cancellationToken);

    /// <summary>UpsertWikiPage using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="wikiId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpsertWikiPageAsync(string project, string wikiId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"{Segment(project)}/_apis/wiki/wikis/{Segment(wikiId)}/pages", request, query, headers, cancellationToken);

    /// <summary>DeleteWikiPage using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="project">Required identifier or complete documented request.</param>
    /// <param name="wikiId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteWikiPageAsync(string project, string wikiId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"{Segment(project)}/_apis/wiki/wikis/{Segment(wikiId)}/pages", null, query, headers, cancellationToken);

    /// <summary>GetPermissions using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="securityNamespaceId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetPermissionsAsync(string securityNamespaceId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"_apis/accesscontrollists/{Segment(securityNamespaceId)}", null, query, headers, cancellationToken);

    /// <summary>SetPermissions using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="securityNamespaceId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> SetPermissionsAsync(string securityNamespaceId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"_apis/accesscontrolentries/{Segment(securityNamespaceId)}", request, query, headers, cancellationToken);

    /// <summary>GetGraphMemberships using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="subjectDescriptor">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetGraphMembershipsAsync(string subjectDescriptor, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"_apis/graph/memberships/{Segment(subjectDescriptor)}", null, query, headers, cancellationToken);

    /// <summary>AddGraphMembership using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="subjectDescriptor">Required identifier or complete documented request.</param>
    /// <param name="containerDescriptor">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> AddGraphMembershipAsync(string subjectDescriptor, string containerDescriptor, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"_apis/graph/memberships/{Segment(subjectDescriptor)}/{Segment(containerDescriptor)}", null, query, headers, cancellationToken);

    /// <summary>RemoveGraphMembership using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="subjectDescriptor">Required identifier or complete documented request.</param>
    /// <param name="containerDescriptor">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RemoveGraphMembershipAsync(string subjectDescriptor, string containerDescriptor, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"_apis/graph/memberships/{Segment(subjectDescriptor)}/{Segment(containerDescriptor)}", null, query, headers, cancellationToken);

}
