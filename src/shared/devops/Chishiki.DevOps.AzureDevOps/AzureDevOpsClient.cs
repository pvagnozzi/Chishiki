// -----------------------------------------------------------------------------
// File:        AzureDevOpsClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: Azure DevOps REST resources, service roots and continuation/OData pagination.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Identifies separately hosted Azure DevOps services.</summary>
public enum AzureDevOpsService
{
    /// <summary>Projects, repositories, boards, builds, pipelines, test plans, security and service connections.</summary>
    Core,
    /// <summary>Classic release definitions, releases, approvals and gates.</summary>
    Release,
    /// <summary>Graph users, groups, memberships, identities and descriptors.</summary>
    Graph,
    /// <summary>User and group entitlement management.</summary>
    Entitlements,
    /// <summary>Artifact feeds and package metadata.</summary>
    Feeds,
    /// <summary>Package content operations.</summary>
    Packages,
    /// <summary>Analytics OData queries.</summary>
    Analytics,
    /// <summary>Account and profile APIs.</summary>
    Profiles,
}

/// <summary>Supports every Azure DevOps REST area and explicitly selected service roots.</summary>
/// <remarks>Preview APIs specify their own version through query or constructor. On-premises Server uses an explicitly trusted HTTPS collection root.</remarks>
public sealed partial class AzureDevOpsClient : DevOpsClientBase
{
    /// <summary>The API version; null is used for OData.</summary>
    private readonly string? apiVersion;
    /// <summary>Gets the pinned API version query default.</summary>
    protected override IReadOnlyDictionary<string, string> DefaultQuery => apiVersion is null
        ? new Dictionary<string, string>() : new Dictionary<string, string> { ["api-version"] = apiVersion };

    /// <summary>Creates a client rooted at an organization, collection or explicitly selected service.</summary>
    /// <param name="options">Trusted root, credentials and request limits.</param>
    /// <param name="handler">Optional owned handler.</param>
    /// <param name="logger">Optional safe diagnostics.</param>
    /// <param name="apiVersion">Default REST version, or null for Analytics OData.</param>
    public AzureDevOpsClient(DevOpsClientOptions options, HttpMessageHandler? handler = null,
        ILogger<AzureDevOpsClient>? logger = null, string? apiVersion = "7.1") : base(options, handler, logger)
    {
        if (apiVersion is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(apiVersion);
        this.apiVersion = apiVersion;
        WorkItems = new AzureDevOpsWorkItemsClient(this);
        Sprints = new AzureDevOpsSprintsClient(this);
    }

    /// <summary>Gets work-item, query, comment, relation and attachment management.</summary>
    public AzureDevOpsWorkItemsClient WorkItems { get; }

    /// <summary>Gets project iteration and team sprint, capacity, backlog and board management.</summary>
    public AzureDevOpsSprintsClient Sprints { get; }

    /// <summary>Creates a client for an official cloud service; no response-discovered host receives credentials automatically.</summary>
    /// <param name="organization">Organization name.</param>
    /// <param name="credential">PAT or renewable Microsoft Entra bearer credentials.</param>
    /// <param name="service">Explicit service selection.</param>
    /// <param name="handler">Optional separately owned handler.</param>
    /// <param name="apiVersion">Optional API version override, including preview versions.</param>
    /// <returns>A separately disposable client.</returns>
    public static AzureDevOpsClient Create(string organization, IDevOpsCredential credential,
        AzureDevOpsService service = AzureDevOpsService.Core, HttpMessageHandler? handler = null, string? apiVersion = null)
    {
        var name = Segment(organization);
        var host = service switch
        {
            AzureDevOpsService.Core => "dev.azure.com",
            AzureDevOpsService.Release => "vsrm.dev.azure.com",
            AzureDevOpsService.Graph => "vssps.dev.azure.com",
            AzureDevOpsService.Entitlements => "vsaex.dev.azure.com",
            AzureDevOpsService.Feeds => "feeds.dev.azure.com",
            AzureDevOpsService.Packages => "pkgs.dev.azure.com",
            AzureDevOpsService.Analytics => "analytics.dev.azure.com",
            AzureDevOpsService.Profiles => "app.vssps.visualstudio.com",
            _ => throw new ArgumentOutOfRangeException(nameof(service))
        };
        var root = new Uri("https://" + host + "/" + (service == AzureDevOpsService.Profiles ? "" : name + "/"));
        var version = service == AzureDevOpsService.Analytics ? null : apiVersion ??
            (service is AzureDevOpsService.Graph or AzureDevOpsService.Entitlements or AzureDevOpsService.Profiles ? "7.1-preview.1" : "7.1");
        return new(new DevOpsClientOptions { BaseUri = root, Credential = credential }, handler, apiVersion: version);
    }

    /// <summary>Gets any organization-level REST resource.</summary>
    /// <param name="area">REST area, such as projects, graph, packaging or securitynamespaces.</param>
    /// <param name="resource">Optional relative resource and subresource.</param>
    /// <returns>A resource facade supporting all HTTP methods.</returns>
    public DevOpsResourceClient Organization(string area, string? resource = null) =>
        Resource("_apis/" + Segment(area) + (resource is null ? "" : "/" + resource));

    /// <summary>Gets any project-level REST resource.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="area">REST area, such as git, wit, build, pipelines, testplan or wiki.</param>
    /// <param name="resource">Optional relative subresource.</param>
    /// <returns>A resource facade.</returns>
    public DevOpsResourceClient Project(string project, string area, string? resource = null) =>
        Resource(Segment(project) + "/_apis/" + Segment(area) + (resource is null ? "" : "/" + resource));

    /// <summary>Gets any team-scoped resource, including boards, iterations and capacity.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="area">REST area.</param>
    /// <param name="resource">Optional relative subresource.</param>
    /// <returns>A resource facade.</returns>
    public DevOpsResourceClient Team(string project, string team, string area, string? resource = null) =>
        Resource(Segment(project) + "/" + Segment(team) + "/_apis/" + Segment(area) + (resource is null ? "" : "/" + resource));

    /// <summary>Enumerates value envelopes using continuation headers or OData next links.</summary>
    /// <typeparam name="T">The item schema.</typeparam>
    /// <param name="relativePath">List endpoint, including an Analytics OData path when applicable.</param>
    /// <param name="query">Initial query, such as $top, $filter, $select or $expand.</param>
    /// <param name="itemsProperty">Envelope array property; defaults to value.</param>
    /// <param name="continuationParameter">Continuation query parameter; some endpoints use a different name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Items from bounded, sequential pages.</returns>
    public async IAsyncEnumerable<T> EnumerateAsync<T>(string relativePath, IReadOnlyDictionary<string, string>? query = null,
        string itemsProperty = "value", string continuationParameter = "continuationToken",
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemsProperty);
        ArgumentException.ThrowIfNullOrWhiteSpace(continuationParameter);
        var currentQuery = query is null ? new Dictionary<string, string>() : new Dictionary<string, string>(query);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var path = relativePath;
        for (var page = 0; path is not null; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var identity = path + "|" + string.Join('&', currentQuery.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + Uri.EscapeDataString(p.Value)));
            if (page >= Options.MaximumPages || !seen.Add(identity))
                throw new InvalidDataException("Azure DevOps pagination exceeded its limit or repeated a page.");
            var response = await SendAsync<JsonElement>(HttpMethod.Get, path, query: currentQuery, cancellationToken: cancellationToken).ConfigureAwait(false);
            var root = response.Value;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(itemsProperty, out var items) || items.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("The expected Azure DevOps list envelope is absent.");
            foreach (var item in items.EnumerateArray())
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return item.Deserialize<T>(JsonOptions) ?? throw new InvalidDataException("An Azure DevOps list item is null.");
            }
            var token = response.Header("x-ms-continuationtoken");
            if (!string.IsNullOrEmpty(token))
            {
                currentQuery[continuationParameter] = token;
            }
            else if (root.TryGetProperty("@odata.nextLink", out var next) || root.TryGetProperty("nextLink", out next))
            {
                var link = next.GetString();
                path = string.IsNullOrWhiteSpace(link) ? null : RelativeContinuation(new Uri(new Uri(BaseUri, path), link));
                currentQuery.Clear();
            }
            else
            {
                path = null;
            }
        }
    }
}
