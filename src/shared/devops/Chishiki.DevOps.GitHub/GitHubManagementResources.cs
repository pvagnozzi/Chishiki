// -----------------------------------------------------------------------------
// File:        GitHubManagementResources.cs
// Author:      Piergiorgio Vagnozzi
// Description: Named management collections with explicit service scope and lifecycle capabilities.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.DevOps.GitHub;

/// <summary>Exposes named management collections; choose the documented provider service root first.</summary>
public sealed partial class GitHubClient
{
    /// <summary>Gets Labels lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Labels(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/labels", true, HttpMethod.Patch, true);

    /// <summary>Gets Milestones lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Milestones(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/milestones", true, HttpMethod.Patch, true);

    /// <summary>Gets PullRequests lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient PullRequests(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/pulls", true, HttpMethod.Patch, false);

    /// <summary>Gets Releases lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Releases(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/releases", true, HttpMethod.Patch, true);

    /// <summary>Gets Deployments lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Deployments(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/deployments", true, null, true);

    /// <summary>Gets Environments lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Environments(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/environments", false, HttpMethod.Put, true);

    /// <summary>Gets RepositoryHooks lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient RepositoryHooks(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/hooks", true, HttpMethod.Patch, true);

    /// <summary>Gets OrganizationHooks lifecycle operations at the selected service root.</summary>
    /// <param name="organization">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient OrganizationHooks(string organization) => new(this, $"orgs/{S(organization)}/hooks", true, HttpMethod.Patch, true);

    /// <summary>Gets Teams lifecycle operations at the selected service root.</summary>
    /// <param name="organization">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Teams(string organization) => new(this, $"orgs/{S(organization)}/teams", true, HttpMethod.Patch, true);

    /// <summary>Gets WorkflowRuns lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient WorkflowRuns(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/actions/runs", false, null, true);

    /// <summary>Gets Artifacts lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Artifacts(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/actions/artifacts", false, null, true);

    /// <summary>Gets check-run lifecycle operations and the commit-scoped list endpoint.</summary>
    /// <param name="owner">Repository owner.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="reference">Commit SHA or reference used for listing checks.</param>
    /// <returns>A collection with distinct list and mutation roots.</returns>
    public DevOpsCollectionClient CheckRuns(string owner, string repository, string reference) => new(this, $"repos/{S(owner)}/{S(repository)}/check-runs", true, HttpMethod.Patch, false,
        $"repos/{S(owner)}/{S(repository)}/commits/{S(reference)}/check-runs");

    /// <summary>Gets CommitStatuses lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <param name="commit">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient CommitStatuses(string owner, string repository, string commit) => new(this, $"repos/{S(owner)}/{S(repository)}/statuses/{S(commit)}", true, null, false);

    /// <summary>Gets Rulesets lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Rulesets(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/rulesets", true, HttpMethod.Put, true);

    /// <summary>Gets OrganizationRulesets lifecycle operations at the selected service root.</summary>
    /// <param name="organization">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient OrganizationRulesets(string organization) => new(this, $"orgs/{S(organization)}/rulesets", true, HttpMethod.Put, true);

    /// <summary>Gets RepositoryVariables lifecycle operations at the selected service root.</summary>
    /// <param name="owner">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient RepositoryVariables(string owner, string repository) => new(this, $"repos/{S(owner)}/{S(repository)}/actions/variables", true, HttpMethod.Patch, true);

    /// <summary>Gets OrganizationVariables lifecycle operations at the selected service root.</summary>
    /// <param name="organization">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient OrganizationVariables(string organization) => new(this, $"orgs/{S(organization)}/actions/variables", true, HttpMethod.Patch, true);

    /// <summary>Gets Gists lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Gists() => new(this, $"gists", true, HttpMethod.Patch, true);

    /// <summary>Escapes a required resource scope.</summary>
    /// <param name="value">The scope identifier.</param>
    /// <returns>The escaped segment.</returns>
    private static string S(string value) => Segment(value);
}
