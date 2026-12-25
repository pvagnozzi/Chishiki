// -----------------------------------------------------------------------------
// File:        GitHubWorkManagement.cs
// Author:      Piergiorgio Vagnozzi
// Description: GitHub issue lifecycle and ProjectsV2 work and iteration management.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.GitHub;

/// <summary>Manages GitHub issues and collaboration without constructing REST paths.</summary>
/// <param name="client">The owner REST transport.</param>
public sealed partial class GitHubIssuesClient(GitHubClient client)
{
    /// <summary>Gets an issue, including provider-specific fields.</summary>
    /// <param name="owner">Repository owner.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="number">Positive issue number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The issue.</returns>
    public Task<DevOpsResponse<GitHubIssue>> GetAsync(string owner, string repository, int number, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, "issues/" + Number(number)).SendAsync<GitHubIssue>(HttpMethod.Get, cancellationToken: cancellationToken);

    /// <summary>Enumerates repository issues; REST may also return pull requests.</summary>
    /// <param name="owner">Repository owner.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="query">State, labels, assignee, milestone and other list filters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The paginated issues.</returns>
    public IAsyncEnumerable<GitHubIssue> EnumerateAsync(string owner, string repository, IReadOnlyDictionary<string, string>? query = null,
        CancellationToken cancellationToken = default) => client.EnumerateAsync<GitHubIssue>(client.Repository(owner, repository, "issues").Path, query, cancellationToken: cancellationToken);

    /// <summary>Creates an issue with all documented fields.</summary>
    /// <param name="owner">Repository owner.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="request">Title, body, labels, assignees, milestone and optional fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created issue.</returns>
    public Task<DevOpsResponse<GitHubIssue>> CreateAsync(string owner, string repository, object request, CancellationToken cancellationToken = default) =>
        client.CreateIssueAsync(owner, repository, request, cancellationToken);

    /// <summary>Updates title/body, labels, assignees, milestone, state or state reason.</summary>
    /// <param name="owner">Repository owner.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="number">Positive issue number.</param>
    /// <param name="request">The complete documented update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated issue.</returns>
    public Task<DevOpsResponse<GitHubIssue>> UpdateAsync(string owner, string repository, int number, object request, CancellationToken cancellationToken = default) =>
        client.Repository(owner, repository, "issues/" + Number(number)).SendAsync<GitHubIssue>(HttpMethod.Patch, request, cancellationToken: cancellationToken);

    /// <summary>Sets lifecycle state through the update API.</summary>
    /// <param name="owner">Repository owner.</param>
    /// <param name="repository">Repository name.</param>
    /// <param name="number">Positive issue number.</param>
    /// <param name="closed">Whether to close rather than reopen.</param>
    /// <param name="reason">Optional documented state reason.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated issue.</returns>
    public Task<DevOpsResponse<GitHubIssue>> SetStateAsync(string owner, string repository, int number, bool closed, string? reason = null,
        CancellationToken cancellationToken = default) => UpdateAsync(owner, repository, number, new { state = closed ? "closed" : "open", state_reason = reason }, cancellationToken);

    /// <summary>Validates a positive issue identifier.</summary>
    /// <param name="number">The number.</param>
    /// <returns>Invariant identifier text.</returns>
    private static string Number(int number) => number > 0 ? number.ToString(System.Globalization.CultureInfo.InvariantCulture) : throw new ArgumentOutOfRangeException(nameof(number));
}

/// <summary>Manages ProjectsV2, work items, custom fields and iteration assignments through GraphQL.</summary>
/// <param name="client">The owner GraphQL transport; dispose it rather than this facade.</param>
public sealed partial class GitHubProjectsClient(GitHubGraphQLClient client)
{
    /// <summary>Finds an organization project by number, without obtaining its node ID through a browser.</summary>
    /// <param name="organization">Organization login.</param>
    /// <param name="number">Positive project number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The project node ID and descriptive fields, or GraphQL errors.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> FindOrganizationProjectAsync(string organization, int number, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        return client.ExecuteAsync<JsonElement>("query($login:String!,$number:Int!){organization(login:$login){projectV2(number:$number){id number title url closed}}}",
            new { login = Required(organization), number }, cancellationToken: cancellationToken);
    }

    /// <summary>Gets one page of organization projects and owner node ID for project creation.</summary>
    /// <param name="organization">Organization login.</param>
    /// <param name="after">Project end cursor.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Projects, owner ID and continuation pageInfo.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> GetOrganizationProjectsAsync(string organization, string? after = null, CancellationToken cancellationToken = default) =>
        client.ExecuteAsync<JsonElement>("query($login:String!,$after:String){organization(login:$login){id projectsV2(first:100,after:$after){pageInfo{hasNextPage endCursor} nodes{id number title url closed}}}}",
            new { login = Required(organization), after }, cancellationToken: cancellationToken);

    /// <summary>Finds a user-owned project and its owner node identifier.</summary>
    /// <param name="username">User login.</param>
    /// <param name="number">Positive project number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The project and owner node IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> FindUserProjectAsync(string username, int number, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        return client.ExecuteAsync<JsonElement>("query($login:String!,$number:Int!){user(login:$login){id projectV2(number:$number){id number title url closed}}}",
            new { login = Required(username), number }, cancellationToken: cancellationToken);
    }

    /// <summary>Gets an item's paginated field values, including its assigned iteration.</summary>
    /// <param name="itemId">Project item node ID.</param>
    /// <param name="after">Field-value end cursor.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Values and pageInfo; unselected value types still retain their __typename.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> GetItemFieldValuesAsync(string itemId, string? after = null, CancellationToken cancellationToken = default) =>
        client.ExecuteAsync<JsonElement>("""
        query($id:ID!,$after:String){node(id:$id){... on ProjectV2Item{
          id fieldValues(first:100,after:$after){pageInfo{hasNextPage endCursor} nodes{
            __typename
            ... on ProjectV2ItemFieldIterationValue{iterationId title startDate duration field{... on ProjectV2IterationField{id name}}}
            ... on ProjectV2ItemFieldTextValue{text field{... on ProjectV2Field{id name}}}
            ... on ProjectV2ItemFieldNumberValue{number field{... on ProjectV2Field{id name}}}
            ... on ProjectV2ItemFieldDateValue{date field{... on ProjectV2Field{id name}}}
            ... on ProjectV2ItemFieldSingleSelectValue{optionId name field{... on ProjectV2SingleSelectField{id name}}}
          }}
        }}}
        """, new { id = Required(itemId), after }, cancellationToken: cancellationToken);

    /// <summary>Gets project details, the first 100 fields and one cursor-paginated item page.</summary>
    /// <param name="projectId">Project GraphQL node identifier.</param>
    /// <param name="after">Optional item end cursor.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Data, pageInfo, iteration configurations and GraphQL errors.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> GetAsync(string projectId, string? after = null, CancellationToken cancellationToken = default) =>
        client.ExecuteAsync<JsonElement>("""
        query($id:ID!,$after:String) {
          node(id:$id) { ... on ProjectV2 {
            id title number closed url
            fields(first:100) { pageInfo { hasNextPage endCursor } nodes {
              ... on ProjectV2Field { id name dataType }
              ... on ProjectV2SingleSelectField { id name options { id name } }
              ... on ProjectV2IterationField { id name configuration { duration startDay iterations { id title startDate duration } completedIterations { id title startDate duration } } }
            } }
            items(first:100,after:$after) { pageInfo { hasNextPage endCursor } nodes {
              id type isArchived content { ... on Issue { id number title } ... on PullRequest { id number title } ... on DraftIssue { id title body } }
            } }
          } }
        }
        """, new { id = Required(projectId), after }, cancellationToken: cancellationToken);

    /// <summary>Gets a cursor-paginated page of all project field definitions and iteration configurations.</summary>
    /// <param name="projectId">Project node identifier.</param>
    /// <param name="after">Field end cursor.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Field definitions and pageInfo.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> GetFieldsAsync(string projectId, string? after = null, CancellationToken cancellationToken = default) =>
        client.ExecuteAsync<JsonElement>("""
        query($id:ID!,$after:String) { node(id:$id) { ... on ProjectV2 {
          fields(first:100,after:$after) { pageInfo { hasNextPage endCursor } nodes {
            ... on ProjectV2Field { id name dataType }
            ... on ProjectV2SingleSelectField { id name options { id name } }
            ... on ProjectV2IterationField { id name configuration { duration startDay iterations { id title startDate duration } completedIterations { id title startDate duration } } }
          } }
        } } }
        """, new { id = Required(projectId), after }, cancellationToken: cancellationToken);

    /// <summary>Assigns a project item to an existing iteration, not to a fabricated sprint resource.</summary>
    /// <param name="projectId">Project node identifier.</param>
    /// <param name="itemId">Project item node identifier.</param>
    /// <param name="fieldId">Iteration field node identifier.</param>
    /// <param name="iterationId">Iteration identifier from the field configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation envelope, including any GraphQL errors.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> AssignIterationAsync(string projectId, string itemId, string fieldId, string iterationId,
        CancellationToken cancellationToken = default) => UpdateFieldValueAsync(projectId, itemId, fieldId, new { iterationId = Required(iterationId) }, cancellationToken);

    /// <summary>Updates text, number, date, single-select or iteration field values.</summary>
    /// <param name="projectId">Project node identifier.</param>
    /// <param name="itemId">Project item node identifier.</param>
    /// <param name="fieldId">Field node identifier.</param>
    /// <param name="value">Documented ProjectV2FieldValue input; select exactly one supported value type.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation envelope.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> UpdateFieldValueAsync(string projectId, string itemId, string fieldId, object value,
        CancellationToken cancellationToken = default) => MutateAsync("updateProjectV2ItemFieldValue", "UpdateProjectV2ItemFieldValueInput",
            new { projectId = Required(projectId), itemId = Required(itemId), fieldId = Required(fieldId), value }, cancellationToken);

    /// <summary>Executes a fixed, library-selected mutation with safely serialized variables.</summary>
    /// <param name="mutation">Library-selected mutation name.</param>
    /// <param name="inputType">Library-selected input type.</param>
    /// <param name="input">Documented input fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Mutation client identifier and GraphQL errors.</returns>
    private Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> MutateAsync(string mutation, string inputType, object input, CancellationToken cancellationToken) =>
        client.ExecuteAsync<JsonElement>($"mutation($input:{inputType}!) {{ {mutation}(input:$input) {{ clientMutationId {MutationSelection(mutation)} }} }}",
            new { input }, cancellationToken: cancellationToken);

    /// <summary>Selects identifiers needed to use newly created project resources.</summary>
    /// <param name="mutation">The fixed mutation name.</param>
    /// <returns>A fixed, schema-specific selection set.</returns>
    private static string MutationSelection(string mutation) => mutation switch
    {
        "createProjectV2" or "updateProjectV2" => "projectV2 { id number title }",
        "addProjectV2ItemById" => "item { id }",
        "addProjectV2DraftIssue" => "projectItem { id }",
        "updateProjectV2ItemFieldValue" or "clearProjectV2ItemFieldValue" => "projectV2Item { id }",
        "createProjectV2Field" or "updateProjectV2Field" => "projectV2Field { ... on ProjectV2Field { id name } ... on ProjectV2SingleSelectField { id name } ... on ProjectV2IterationField { id name } }",
        _ => ""
    };

    /// <summary>Validates a required GraphQL identifier without treating it as source code.</summary>
    /// <param name="value">The identifier.</param>
    /// <returns>The validated value.</returns>
    private static string Required(string value) { ArgumentException.ThrowIfNullOrWhiteSpace(value); return value; }
}
