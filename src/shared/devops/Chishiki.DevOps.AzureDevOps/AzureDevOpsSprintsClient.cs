// -----------------------------------------------------------------------------
// File:        AzureDevOpsSprintsClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: Manages iteration definitions, team sprint assignments, capacity, backlog and boards.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps.AzureDevOps;

/// <summary>Manages iteration definitions, team sprint assignments, capacity, backlog and boards.</summary>
/// <param name="client">The owner transport; this facade does not own its lifetime.</param>
public sealed class AzureDevOpsSprintsClient(AzureDevOpsClient client)
{
    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> ListAsync(string project, string team, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetAsync(string project, string team, string iterationId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> AssignAsync(string project, string team, string iterationId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations", new { id = iterationId }, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UnassignAsync(string project, string team, string iterationId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Delete, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetWorkItemsAsync(string project, string team, string iterationId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}/workitems", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCapacitiesAsync(string project, string team, string iterationId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}/capacities", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="memberId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCapacityAsync(string project, string team, string iterationId, string memberId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}/capacities/{S(memberId)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="memberId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateCapacityAsync(string project, string team, string iterationId, string memberId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}/capacities/{S(memberId)}", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetDaysOffAsync(string project, string team, string iterationId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}/teamdaysoff", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="iterationId">Iteration GUID.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateDaysOffAsync(string project, string team, string iterationId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/{S(team)}/_apis/work/teamsettings/iterations/{S(iterationId)}/teamdaysoff", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetTeamSettingsAsync(string project, string team, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateTeamSettingsAsync(string project, string team, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/{S(team)}/_apis/work/teamsettings", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetTeamFieldValuesAsync(string project, string team, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/teamsettings/teamfieldvalues", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateTeamFieldValuesAsync(string project, string team, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/{S(team)}/_apis/work/teamsettings/teamfieldvalues", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBacklogsAsync(string project, string team, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/backlogs", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="backlogId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBacklogWorkItemsAsync(string project, string team, string backlogId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/backlogs/{S(backlogId)}/workItems", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="backlogId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> ReorderBacklogAsync(string project, string team, string backlogId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/{S(team)}/_apis/work/backlogs/{S(backlogId)}/workItems", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBoardsAsync(string project, string team, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/boards", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBoardAsync(string project, string team, string boardId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetColumnsAsync(string project, string team, string boardId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/columns", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateColumnsAsync(string project, string team, string boardId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Put, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/columns", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetRowsAsync(string project, string team, string boardId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/rows", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateRowsAsync(string project, string team, string boardId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Put, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/rows", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetCardSettingsAsync(string project, string team, string boardId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/cardsettings", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateCardSettingsAsync(string project, string team, string boardId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Put, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/cardsettings", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetBoardOptionsAsync(string project, string team, string boardId, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/options", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages team sprint planning, capacity, backlog or board configuration.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="team">Team name or identifier.</param>
    /// <param name="boardId">Documented resource identifier or operation value.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateBoardOptionsAsync(string project, string team, string boardId, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Put, $"{S(project)}/{S(team)}/_apis/work/boards/{S(boardId)}/options", request, query, cancellationToken: cancellationToken);

    /// <summary>Creates a project iteration; assign it separately to each participating team.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateAsync(string project, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/_apis/wit/classificationnodes/iterations", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages the project iteration classification tree, including dates and child nodes.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="path">Classification path with individually escaped segments.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> GetClassificationAsync(string project, string path, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, $"{S(project)}/_apis/wit/classificationnodes/iterations/{C(path)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages the project iteration classification tree, including dates and child nodes.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="path">Classification path with individually escaped segments.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateAsync(string project, string path, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Patch, $"{S(project)}/_apis/wit/classificationnodes/iterations/{C(path)}", request, query, cancellationToken: cancellationToken);

    /// <summary>Manages the project iteration classification tree, including dates and child nodes.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="path">Classification path with individually escaped segments.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteAsync(string project, string path, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Delete, $"{S(project)}/_apis/wit/classificationnodes/iterations/{C(path)}", null, query, cancellationToken: cancellationToken);

    /// <summary>Manages the project iteration classification tree, including dates and child nodes.</summary>
    /// <param name="project">Project name or identifier.</param>
    /// <param name="path">Classification path with individually escaped segments.</param>
    /// <param name="request">Complete documented request, including optional vendor fields.</param>
    /// <param name="query">Optional documented query switches and API version overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The server response and HTTP metadata; asynchronous operations may require status polling.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateChildAsync(string project, string path, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Post, $"{S(project)}/_apis/wit/classificationnodes/iterations/{C(path)}", request, query, cancellationToken: cancellationToken);

    /// <summary>Validates a positive numeric resource identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>Invariant identifier text.</returns>
    private static string Id(int id) => id > 0 ? id.ToString(System.Globalization.CultureInfo.InvariantCulture) : throw new ArgumentOutOfRangeException(nameof(id));
    /// <summary>Escapes a required resource segment.</summary>
    /// <param name="value">The identifier.</param>
    /// <returns>The escaped segment.</returns>
    private static string S(string value) => DevOpsClientBase.Segment(value);
    /// <summary>Escapes every component of an iteration or area classification path.</summary>
    /// <param name="path">The classification path.</param>
    /// <returns>A validated relative classification path.</returns>
    private static string C(string path) => string.Join('/', path.Split('/').Select(S));
}
