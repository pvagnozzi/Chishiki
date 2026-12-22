// -----------------------------------------------------------------------------
// File:        NativeSecurityDocuments.cs
// Author:      Piergiorgio Vagnozzi
// Description: Models native telemetry, runtime, XML and signature rules without executing them.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace Chishiki.Security.Formats;

/// <summary>Represents a native Sigma rule and preserves backend-specific selectors.</summary>
public sealed class SigmaDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the optional stable detector identifier.</summary>
    public string? Id { get; set; }
    /// <summary>Gets or sets the detector title.</summary>
    public string Title { get; set; } = "";
    /// <summary>Gets or sets original log-source selectors.</summary>
    [JsonPropertyName("logsource")] public JsonElement LogSource { get; set; }
    /// <summary>Gets or sets detection selectors and boolean conditions.</summary>
    public JsonElement Detection { get; set; }
}

/// <summary>Represents a Nuclei template without authorizing its requests.</summary>
public sealed class NucleiDocument : ExtensibleDocument
{
    /// <summary>Gets or sets the template identifier.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets descriptive and classification metadata.</summary>
    public JsonElement Info { get; set; }
    /// <summary>Gets or sets native HTTP request and matcher definitions.</summary>
    public List<JsonElement> Http { get; set; } = [];
}

/// <summary>Preserves original OVAL structure for an explicit native interpreter.</summary>
public sealed class OvalDocument
{
    /// <summary>Gets or sets the original safely parsed definitions XML.</summary>
    public string Xml { get; set; } = "";
    /// <summary>Reads the complete XML document without external entities.</summary>
    /// <returns>The editable XML tree.</returns>
    public XDocument ReadDefinitions() => SecurityDocumentReader.ReadOval(Xml);
    /// <summary>Replaces definitions after safe root and entity validation.</summary>
    /// <param name="document">The edited OVAL tree.</param>
    public void SetDefinitions(XDocument document)
    {
        var xml = document.ToString(SaveOptions.DisableFormatting);
        _ = SecurityDocumentReader.ReadOval(xml);
        Xml = xml;
    }
}

/// <summary>Stores native YARA source; grammar validation requires a native YARA compiler.</summary>
public sealed class YaraDocument
{
    /// <summary>Gets or sets the unexecuted native rule source.</summary>
    public string Source { get; set; } = "";
    /// <summary>Gets or sets the source language discriminator.</summary>
    public string Language { get; set; } = "YARA";
}
