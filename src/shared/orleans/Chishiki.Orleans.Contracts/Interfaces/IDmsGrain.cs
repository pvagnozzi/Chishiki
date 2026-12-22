// -----------------------------------------------------------------------------
// File:        IDmsGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain interface for the Document Management System.
// Created:     2026-07-20
// Modified:    2026-07-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Orleans.Contracts.Models;

namespace Chishiki.Orleans.Contracts.Interfaces;

/// <summary>
/// Manages document lifecycle (upload, retrieval, versioning, deletion) via MinIO blob storage
/// and PostgreSQL metadata.
/// </summary>
/// <remarks>Keyed by tenant/corpus identifier (string).</remarks>
[Alias("IDmsGrain")]
public interface IDmsGrain : IGrainWithStringKey
{
    /// <summary>Registers an uploaded document and returns its assigned identifier.</summary>
    /// <param name="metadata">Document metadata including filename, MIME type, and object key.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The <see cref="Guid"/> assigned to the new document.</returns>
    [Alias("RegisterDocument")]
    Task<Guid> RegisterDocumentAsync(DocumentMetadata metadata, CancellationToken cancellationToken = default);

    /// <summary>Returns the metadata for a document by its identifier.</summary>
    /// <param name="documentId">The document identifier.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The <see cref="DocumentMetadata"/> or <c>null</c> when not found.</returns>
    [Alias("GetDocument")]
    Task<DocumentMetadata?> GetDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Returns all documents registered in this tenant corpus.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("ListDocuments")]
    Task<IReadOnlyList<DocumentMetadata>> ListDocumentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes a document by its identifier.</summary>
    /// <param name="documentId">The document identifier to delete.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("DeleteDocument")]
    Task DeleteDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Returns a pre-signed MinIO URL for downloading the document (valid 1 hour).</summary>
    /// <param name="documentId">The document identifier.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The pre-signed URL string.</returns>
    [Alias("GetDownloadUrl")]
    Task<string> GetDownloadUrlAsync(Guid documentId, CancellationToken cancellationToken = default);
}
