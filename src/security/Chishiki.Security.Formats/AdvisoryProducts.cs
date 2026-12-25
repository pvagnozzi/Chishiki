// -----------------------------------------------------------------------------
// File:        AdvisoryProducts.cs
// Author:      Piergiorgio Vagnozzi
// Description: Defines editable CSAF product trees and contextual VEX identities.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chishiki.Security.Formats;

/// <summary>Represents CSAF document metadata with preserved tracking and publisher fields.</summary>
public sealed class CsafMetadata : ExtensibleDocument
{
    /// <summary>Gets or sets the CSAF version.</summary>
    [JsonPropertyName("csaf_version")] public string CsafVersion { get; set; } = "";
    /// <summary>Gets or sets the advisory title.</summary>
    public string Title { get; set; } = "";
    /// <summary>Gets or sets the document profile/category.</summary>
    public string Category { get; set; } = "";
}

/// <summary>Represents the product hierarchy without flattening relationships.</summary>
public sealed class CsafProductTree : ExtensibleDocument
{
    /// <summary>Gets or sets hierarchical branches.</summary>
    public List<CsafProductBranch> Branches { get; set; } = [];
    /// <summary>Gets or sets fully identified products.</summary>
    [JsonPropertyName("full_product_names")] public List<CsafProductIdentity> FullProductNames { get; set; } = [];
    /// <summary>Gets or sets native structured product relationships.</summary>
    public List<JsonElement> Relationships { get; set; } = [];
}

/// <summary>Represents a product-tree branch.</summary>
public sealed class CsafProductBranch : ExtensibleDocument
{
    /// <summary>Gets or sets the branch category.</summary>
    public string Category { get; set; } = "";
    /// <summary>Gets or sets the branch name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the terminal product identity.</summary>
    public CsafProductIdentity? Product { get; set; }
    /// <summary>Gets or sets nested branches.</summary>
    public List<CsafProductBranch> Branches { get; set; } = [];
}

/// <summary>Represents an exact advisory product identity.</summary>
public sealed class CsafProductIdentity : ExtensibleDocument
{
    /// <summary>Gets or sets the descriptive product name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the stable product identifier.</summary>
    [JsonPropertyName("product_id")] public string ProductId { get; set; } = "";
    /// <summary>Gets or sets original CPE, purl and other helper identities.</summary>
    [JsonPropertyName("product_identification_helper")] public Dictionary<string, JsonElement> Identification { get; set; } = [];
}

/// <summary>Represents product-scoped vulnerability status without inventing applicability predicates.</summary>
public sealed class CsafVulnerability : ExtensibleDocument
{
    /// <summary>Gets or sets the CVE identifier.</summary>
    public string? Cve { get; set; }
    /// <summary>Gets or sets the vulnerability title.</summary>
    public string? Title { get; set; }
    /// <summary>Gets or sets known affected/fixed/not-affected product identifiers.</summary>
    [JsonPropertyName("product_status")] public Dictionary<string, List<string>> ProductStatus { get; set; } = [];
    /// <summary>Gets or sets source CVSS and related scoring objects.</summary>
    public List<JsonElement> Scores { get; set; } = [];
    /// <summary>Gets or sets original product-scoped remediations.</summary>
    public List<JsonElement> Remediations { get; set; } = [];
}

/// <summary>Represents an exact VEX vulnerability identity.</summary>
public sealed class VexVulnerability : ExtensibleDocument
{
    /// <summary>Gets or sets the globally scoped identity.</summary>
    [JsonPropertyName("@id")] public string? Id { get; set; }
    /// <summary>Gets or sets a well-known vulnerability name.</summary>
    public string? Name { get; set; }
}

/// <summary>Represents a product and its subcomponent scope in a VEX statement.</summary>
public sealed class VexProduct : ExtensibleDocument
{
    /// <summary>Gets or sets the exact product identity.</summary>
    [JsonPropertyName("@id")] public string Id { get; set; } = "";
    /// <summary>Gets or sets scoped subcomponents.</summary>
    public List<VexProduct> Subcomponents { get; set; } = [];
}
