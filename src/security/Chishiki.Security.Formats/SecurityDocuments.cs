// -----------------------------------------------------------------------------
// File:        SecurityDocuments.cs
// Author:      Piergiorgio Vagnozzi
// Description: Defines editable security interchange documents with preserved extensions.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chishiki.Security.Formats;

/// <summary>Retains unmodeled standard fields during read, manipulation and serialization.</summary>
public abstract class ExtensibleDocument
{
    /// <summary>Gets or sets original fields not modeled by this implementation.</summary>
    [JsonExtensionData] public Dictionary<string, JsonElement> Extensions { get; set; } = [];
}

/// <summary>Represents an OSV vulnerability document, not an executable SAST rule.</summary>
public sealed class OsvDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the source vulnerability identifier.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets the schema version.</summary>
    [JsonPropertyName("schema_version")] public string? SchemaVersion { get; set; }
    /// <summary>Gets or sets the modification timestamp.</summary>
    public DateTimeOffset Modified { get; set; }
    /// <summary>Gets or sets the withdrawal timestamp.</summary>
    public DateTimeOffset? Withdrawn { get; set; }
    /// <summary>Gets or sets equivalent identifiers.</summary>
    public List<string> Aliases { get; set; } = [];
    /// <summary>Gets or sets related, non-equivalent identifiers.</summary>
    public List<string> Related { get; set; } = [];
    /// <summary>Gets or sets affected package constraints.</summary>
    public List<OsvAffected> Affected { get; set; } = [];
}

/// <summary>Represents an OSV affected package.</summary>
public sealed class OsvAffected : ExtensibleDocument
{
    /// <summary>Gets or sets the package identity.</summary>
    public OsvPackage? Package { get; set; }
    /// <summary>Gets or sets ordered range definitions.</summary>
    public List<OsvRange> Ranges { get; set; } = [];
    /// <summary>Gets or sets explicitly affected versions.</summary>
    public List<string> Versions { get; set; } = [];
}

/// <summary>Represents an ecosystem-scoped package identity.</summary>
public sealed class OsvPackage : ExtensibleDocument
{
    /// <summary>Gets or sets the ecosystem.</summary>
    public string Ecosystem { get; set; } = "";
    /// <summary>Gets or sets the package name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the package URL.</summary>
    public string? Purl { get; set; }
}

/// <summary>Retains OSV range type, repository and ordered event boundaries.</summary>
public sealed class OsvRange : ExtensibleDocument
{
    /// <summary>Gets or sets SEMVER, ECOSYSTEM or GIT ordering.</summary>
    public string Type { get; set; } = "";
    /// <summary>Gets or sets the Git repository identity.</summary>
    public string? Repo { get; set; }
    /// <summary>Gets or sets the ordered event objects without collapsing boundary kinds.</summary>
    public List<Dictionary<string, string>> Events { get; set; } = [];
}

/// <summary>Represents a CSAF advisory with its original structured product tree and vulnerabilities.</summary>
public sealed class CsafDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the document metadata.</summary>
    public CsafMetadata? Document { get; set; }
    /// <summary>Gets or sets the product tree without flattening relationships.</summary>
    [JsonPropertyName("product_tree")] public CsafProductTree? ProductTree { get; set; }
    /// <summary>Gets or sets vulnerability objects including product_status and remediations.</summary>
    public List<CsafVulnerability> Vulnerabilities { get; set; } = [];
}

/// <summary>Represents a CycloneDX inventory.</summary>
public sealed class CycloneDxDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the format discriminator.</summary>
    [JsonPropertyName("bomFormat")] public string BomFormat { get; set; } = "CycloneDX";
    /// <summary>Gets or sets the specification version.</summary>
    [JsonPropertyName("specVersion")] public string SpecVersion { get; set; } = "1.6";
    /// <summary>Gets or sets the BOM serial number.</summary>
    [JsonPropertyName("serialNumber")] public string? SerialNumber { get; set; }
    /// <summary>Gets or sets the revision.</summary>
    public int Version { get; set; } = 1;
    /// <summary>Gets or sets nested software components.</summary>
    public List<BomComponent> Components { get; set; } = [];
    /// <summary>Gets or sets graph edges indexed by component reference.</summary>
    public List<BomDependency> Dependencies { get; set; } = [];
}

/// <summary>Represents one inventory component with a stable BOM reference.</summary>
public sealed class BomComponent : ExtensibleDocument
{
    /// <summary>Gets or sets the stable component reference.</summary>
    [JsonPropertyName("bom-ref")] public string? Reference { get; set; }
    /// <summary>Gets or sets the component type.</summary>
    public string Type { get; set; } = "library";
    /// <summary>Gets or sets its name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets its version.</summary>
    public string? Version { get; set; }
    /// <summary>Gets or sets its package URL.</summary>
    public string? Purl { get; set; }
    /// <summary>Gets or sets its CPE.</summary>
    public string? Cpe { get; set; }
    /// <summary>Gets or sets nested components.</summary>
    public List<BomComponent> Components { get; set; } = [];
}

/// <summary>Represents directed dependency graph edges.</summary>
public sealed class BomDependency : ExtensibleDocument
{
    /// <summary>Gets or sets the owning component reference.</summary>
    [JsonPropertyName("ref")] public string Reference { get; set; } = "";
    /// <summary>Gets or sets referenced dependency identifiers.</summary>
    [JsonPropertyName("dependsOn")] public List<string> DependsOn { get; set; } = [];
}

/// <summary>Represents an SPDX JSON inventory while retaining original package and relationship objects.</summary>
public sealed class SpdxDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the SPDX version.</summary>
    [JsonPropertyName("spdxVersion")] public string SpdxVersion { get; set; } = "";
    /// <summary>Gets or sets the namespace identifying the inventory.</summary>
    [JsonPropertyName("documentNamespace")] public string DocumentNamespace { get; set; } = "";
    /// <summary>Gets or sets package definitions.</summary>
    public List<SpdxPackage> Packages { get; set; } = [];
    /// <summary>Gets or sets typed relationships.</summary>
    public List<SpdxRelationship> Relationships { get; set; } = [];
}

/// <summary>Represents contextual OpenVEX assertions, never implicit safety decisions.</summary>
public sealed class OpenVexDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the JSON-LD context.</summary>
    [JsonPropertyName("@context")] public JsonElement Context { get; set; }
    /// <summary>Gets or sets the document identity.</summary>
    [JsonPropertyName("@id")] public string Id { get; set; } = "";
    /// <summary>Gets or sets the issuer.</summary>
    public string Author { get; set; } = "";
    /// <summary>Gets or sets the timestamp.</summary>
    public DateTimeOffset Timestamp { get; set; }
    /// <summary>Gets or sets the revision.</summary>
    public int Version { get; set; } = 1;
    /// <summary>Gets or sets product-scoped vulnerability statements.</summary>
    public List<VexStatement> Statements { get; set; } = [];
}

/// <summary>Represents a VEX statement retaining product identity and justification.</summary>
public sealed class VexStatement : ExtensibleDocument
{
    /// <summary>Gets or sets the vulnerability identity object.</summary>
    public VexVulnerability Vulnerability { get; set; } = new();
    /// <summary>Gets or sets the exact products to which this statement applies.</summary>
    public List<VexProduct> Products { get; set; } = [];
    /// <summary>Gets or sets the contextual affectedness status.</summary>
    public string Status { get; set; } = "under_investigation";
    /// <summary>Gets or sets the not-affected justification.</summary>
    public string? Justification { get; set; }
    /// <summary>Gets or sets an explanatory impact statement.</summary>
    [JsonPropertyName("impact_statement")] public string? ImpactStatement { get; set; }
}

/// <summary>Represents SARIF results; executable query bodies remain in their native engine format.</summary>
public sealed class SarifDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the SARIF version.</summary>
    public string Version { get; set; } = "2.1.0";
    /// <summary>Gets or sets scanner runs.</summary>
    public List<SarifRun> Runs { get; set; } = [];
}

/// <summary>Represents an individual scanner execution.</summary>
public sealed class SarifRun : ExtensibleDocument
{
    /// <summary>Gets or sets scanner identity and rule descriptors.</summary>
    public JsonElement Tool { get; set; }
    /// <summary>Gets or sets findings.</summary>
    public List<SarifResult> Results { get; set; } = [];
}

/// <summary>Represents a finding with preserved locations, flows, fingerprints and suppressions.</summary>
public sealed class SarifResult : ExtensibleDocument
{
    /// <summary>Gets or sets the detector identifier.</summary>
    [JsonPropertyName("ruleId")] public string? RuleId { get; set; }
    /// <summary>Gets or sets the message object.</summary>
    public JsonElement Message { get; set; }
    /// <summary>Gets or sets the reporting level.</summary>
    public string? Level { get; set; }
    /// <summary>Gets or sets source locations.</summary>
    public List<JsonElement> Locations { get; set; } = [];
}

/// <summary>Represents Semgrep YAML or JSON rules without executing imported patterns.</summary>
public sealed class SemgrepDocument : ExtensibleDocument
{
    /// <summary>Gets or sets native engine rules.</summary>
    public List<SemgrepRule> Rules { get; set; } = [];
}

/// <summary>Represents native Semgrep metadata and preserves pattern/taint operators as structured extensions.</summary>
public sealed class SemgrepRule : ExtensibleDocument
{
    /// <summary>Gets or sets the detector identity.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets the finding message.</summary>
    public string Message { get; set; } = "";
    /// <summary>Gets or sets supported source languages.</summary>
    public List<string> Languages { get; set; } = [];
    /// <summary>Gets or sets severity.</summary>
    public string Severity { get; set; } = "WARNING";
    /// <summary>Gets or sets the native pattern or taint mode.</summary>
    public string? Mode { get; set; }
}
