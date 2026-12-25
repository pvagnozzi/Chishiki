// -----------------------------------------------------------------------------
// File:        GitHubClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: Complete REST transport, resource areas and safe pagination for GitHub.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Chishiki.DevOps.GitHub;

/// <summary>Supports GitHub REST APIs, including GitHub Enterprise Server API roots.</summary>
/// <remarks>All endpoints are accessible through inherited SendAsync/SendContentAsync/DownloadAsync, regardless of typed helpers.</remarks>
public sealed partial class GitHubClient : DevOpsClientBase
{
    /// <summary>The pinned REST API version.</summary>
    private readonly string apiVersion;
    /// <summary>Gets the required GitHub representation and version headers.</summary>
    protected override IReadOnlyDictionary<string, string> DefaultHeaders => new Dictionary<string, string>
    {
        ["X-GitHub-Api-Version"] = apiVersion,
        ["Accept"] = "application/vnd.github+json",
    };

    /// <summary>Creates a GitHub API client owning the transport handler.</summary>
    /// <param name="options">API root and credentials; public root is https://api.github.com/.</param>
    /// <param name="handler">Optional owned handler.</param>
    /// <param name="logger">Optional safe diagnostics.</param>
    /// <param name="apiVersion">Supported GitHub REST version, configurable for server compatibility.</param>
    public GitHubClient(DevOpsClientOptions options, HttpMessageHandler? handler = null, ILogger<GitHubClient>? logger = null,
        string apiVersion = "2022-11-28") : base(options, handler, logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiVersion);
        if (apiVersion.Any(char.IsControl))
            throw new ArgumentException("Invalid API version.", nameof(apiVersion));
        this.apiVersion = apiVersion;
        Issues = new GitHubIssuesClient(this);
    }

    /// <summary>Gets issue lifecycle, comments, labels and assignment management.</summary>
    public GitHubIssuesClient Issues { get; }

    /// <summary>Creates a public GitHub client without browser authentication.</summary>
    /// <param name="credential">PAT, OAuth token, GitHub App installation token or anonymous credentials.</param>
    /// <param name="handler">Optional owned handler.</param>
    /// <returns>A client whose lifetime the caller owns.</returns>
    public static GitHubClient Create(IDevOpsCredential credential, HttpMessageHandler? handler = null) =>
        new(new DevOpsClientOptions { BaseUri = new Uri("https://api.github.com/"), Credential = credential }, handler);

    /// <summary>Gets a repository resource, including arbitrary repository subresources.</summary>
    /// <param name="owner">Owner login.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="subresource">Optional validated relative subresource, such as issues or actions/runs.</param>
    /// <returns>A resource facade.</returns>
    public DevOpsResourceClient Repository(string owner, string repository, string? subresource = null) =>
        Resource($"repos/{Segment(owner)}/{Segment(repository)}" + (subresource is null ? "" : "/" + subresource));

    /// <summary>Gets an organization resource for members, teams, policies, runners and other organization APIs.</summary>
    /// <param name="organization">Organization login.</param>
    /// <param name="subresource">Optional relative subresource.</param>
    /// <returns>A resource facade.</returns>
    public DevOpsResourceClient Organization(string organization, string? subresource = null) =>
        Resource($"orgs/{Segment(organization)}" + (subresource is null ? "" : "/" + subresource));

    /// <summary>Gets a user resource for profile, keys, repositories and other user APIs.</summary>
    /// <param name="login">User login.</param>
    /// <param name="subresource">Optional relative subresource.</param>
    /// <returns>A resource facade.</returns>
    public DevOpsResourceClient User(string login, string? subresource = null) =>
        Resource($"users/{Segment(login)}" + (subresource is null ? "" : "/" + subresource));

    /// <summary>Enumerates arrays or named envelope arrays, following only trusted Link rel=next URLs.</summary>
    /// <typeparam name="T">The item schema.</typeparam>
    /// <param name="relativePath">List endpoint.</param>
    /// <param name="query">Initial query values; per_page defaults to 100.</param>
    /// <param name="itemsProperty">Envelope property, such as items, workflow_runs or artifacts; null requires a root array.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Items from bounded pages; pagination loops and foreign origins fail explicitly.</returns>
    public async IAsyncEnumerable<T> EnumerateAsync<T>(string relativePath, IReadOnlyDictionary<string, string>? query = null,
        string? itemsProperty = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var firstQuery = query is null ? new Dictionary<string, string>() : new Dictionary<string, string>(query);
        _ = firstQuery.TryAdd("per_page", "100");
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var path = relativePath;
        for (var page = 0; path is not null; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (page >= Options.MaximumPages || !visited.Add(path))
                throw new InvalidDataException("GitHub pagination exceeded its limit or repeated a page.");
            var response = await SendAsync<JsonElement>(HttpMethod.Get, path, query: page == 0 ? firstQuery : null,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            var items = response.Value;
            if (itemsProperty is not null)
            {
                if (items.ValueKind != JsonValueKind.Object || !items.TryGetProperty(itemsProperty, out items))
                    throw new InvalidDataException("The expected GitHub list envelope is absent.");
            }
            if (items.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("The GitHub list response is not an array.");
            foreach (var item in items.EnumerateArray())
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return item.Deserialize<T>(JsonOptions) ?? throw new InvalidDataException("A GitHub list item is null.");
            }
            path = null;
            if (response.Headers.TryGetValue("Link", out var links))
            {
                foreach (var link in links)
                {
                    foreach (Match match in LinkPattern().Matches(link))
                    {
                        if (match.Groups["rel"].Value.Split(' ').Contains("next", StringComparer.Ordinal))
                            path = RelativeContinuation(new Uri(match.Groups["url"].Value, UriKind.Absolute));
                    }
                }
            }
        }
    }

    /// <summary>Creates a GraphQL transport, including the different Enterprise API prefix.</summary>
    /// <param name="handler">Optional separately owned handler; do not reuse a handler owned by another client.</param>
    /// <returns>A separately disposable GraphQL client sharing the credential provider and limits.</returns>
    public GitHubGraphQLClient CreateGraphQLClient(HttpMessageHandler? handler = null)
    {
        var root = BaseUri.AbsolutePath.EndsWith("/api/v3/", StringComparison.Ordinal)
            ? new Uri(BaseUri, "../../api/") : BaseUri;
        return new GitHubGraphQLClient(Options with { BaseUri = root }, handler);
    }

    /// <summary>Parses standard GitHub pagination links without splitting commas inside URLs.</summary>
    /// <returns>The generated pagination-link matcher.</returns>
    [GeneratedRegex("<(?<url>[^>]+)>\\s*;\\s*rel=\"(?<rel>[^\"]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex LinkPattern();
}

/// <summary>Supports unrestricted GraphQL queries and mutations; selection sets are supplied by the caller.</summary>
public sealed class GitHubGraphQLClient : DevOpsClientBase
{
    /// <summary>Creates a GraphQL client rooted at https://api.github.com/ or an Enterprise /api/ prefix.</summary>
    /// <param name="options">Trusted GraphQL root and credentials.</param>
    /// <param name="handler">Optional owned handler.</param>
    public GitHubGraphQLClient(DevOpsClientOptions options, HttpMessageHandler? handler = null) : base(options, handler)
    {
        Projects = new GitHubProjectsClient(this);
    }

    /// <summary>Gets ProjectsV2 work-item, field and iteration assignment management.</summary>
    public GitHubProjectsClient Projects { get; }

    /// <summary>Executes a GraphQL query or mutation and retains data, errors and extensions.</summary>
    /// <remarks>HTTP 200 can contain GraphQL errors or partial data; inspect Errors before treating a mutation as successful.</remarks>
    /// <typeparam name="T">The selected data schema.</typeparam>
    /// <param name="query">The complete query or mutation.</param>
    /// <param name="variables">Optional variables; values are JSON serialized, not interpolated into the query.</param>
    /// <param name="operationName">Optional operation name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The GraphQL envelope and HTTP metadata.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<T>>> ExecuteAsync<T>(string query, object? variables = null,
        string? operationName = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        return SendAsync<GitHubGraphQLResult<T>>(HttpMethod.Post, "graphql", new { query, variables, operationName },
            cancellationToken: cancellationToken);
    }
}

/// <summary>Retains GraphQL partial data, errors and extensions without losing provider-specific fields.</summary>
/// <typeparam name="T">Selected response data.</typeparam>
/// <param name="Data">Data returned by the requested selection set.</param>
/// <param name="Errors">GraphQL errors, including HTTP-success failures.</param>
/// <param name="Extensions">Optional provider extensions.</param>
public sealed record GitHubGraphQLResult<T>(T? Data, JsonElement? Errors, JsonElement? Extensions);
