// -----------------------------------------------------------------------------
// File:        GitHubProjectOperations.cs
// Author:      Piergiorgio Vagnozzi
// Description: Project lifecycle, custom fields and item lifecycle mutations.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.GitHub;

/// <summary>Provides named ProjectsV2 management mutations with complete documented input fields.</summary>
public sealed partial class GitHubProjectsClient
{
    /// <summary>Executes createProjectV2 with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="ownerId">Required GraphQL node identifier or operation value.</param>
    /// <param name="title">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> CreateAsync(string ownerId, string title, CancellationToken cancellationToken = default) =>
        MutateAsync("createProjectV2", "CreateProjectV2Input", new { ownerId = Required(ownerId), title = Required(title) }, cancellationToken);

    /// <summary>Executes updateProjectV2 with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="input">Complete documented mutation input, including IDs and optional clientMutationId.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> UpdateAsync(IReadOnlyDictionary<string, object?> input, CancellationToken cancellationToken = default) =>
        MutateAsync("updateProjectV2", "UpdateProjectV2Input", input, cancellationToken);

    /// <summary>Executes deleteProjectV2 with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> DeleteAsync(string projectId, CancellationToken cancellationToken = default) =>
        MutateAsync("deleteProjectV2", "DeleteProjectV2Input", new { projectId = Required(projectId) }, cancellationToken);

    /// <summary>Executes addProjectV2ItemById with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="contentId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> AddItemAsync(string projectId, string contentId, CancellationToken cancellationToken = default) =>
        MutateAsync("addProjectV2ItemById", "AddProjectV2ItemByIdInput", new { projectId = Required(projectId), contentId = Required(contentId) }, cancellationToken);

    /// <summary>Executes addProjectV2DraftIssue with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="input">Complete documented mutation input, including IDs and optional clientMutationId.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> AddDraftAsync(IReadOnlyDictionary<string, object?> input, CancellationToken cancellationToken = default) =>
        MutateAsync("addProjectV2DraftIssue", "AddProjectV2DraftIssueInput", input, cancellationToken);

    /// <summary>Executes updateProjectV2DraftIssue with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="input">Complete documented mutation input, including IDs and optional clientMutationId.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> UpdateDraftAsync(IReadOnlyDictionary<string, object?> input, CancellationToken cancellationToken = default) =>
        MutateAsync("updateProjectV2DraftIssue", "UpdateProjectV2DraftIssueInput", input, cancellationToken);

    /// <summary>Executes convertProjectV2DraftIssueItemToIssue with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="input">Complete documented mutation input, including IDs and optional clientMutationId.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> ConvertDraftToIssueAsync(IReadOnlyDictionary<string, object?> input, CancellationToken cancellationToken = default) =>
        MutateAsync("convertProjectV2DraftIssueItemToIssue", "ConvertProjectV2DraftIssueItemToIssueInput", input, cancellationToken);

    /// <summary>Executes deleteProjectV2Item with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="itemId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> RemoveItemAsync(string projectId, string itemId, CancellationToken cancellationToken = default) =>
        MutateAsync("deleteProjectV2Item", "DeleteProjectV2ItemInput", new { projectId = Required(projectId), itemId = Required(itemId) }, cancellationToken);

    /// <summary>Executes archiveProjectV2Item with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="itemId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> ArchiveItemAsync(string projectId, string itemId, CancellationToken cancellationToken = default) =>
        MutateAsync("archiveProjectV2Item", "ArchiveProjectV2ItemInput", new { projectId = Required(projectId), itemId = Required(itemId) }, cancellationToken);

    /// <summary>Executes unarchiveProjectV2Item with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="itemId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> UnarchiveItemAsync(string projectId, string itemId, CancellationToken cancellationToken = default) =>
        MutateAsync("unarchiveProjectV2Item", "UnarchiveProjectV2ItemInput", new { projectId = Required(projectId), itemId = Required(itemId) }, cancellationToken);

    /// <summary>Executes updateProjectV2ItemPosition with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="input">Complete documented mutation input, including IDs and optional clientMutationId.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> ReorderItemAsync(IReadOnlyDictionary<string, object?> input, CancellationToken cancellationToken = default) =>
        MutateAsync("updateProjectV2ItemPosition", "UpdateProjectV2ItemPositionInput", input, cancellationToken);

    /// <summary>Executes clearProjectV2ItemFieldValue with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="itemId">Required GraphQL node identifier or operation value.</param>
    /// <param name="fieldId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> ClearFieldValueAsync(string projectId, string itemId, string fieldId, CancellationToken cancellationToken = default) =>
        MutateAsync("clearProjectV2ItemFieldValue", "ClearProjectV2ItemFieldValueInput", new { projectId = Required(projectId), itemId = Required(itemId), fieldId = Required(fieldId) }, cancellationToken);

    /// <summary>Executes createProjectV2Field with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="input">Complete documented mutation input, including IDs and optional clientMutationId.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> CreateFieldAsync(IReadOnlyDictionary<string, object?> input, CancellationToken cancellationToken = default) =>
        MutateAsync("createProjectV2Field", "CreateProjectV2FieldInput", input, cancellationToken);

    /// <summary>Executes updateProjectV2Field with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="input">Complete documented mutation input, including IDs and optional clientMutationId.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> UpdateFieldAsync(IReadOnlyDictionary<string, object?> input, CancellationToken cancellationToken = default) =>
        MutateAsync("updateProjectV2Field", "UpdateProjectV2FieldInput", input, cancellationToken);

    /// <summary>Executes deleteProjectV2Field with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="fieldId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> DeleteFieldAsync(string fieldId, CancellationToken cancellationToken = default) =>
        MutateAsync("deleteProjectV2Field", "DeleteProjectV2FieldInput", new { fieldId = Required(fieldId) }, cancellationToken);

    /// <summary>Executes linkProjectV2ToRepository with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="repositoryId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> LinkRepositoryAsync(string projectId, string repositoryId, CancellationToken cancellationToken = default) =>
        MutateAsync("linkProjectV2ToRepository", "LinkProjectV2ToRepositoryInput", new { projectId = Required(projectId), repositoryId = Required(repositoryId) }, cancellationToken);

    /// <summary>Executes unlinkProjectV2FromRepository with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="repositoryId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> UnlinkRepositoryAsync(string projectId, string repositoryId, CancellationToken cancellationToken = default) =>
        MutateAsync("unlinkProjectV2FromRepository", "UnlinkProjectV2FromRepositoryInput", new { projectId = Required(projectId), repositoryId = Required(repositoryId) }, cancellationToken);

    /// <summary>Executes linkProjectV2ToTeam with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="teamId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> LinkTeamAsync(string projectId, string teamId, CancellationToken cancellationToken = default) =>
        MutateAsync("linkProjectV2ToTeam", "LinkProjectV2ToTeamInput", new { projectId = Required(projectId), teamId = Required(teamId) }, cancellationToken);

    /// <summary>Executes unlinkProjectV2FromTeam with safely serialized variables; inspect GraphQL errors.</summary>
    /// <param name="projectId">Required GraphQL node identifier or operation value.</param>
    /// <param name="teamId">Required GraphQL node identifier or operation value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The mutation response and HTTP metadata; creation responses retain returned resource IDs.</returns>
    public Task<DevOpsResponse<GitHubGraphQLResult<JsonElement>>> UnlinkTeamAsync(string projectId, string teamId, CancellationToken cancellationToken = default) =>
        MutateAsync("unlinkProjectV2FromTeam", "UnlinkProjectV2FromTeamInput", new { projectId = Required(projectId), teamId = Required(teamId) }, cancellationToken);

}
