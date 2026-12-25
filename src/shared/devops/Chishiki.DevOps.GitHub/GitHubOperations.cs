// -----------------------------------------------------------------------------
// File:        GitHubOperations.cs
// Author:      Piergiorgio Vagnozzi
// Description: Typed GitHub operations over the shared complete REST transport.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.GitHub;

/// <summary>Provides typed conveniences without restricting endpoint schemas or custom operations.</summary>
public sealed partial class GitHubClient
{
    /// <summary>Gets a repository.</summary>
    /// <param name="owner">Owner login.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Repository data and HTTP metadata.</returns>
    public Task<DevOpsResponse<GitHubRepository>> GetRepositoryAsync(string owner, string repository, CancellationToken cancellationToken = default) =>
        Repository(owner, repository).SendAsync<GitHubRepository>(HttpMethod.Get, cancellationToken: cancellationToken);

    /// <summary>Creates an issue; arbitrary documented request fields remain supported.</summary>
    /// <param name="owner">Owner login.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="request">Request body containing title and optional body, labels, assignees and milestone.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created issue.</returns>
    public Task<DevOpsResponse<GitHubIssue>> CreateIssueAsync(string owner, string repository, object request, CancellationToken cancellationToken = default) =>
        Repository(owner, repository, "issues").SendAsync<GitHubIssue>(HttpMethod.Post, request, cancellationToken: cancellationToken);

    /// <summary>Creates a pull request.</summary>
    /// <param name="owner">Owner login.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="request">Request body containing head, base and the desired title/body/draft fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created pull request, including unmodeled fields.</returns>
    public Task<DevOpsResponse<GitHubIssue>> CreatePullRequestAsync(string owner, string repository, object request, CancellationToken cancellationToken = default) =>
        Repository(owner, repository, "pulls").SendAsync<GitHubIssue>(HttpMethod.Post, request, cancellationToken: cancellationToken);

    /// <summary>Dispatches a workflow without waiting for its eventual run to finish.</summary>
    /// <param name="owner">Owner login.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="workflow">Workflow identifier or file name.</param>
    /// <param name="reference">Branch or tag reference.</param>
    /// <param name="inputs">Optional workflow inputs.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Dispatch acknowledgement; an empty successful body is supported.</returns>
    public Task<DevOpsResponse<JsonElement>> DispatchWorkflowAsync(string owner, string repository, string workflow, string reference,
        object? inputs = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        return Repository(owner, repository, "actions/workflows/" + Segment(workflow) + "/dispatches")
            .SendAsync<JsonElement>(HttpMethod.Post, new { @ref = reference, inputs }, cancellationToken: cancellationToken);
    }

    /// <summary>Enumerates workflow runs with safe automatic pagination.</summary>
    /// <param name="owner">Owner login.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="query">Optional status, branch, actor and other API filters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The workflow runs.</returns>
    public IAsyncEnumerable<GitHubWorkflowRun> EnumerateWorkflowRunsAsync(string owner, string repository,
        IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        EnumerateAsync<GitHubWorkflowRun>(Repository(owner, repository, "actions/runs").Path, query, "workflow_runs", cancellationToken);
}
