// -----------------------------------------------------------------------------
// File:        DmsGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain implementing the Document Management System index and URL generation.
// Created:     2026-07-20
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.Orleans.Grains;

/// <summary>Persisted state for <see cref="DmsGrain"/> — holds document index and soft-delete set.</summary>
[Alias("DmsGrainState")]
[GenerateSerializer]
public sealed class DmsGrainState
{
    /// <summary>Gets or sets the map of document identifiers to their metadata.</summary>
    [Id(0)] public Dictionary<Guid, DocumentMetadata> Documents { get; set; } = [];

    /// <summary>Gets or sets the set of soft-deleted document identifiers.</summary>
    [Id(1)] public HashSet<Guid> Deleted { get; set; } = [];
}

/// <summary>Orleans grain that manages scope-isolated document registration, retrieval, listing, and soft-deletion.</summary>
/// <param name="state">The durable document metadata state.</param>
/// <param name="objectStore">The scope-isolated object backend used to sign real download URLs.</param>
/// <param name="logger">Document lifecycle diagnostics.</param>
public sealed partial class DmsGrain(
    [PersistentState("dms-index", storageName: "Default")] IPersistentState<DmsGrainState> state,
    IObjectStore objectStore,
    ILogger<DmsGrain> logger) : Grain, IDmsGrain
{
    #region Logging

    /// <summary>Records the structured log document registered diagnostic.</summary>
    /// <param name="documentId">The document id argument.</param>
    /// <param name="fileName">The file name argument.</param>
    [LoggerMessage(Level = LogLevel.Information, Message = "Document registered: {DocumentId} ('{FileName}')")]
    private partial void LogDocumentRegistered(Guid documentId, string fileName);

    /// <summary>Records the structured log document deleted diagnostic.</summary>
    /// <param name="documentId">The document id argument.</param>
    [LoggerMessage(Level = LogLevel.Information, Message = "Document deleted: {DocumentId}")]
    private partial void LogDocumentDeleted(Guid documentId);

    /// <summary>Records the structured log document retrieved diagnostic.</summary>
    /// <param name="documentId">The document id argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Document retrieved: {DocumentId}")]
    private partial void LogDocumentRetrieved(Guid documentId);

    #endregion

    #region IDmsGrain

    /// <summary>Registers an uploaded document and returns its newly assigned identifier.</summary>
    /// <param name="metadata">Document metadata. <see cref="DocumentMetadata.Id"/> is replaced with a new value.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The <see cref="Guid"/> assigned to the registered document.</returns>
    public async Task<Guid> RegisterDocumentAsync(DocumentMetadata metadata, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentException.ThrowIfNullOrWhiteSpace(metadata.FileName);
        ObjectStoreIdentity.ValidateKey(metadata.ObjectKey);
        ArgumentOutOfRangeException.ThrowIfNegative(metadata.SizeBytes);
        cancellationToken.ThrowIfCancellationRequested();
        var id = Guid.NewGuid();
        var stored = metadata with { Id = id };
        state.State.Documents[id] = stored;
        await state.WriteStateAsync(cancellationToken);
        LogDocumentRegistered(id, metadata.FileName);
        return id;
    }

    /// <summary>Returns the metadata for a document, or <c>null</c> when not found or soft-deleted.</summary>
    /// <param name="documentId">The document identifier to retrieve.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The <see cref="DocumentMetadata"/> or <c>null</c>.</returns>
    public Task<DocumentMetadata?> GetDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (state.State.Deleted.Contains(documentId))
            return Task.FromResult<DocumentMetadata?>(null);

        state.State.Documents.TryGetValue(documentId, out var doc);
        if (doc is not null)
            LogDocumentRetrieved(documentId);
        return Task.FromResult(doc);
    }

    /// <summary>Returns all non-deleted documents registered in this tenant corpus.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A read-only list of active <see cref="DocumentMetadata"/> records.</returns>
    public Task<IReadOnlyList<DocumentMetadata>> ListDocumentsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<DocumentMetadata> result = state.State.Documents.Values
            .Where(d => !state.State.Deleted.Contains(d.Id))
            .ToList()
            .AsReadOnly();
        return Task.FromResult(result);
    }

    /// <summary>Soft-deletes a document by adding its identifier to the deleted set.</summary>
    /// <param name="documentId">The document identifier to delete.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    public async Task DeleteDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!state.State.Documents.ContainsKey(documentId))
            return;
        state.State.Deleted.Add(documentId);
        await state.WriteStateAsync(cancellationToken);
        LogDocumentDeleted(documentId);
    }

    /// <summary>Returns a five-minute signed URL for the document in this grain's authorized storage scope.</summary>
    /// <param name="documentId">The document identifier.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A URL string pointing to the MinIO object.</returns>
    /// <exception cref="KeyNotFoundException">When the document does not exist or has been deleted.</exception>
    public Task<string> GetDownloadUrlAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!state.State.Documents.TryGetValue(documentId, out var doc) ||
            state.State.Deleted.Contains(documentId))
        {
            throw new KeyNotFoundException($"Document '{documentId}' not found.");
        }

        return objectStore.GetDownloadUrlAsync(ObjectStoreIdentity.Scope("dms", this.GetPrimaryKeyString()),
            doc.ObjectKey, TimeSpan.FromMinutes(5), cancellationToken);
    }

    #endregion
}
