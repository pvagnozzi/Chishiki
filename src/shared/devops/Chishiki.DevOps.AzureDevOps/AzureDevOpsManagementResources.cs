// -----------------------------------------------------------------------------
// File:        AzureDevOpsManagementResources.cs
// Author:      Piergiorgio Vagnozzi
// Description: Named management collections with explicit service scope and lifecycle capabilities.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Exposes named management collections; choose the documented provider service root first.</summary>
public sealed partial class AzureDevOpsClient
{
    /// <summary>Gets Projects lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Projects() => new(this, $"_apis/projects", true, HttpMethod.Patch, true);

    /// <summary>Gets Teams lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Teams(string project) => new(this, $"_apis/projects/{S(project)}/teams", true, HttpMethod.Patch, true);

    /// <summary>Gets Repositories lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Repositories(string project) => new(this, $"{S(project)}/_apis/git/repositories", true, HttpMethod.Patch, true);

    /// <summary>Gets PullRequests lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <param name="repository">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient PullRequests(string project, string repository) => new(this, $"{S(project)}/_apis/git/repositories/{S(repository)}/pullrequests", true, HttpMethod.Patch, false);

    /// <summary>Gets BuildDefinitions lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient BuildDefinitions(string project) => new(this, $"{S(project)}/_apis/build/definitions", true, HttpMethod.Put, true);

    /// <summary>Gets Builds lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Builds(string project) => new(this, $"{S(project)}/_apis/build/builds", true, HttpMethod.Patch, true);

    /// <summary>Gets Pipelines lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Pipelines(string project) => new(this, $"{S(project)}/_apis/pipelines", true, null, false);

    /// <summary>Gets PipelineRuns lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <param name="pipelineId">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient PipelineRuns(string project, string pipelineId) => new(this, $"{S(project)}/_apis/pipelines/{S(pipelineId)}/runs", true, null, false);

    /// <summary>Gets ReleaseDefinitions lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient ReleaseDefinitions(string project) => new(this, $"{S(project)}/_apis/release/definitions", true, HttpMethod.Put, true);

    /// <summary>Gets Releases lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Releases(string project) => new(this, $"{S(project)}/_apis/release/releases", true, HttpMethod.Put, false);

    /// <summary>Gets TestPlans lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient TestPlans(string project) => new(this, $"{S(project)}/_apis/testplan/plans", true, HttpMethod.Patch, true);

    /// <summary>Gets TestSuites lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <param name="planId">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient TestSuites(string project, string planId) => new(this, $"{S(project)}/_apis/testplan/Plans/{S(planId)}/suites", true, HttpMethod.Patch, true);

    /// <summary>Gets TestRuns lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient TestRuns(string project) => new(this, $"{S(project)}/_apis/test/runs", true, HttpMethod.Patch, true);

    /// <summary>Gets Wikis lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Wikis(string project) => new(this, $"{S(project)}/_apis/wiki/wikis", true, null, true);

    /// <summary>Gets ServiceConnections lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient ServiceConnections(string project) => new(this, $"{S(project)}/_apis/serviceendpoint/endpoints", true, HttpMethod.Put, true);

    /// <summary>Gets VariableGroups lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient VariableGroups(string project) => new(this, $"{S(project)}/_apis/distributedtask/variablegroups", true, HttpMethod.Put, true);

    /// <summary>Gets Environments lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Environments(string project) => new(this, $"{S(project)}/_apis/distributedtask/environments", true, HttpMethod.Patch, true);

    /// <summary>Gets AgentPools lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient AgentPools() => new(this, $"_apis/distributedtask/pools", true, HttpMethod.Patch, true);

    /// <summary>Gets AgentQueues lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient AgentQueues(string project) => new(this, $"{S(project)}/_apis/distributedtask/queues", true, null, true);

    /// <summary>Gets PolicyConfigurations lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient PolicyConfigurations(string project) => new(this, $"{S(project)}/_apis/policy/configurations", true, HttpMethod.Put, true);

    /// <summary>Gets ServiceHooks lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient ServiceHooks() => new(this, $"_apis/hooks/subscriptions", true, HttpMethod.Put, true);

    /// <summary>Gets Feeds lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Feeds() => new(this, $"_apis/packaging/feeds", true, HttpMethod.Patch, true);

    /// <summary>Gets GraphGroups lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient GraphGroups() => new(this, $"_apis/graph/groups", true, HttpMethod.Patch, true);

    /// <summary>Gets GraphUsers lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient GraphUsers() => new(this, $"_apis/graph/users", true, HttpMethod.Patch, true);

    /// <summary>Gets UserEntitlements lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient UserEntitlements() => new(this, $"_apis/userentitlements", true, null, true);

    /// <summary>Gets SecurityNamespaces lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient SecurityNamespaces() => new(this, $"_apis/securitynamespaces", false, null, false);

    /// <summary>Gets Processes lifecycle operations at the selected service root.</summary>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Processes() => new(this, $"_apis/work/processes", true, HttpMethod.Patch, true);

    /// <summary>Gets Areas lifecycle operations at the selected service root.</summary>
    /// <param name="project">Required scope identifier.</param>
    /// <returns>A collection facade with supported create/update/delete capabilities and nested resource actions.</returns>
    public DevOpsCollectionClient Areas(string project) => new(this, $"{S(project)}/_apis/wit/classificationnodes/areas", true, HttpMethod.Patch, true);

    /// <summary>Escapes a required resource scope.</summary>
    /// <param name="value">The scope identifier.</param>
    /// <returns>The escaped segment.</returns>
    private static string S(string value) => Segment(value);
}
