// -----------------------------------------------------------------------------
// File:        DevOpsCollectionClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: Capability-aware collection lifecycle shared by provider domain clients.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;

namespace Chishiki.DevOps;

/// <summary>Manages a provider-selected collection with its documented lifecycle methods.</summary>
/// <remarks>Read-only or asynchronous resources do not pretend to support unsupported CRUD operations.</remarks>
public sealed class DevOpsCollectionClient
{
    /// <summary>The transport owner.</summary>
    private readonly DevOpsClientBase client;
    /// <summary>The list endpoint, which can differ from the resource lifecycle root.</summary>
    private readonly string listPath;
    /// <summary>The documented update method, if supported.</summary>
    private readonly HttpMethod? updateMethod;
    /// <summary>Gets the collection API path.</summary>
    public string Path { get; }
    /// <summary>Gets whether collection creation is supported.</summary>
    public bool SupportsCreate { get; }
    /// <summary>Gets whether resource deletion is supported.</summary>
    public bool SupportsDelete { get; }
    /// <summary>Gets whether resource updates are supported.</summary>
    public bool SupportsUpdate => updateMethod is not null;

    /// <summary>Creates a lifecycle facade with explicitly declared capabilities.</summary>
    /// <param name="client">The owner transport.</param>
    /// <param name="path">The selected API collection path.</param>
    /// <param name="create">Whether POST creation is supported.</param>
    /// <param name="updateMethod">The documented PUT/PATCH update method, or null.</param>
    /// <param name="delete">Whether DELETE is supported.</param>
    /// <param name="listPath">Optional separately scoped list endpoint.</param>
    public DevOpsCollectionClient(DevOpsClientBase client, string path, bool create = false, HttpMethod? updateMethod = null, bool delete = false, string? listPath = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        _ = client.Resource(path);
        this.client = client;
        Path = path;
        if (listPath is not null)
            _ = client.Resource(listPath);
        this.listPath = listPath ?? path;
        SupportsCreate = create;
        SupportsDelete = delete;
        this.updateMethod = updateMethod;
    }

    /// <summary>Gets a list page using documented filters and pagination switches.</summary>
    /// <param name="query">Optional query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The list envelope and response metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> ListAsync(IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, listPath, query: query, cancellationToken: cancellationToken);

    /// <summary>Gets one resource.</summary>
    /// <param name="id">Resource identifier.</param>
    /// <param name="query">Optional expansion and version switches.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The resource and metadata.</returns>
    public Task<DevOpsResponse<JsonElement>> GetAsync(string id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        client.SendAsync<JsonElement>(HttpMethod.Get, Item(id), query: query, cancellationToken: cancellationToken);

    /// <summary>Creates a resource without discarding optional request fields.</summary>
    /// <param name="request">The documented create request.</param>
    /// <param name="query">Optional query switches.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The creation acknowledgement; poll asynchronous operations separately.</returns>
    public Task<DevOpsResponse<JsonElement>> CreateAsync(object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        SupportsCreate ? client.SendAsync<JsonElement>(HttpMethod.Post, Path, request, query, cancellationToken: cancellationToken) : throw new NotSupportedException("This collection has no POST creation API.");

    /// <summary>Updates a resource with the documented PUT/PATCH method.</summary>
    /// <param name="id">Resource identifier.</param>
    /// <param name="request">The documented update request; PUT may require the complete resource.</param>
    /// <param name="query">Optional query switches.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The update acknowledgement.</returns>
    public Task<DevOpsResponse<JsonElement>> UpdateAsync(string id, object request, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        updateMethod is not null ? client.SendAsync<JsonElement>(updateMethod, Item(id), request, query, cancellationToken: cancellationToken) : throw new NotSupportedException("This collection has no resource update API.");

    /// <summary>Deletes a resource only when its lifecycle exposes DELETE.</summary>
    /// <param name="id">Resource identifier.</param>
    /// <param name="query">Optional documented deletion switches.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The deletion acknowledgement.</returns>
    public Task<DevOpsResponse<JsonElement>> DeleteAsync(string id, IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default) =>
        SupportsDelete ? client.SendAsync<JsonElement>(HttpMethod.Delete, Item(id), query: query, cancellationToken: cancellationToken) : throw new NotSupportedException("This collection has no DELETE API.");

    /// <summary>Gets a nested resource facade for API-specific actions and fields.</summary>
    /// <param name="id">Resource identifier.</param>
    /// <param name="subresource">Optional validated relative subresource.</param>
    /// <returns>A facade sharing the owner transport.</returns>
    public DevOpsResourceClient Resource(string id, string? subresource = null) => client.Resource(Item(id) + (subresource is null ? "" : "/" + subresource));

    /// <summary>Escapes a required collection item identifier.</summary>
    /// <param name="id">Resource identifier.</param>
    /// <returns>The relative item path.</returns>
    private string Item(string id) => Path + "/" + DevOpsClientBase.Segment(id);
}
