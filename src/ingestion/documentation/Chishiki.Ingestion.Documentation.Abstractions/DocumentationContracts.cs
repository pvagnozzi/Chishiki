// -----------------------------------------------------------------------------
// File:        DocumentationContracts.cs
// Author:      Piergiorgio Vagnozzi
// Description: Defines replayable documentation ingestion contracts independent of storage.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Ingestion.Documentation.Abstractions;

/// <summary>Identifies supported embedded development documentation publishers.</summary>
public enum DocumentationVendor
{
    /// <summary>Espressif ESP-IDF documentation.</summary>
    Espressif,
    /// <summary>NXP MCUXpresso SDK documentation.</summary>
    Nxp,
    /// <summary>STMicroelectronics STM32 documentation.</summary>
    StMicroelectronics,
    /// <summary>Texas Instruments SDK documentation.</summary>
    TexasInstruments,
    /// <summary>Microchip development documentation.</summary>
    Microchip,
    /// <summary>Infineon development documentation.</summary>
    Infineon,
    /// <summary>Nordic Semiconductor development documentation.</summary>
    Nordic,
    /// <summary>Silicon Labs development documentation.</summary>
    SiliconLabs
}

/// <summary>Describes a document in a caller-curated, versioned manifest.</summary>
/// <param name="Uri">The absolute HTTPS document address on an approved publisher host.</param>
/// <param name="Title">The human-readable document title.</param>
/// <param name="Version">The SDK or documentation version used for provenance.</param>
public sealed record DocumentationRequest(Uri Uri, string Title, string Version);

/// <summary>Contains source bytes and provenance for downstream extraction and persistence.</summary>
/// <param name="Vendor">The publisher.</param>
/// <param name="Request">The requested document identity.</param>
/// <param name="MediaType">The validated response media type.</param>
/// <param name="Content">The complete document bytes, not extracted text.</param>
/// <param name="Sha256">The hexadecimal content hash for idempotent persistence.</param>
/// <param name="LastModified">The optional publisher modification timestamp.</param>
public sealed record IngestedDocument(DocumentationVendor Vendor, DocumentationRequest Request,
    string MediaType, ReadOnlyMemory<byte> Content, string Sha256, DateTimeOffset? LastModified);

/// <summary>Downloads one explicit document; failures do not produce fabricated content.</summary>
public interface IDocumentationSourceDriver
{
    /// <summary>Gets the source publisher.</summary>
    DocumentationVendor Vendor { get; }

    /// <summary>Reads a document with cancellation and transport validation.</summary>
    /// <param name="request">The versioned manifest entry to read.</param>
    /// <param name="cancellationToken">Token observed during network I/O.</param>
    /// <returns>The downloaded document and provenance.</returns>
    Task<IngestedDocument> ReadAsync(DocumentationRequest request, CancellationToken cancellationToken = default);
}
