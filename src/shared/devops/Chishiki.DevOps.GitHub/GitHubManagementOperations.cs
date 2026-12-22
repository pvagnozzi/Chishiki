// -----------------------------------------------------------------------------
// File:        GitHubManagementOperations.cs
// Author:      Piergiorgio Vagnozzi
// Description: Named source control, automation, security and collaboration management actions.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.GitHub;

/// <summary>Provides named operations beyond collection CRUD; every documented query and safe header remains available.</summary>
public sealed partial class GitHubClient
{
    /// <summary>GetRepositoryContent using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetRepositoryContentAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/contents", null, query, headers, cancellationToken);

    /// <summary>GetFileContent using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="path">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetFileContentAsync(string owner, string repository, string path, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/contents/{FilePath(path)}", null, query, headers, cancellationToken);

    /// <summary>UpsertFile using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="path">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpsertFileAsync(string owner, string repository, string path, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"repos/{Segment(owner)}/{Segment(repository)}/contents/{FilePath(path)}", request, query, headers, cancellationToken);

    /// <summary>DeleteFile using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="path">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteFileAsync(string owner, string repository, string path, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"repos/{Segment(owner)}/{Segment(repository)}/contents/{FilePath(path)}", request, query, headers, cancellationToken);

    /// <summary>GetBranches using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBranchesAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/branches", null, query, headers, cancellationToken);

    /// <summary>GetTags using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetTagsAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/tags", null, query, headers, cancellationToken);

    /// <summary>GetGitRefs using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="refPrefix">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetGitRefsAsync(string owner, string repository, string refPrefix, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/git/matching-refs/{FilePath(refPrefix)}", null, query, headers, cancellationToken);

    /// <summary>CreateGitRef using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateGitRefAsync(string owner, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/git/refs", request, query, headers, cancellationToken);

    /// <summary>UpdateGitRef using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="reference">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateGitRefAsync(string owner, string repository, string reference, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"repos/{Segment(owner)}/{Segment(repository)}/git/refs/{FilePath(reference)}", request, query, headers, cancellationToken);

    /// <summary>DeleteGitRef using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="reference">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteGitRefAsync(string owner, string repository, string reference, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"repos/{Segment(owner)}/{Segment(repository)}/git/refs/{FilePath(reference)}", null, query, headers, cancellationToken);

    /// <summary>CreateGitBlob using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateGitBlobAsync(string owner, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/git/blobs", request, query, headers, cancellationToken);

    /// <summary>CreateGitTree using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateGitTreeAsync(string owner, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/git/trees", request, query, headers, cancellationToken);

    /// <summary>CreateGitCommit using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateGitCommitAsync(string owner, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/git/commits", request, query, headers, cancellationToken);

    /// <summary>GetPullRequestReviews using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestNumber">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetPullRequestReviewsAsync(string owner, string repository, string pullRequestNumber, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/pulls/{Segment(pullRequestNumber)}/reviews", null, query, headers, cancellationToken);

    /// <summary>SubmitPullRequestReview using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestNumber">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> SubmitPullRequestReviewAsync(string owner, string repository, string pullRequestNumber, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/pulls/{Segment(pullRequestNumber)}/reviews", request, query, headers, cancellationToken);

    /// <summary>RequestPullRequestReviewers using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestNumber">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RequestPullRequestReviewersAsync(string owner, string repository, string pullRequestNumber, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/pulls/{Segment(pullRequestNumber)}/requested_reviewers", request, query, headers, cancellationToken);

    /// <summary>MergePullRequest using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestNumber">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> MergePullRequestAsync(string owner, string repository, string pullRequestNumber, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"repos/{Segment(owner)}/{Segment(repository)}/pulls/{Segment(pullRequestNumber)}/merge", request, query, headers, cancellationToken);

    /// <summary>UpdatePullRequestBranch using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="pullRequestNumber">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdatePullRequestBranchAsync(string owner, string repository, string pullRequestNumber, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"repos/{Segment(owner)}/{Segment(repository)}/pulls/{Segment(pullRequestNumber)}/update-branch", request, query, headers, cancellationToken);

    /// <summary>CancelWorkflowRun using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="runId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CancelWorkflowRunAsync(string owner, string repository, string runId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/actions/runs/{Segment(runId)}/cancel", null, query, headers, cancellationToken);

    /// <summary>RerunWorkflow using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="runId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RerunWorkflowAsync(string owner, string repository, string runId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/actions/runs/{Segment(runId)}/rerun", null, query, headers, cancellationToken);

    /// <summary>RerunFailedJobs using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="runId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RerunFailedJobsAsync(string owner, string repository, string runId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/actions/runs/{Segment(runId)}/rerun-failed-jobs", null, query, headers, cancellationToken);

    /// <summary>GetWorkflowJobs using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="runId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetWorkflowJobsAsync(string owner, string repository, string runId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/actions/runs/{Segment(runId)}/jobs", null, query, headers, cancellationToken);

    /// <summary>EnableWorkflow using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="workflowId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> EnableWorkflowAsync(string owner, string repository, string workflowId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"repos/{Segment(owner)}/{Segment(repository)}/actions/workflows/{Segment(workflowId)}/enable", null, query, headers, cancellationToken);

    /// <summary>DisableWorkflow using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="workflowId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> DisableWorkflowAsync(string owner, string repository, string workflowId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"repos/{Segment(owner)}/{Segment(repository)}/actions/workflows/{Segment(workflowId)}/disable", null, query, headers, cancellationToken);

    /// <summary>GetActionsPublicKey using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetActionsPublicKeyAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/actions/secrets/public-key", null, query, headers, cancellationToken);

    /// <summary>UpsertActionsSecret using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="secretName">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpsertActionsSecretAsync(string owner, string repository, string secretName, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"repos/{Segment(owner)}/{Segment(repository)}/actions/secrets/{Segment(secretName)}", request, query, headers, cancellationToken);

    /// <summary>DeleteActionsSecret using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="secretName">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteActionsSecretAsync(string owner, string repository, string secretName, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"repos/{Segment(owner)}/{Segment(repository)}/actions/secrets/{Segment(secretName)}", null, query, headers, cancellationToken);

    /// <summary>GetDependabotAlerts using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetDependabotAlertsAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/dependabot/alerts", null, query, headers, cancellationToken);

    /// <summary>UpdateDependabotAlert using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="alertNumber">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateDependabotAlertAsync(string owner, string repository, string alertNumber, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"repos/{Segment(owner)}/{Segment(repository)}/dependabot/alerts/{Segment(alertNumber)}", request, query, headers, cancellationToken);

    /// <summary>GetCodeScanningAlerts using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCodeScanningAlertsAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/code-scanning/alerts", null, query, headers, cancellationToken);

    /// <summary>UpdateCodeScanningAlert using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="alertNumber">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateCodeScanningAlertAsync(string owner, string repository, string alertNumber, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"repos/{Segment(owner)}/{Segment(repository)}/code-scanning/alerts/{Segment(alertNumber)}", request, query, headers, cancellationToken);

    /// <summary>GetSecretScanningAlerts using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetSecretScanningAlertsAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/secret-scanning/alerts", null, query, headers, cancellationToken);

    /// <summary>UpdateSecretScanningAlert using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="alertNumber">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateSecretScanningAlertAsync(string owner, string repository, string alertNumber, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"repos/{Segment(owner)}/{Segment(repository)}/secret-scanning/alerts/{Segment(alertNumber)}", request, query, headers, cancellationToken);

    /// <summary>UploadSarif using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> UploadSarifAsync(string owner, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/code-scanning/sarifs", request, query, headers, cancellationToken);

    /// <summary>GetDeploymentStatuses using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="deploymentId">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetDeploymentStatusesAsync(string owner, string repository, string deploymentId, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"repos/{Segment(owner)}/{Segment(repository)}/deployments/{Segment(deploymentId)}/statuses", null, query, headers, cancellationToken);

    /// <summary>CreateDeploymentStatus using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="deploymentId">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateDeploymentStatusAsync(string owner, string repository, string deploymentId, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"repos/{Segment(owner)}/{Segment(repository)}/deployments/{Segment(deploymentId)}/statuses", request, query, headers, cancellationToken);

    /// <summary>GetTeamMembers using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="organization">Required identifier or complete documented request.</param>
    /// <param name="teamSlug">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetTeamMembersAsync(string organization, string teamSlug, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"orgs/{Segment(organization)}/teams/{Segment(teamSlug)}/members", null, query, headers, cancellationToken);

    /// <summary>AddTeamMember using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="organization">Required identifier or complete documented request.</param>
    /// <param name="teamSlug">Required identifier or complete documented request.</param>
    /// <param name="username">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> AddTeamMemberAsync(string organization, string teamSlug, string username, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"orgs/{Segment(organization)}/teams/{Segment(teamSlug)}/memberships/{Segment(username)}", request, query, headers, cancellationToken);

    /// <summary>RemoveTeamMember using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="organization">Required identifier or complete documented request.</param>
    /// <param name="teamSlug">Required identifier or complete documented request.</param>
    /// <param name="username">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RemoveTeamMemberAsync(string organization, string teamSlug, string username, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"orgs/{Segment(organization)}/teams/{Segment(teamSlug)}/memberships/{Segment(username)}", null, query, headers, cancellationToken);

    /// <summary>GrantTeamRepository using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="organization">Required identifier or complete documented request.</param>
    /// <param name="teamSlug">Required identifier or complete documented request.</param>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GrantTeamRepositoryAsync(string organization, string teamSlug, string owner, string repository, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"orgs/{Segment(organization)}/teams/{Segment(teamSlug)}/repos/{Segment(owner)}/{Segment(repository)}", request, query, headers, cancellationToken);

    /// <summary>RevokeTeamRepository using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="organization">Required identifier or complete documented request.</param>
    /// <param name="teamSlug">Required identifier or complete documented request.</param>
    /// <param name="owner">Required identifier or complete documented request.</param>
    /// <param name="repository">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> RevokeTeamRepositoryAsync(string organization, string teamSlug, string owner, string repository, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Delete, $"orgs/{Segment(organization)}/teams/{Segment(teamSlug)}/repos/{Segment(owner)}/{Segment(repository)}", null, query, headers, cancellationToken);

    /// <summary>GetOrganizationMembers using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="organization">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> GetOrganizationMembersAsync(string organization, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, $"orgs/{Segment(organization)}/members", null, query, headers, cancellationToken);

    /// <summary>InviteOrganizationMember using the documented management endpoint; choose the correct service root and permissions.</summary>
    /// <param name="organization">Required identifier or complete documented request.</param>
    /// <param name="request">Required identifier or complete documented request.</param>
    /// <param name="query">Optional documented query, pagination and version switches.</param>
    /// <param name="headers">Optional safe headers, including If-Match for concurrency-sensitive writes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lossless response JSON and HTTP metadata; inspect asynchronous status separately.</returns>
    public Task<DevOpsResponse<JsonElement>> InviteOrganizationMemberAsync(string organization, object request, IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"orgs/{Segment(organization)}/invitations", request, query, headers, cancellationToken);

    /// <summary>Escapes nested repository paths and Git reference names component by component.</summary>
    /// <param name="path">The repository path or reference.</param>
    /// <returns>The validated relative path.</returns>
    private static string FilePath(string path) { ArgumentException.ThrowIfNullOrWhiteSpace(path); return string.Join('/', path.Split('/').Select(Segment)); }
}
