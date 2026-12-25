// -----------------------------------------------------------------------------
// File:        SpdxComponents.cs
// Author:      Piergiorgio Vagnozzi
// Description: Models SPDX package identities and inventory relationships.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace Chishiki.Security.Formats;

/// <summary>Represents an SPDX 2.x package retaining source-specific extensions.</summary>
public sealed class SpdxPackage : ExtensibleDocument
{
    /// <summary>Gets or sets the document-local package identifier.</summary>
    [JsonPropertyName("SPDXID")] public string Id { get; set; } = "";
    /// <summary>Gets or sets the package name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the installed package version.</summary>
    [JsonPropertyName("versionInfo")] public string? Version { get; set; }
    /// <summary>Gets or sets original external package identities.</summary>
    [JsonPropertyName("externalRefs")] public List<SpdxExternalReference> ExternalReferences { get; set; } = [];
}

/// <summary>Represents an SPDX external identity such as purl or CPE.</summary>
public sealed class SpdxExternalReference : ExtensibleDocument
{
    /// <summary>Gets or sets the reference category.</summary>
    [JsonPropertyName("referenceCategory")] public string Category { get; set; } = "";
    /// <summary>Gets or sets the identity type.</summary>
    [JsonPropertyName("referenceType")] public string Type { get; set; } = "";
    /// <summary>Gets or sets the exact identity.</summary>
    [JsonPropertyName("referenceLocator")] public string Locator { get; set; } = "";
}

/// <summary>Represents a directed SPDX relationship.</summary>
public sealed class SpdxRelationship : ExtensibleDocument
{
    /// <summary>Gets or sets the source element.</summary>
    [JsonPropertyName("spdxElementId")] public string Source { get; set; } = "";
    /// <summary>Gets or sets the target element.</summary>
    [JsonPropertyName("relatedSpdxElement")] public string Target { get; set; } = "";
    /// <summary>Gets or sets the original relationship type.</summary>
    [JsonPropertyName("relationshipType")] public string Type { get; set; } = "";
}

/// <summary>Converts SPDX inventory facts without guessing ecosystem identity from display names.</summary>
public static class SecurityInventoryConverter
{
    /// <summary>Converts package facts and dependency edges to the common inventory representation.</summary>
    /// <param name="document">The SPDX 2.x inventory.</param>
    /// <returns>A CycloneDX-shaped inventory retaining exact source component identifiers.</returns>
    public static CycloneDxDocument FromSpdx(SpdxDocument document)
    {
        return new()
        {
            Extensions = new() { ["spdxDocumentNamespace"] = System.Text.Json.JsonSerializer.SerializeToElement(document.DocumentNamespace) },
            Components = document.Packages.Select(package => new BomComponent
            {
                Reference = package.Id,
                Name = package.Name,
                Version = package.Version,
                Purl = package.ExternalReferences.FirstOrDefault(reference => reference.Type == "purl")?.Locator,
                Cpe = package.ExternalReferences.FirstOrDefault(reference => reference.Type is "cpe23Type" or "cpe22Type")?.Locator
            }).ToList(),
            Dependencies = document.Relationships.Where(relationship => relationship.Type is "DEPENDS_ON" or "DEPENDENCY_OF")
                .Select(relationship => relationship.Type == "DEPENDS_ON" ? (relationship.Source, relationship.Target) : (relationship.Target, relationship.Source))
                .GroupBy(edge => edge.Item1, StringComparer.Ordinal).Select(group => new BomDependency
                { Reference = group.Key, DependsOn = group.Select(edge => edge.Item2).Distinct(StringComparer.Ordinal).ToList() }).ToList()
        };
    }
}
