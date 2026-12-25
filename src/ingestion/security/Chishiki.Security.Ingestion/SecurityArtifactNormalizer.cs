// -----------------------------------------------------------------------------
// File:        SecurityArtifactNormalizer.cs
// Author:      Piergiorgio Vagnozzi
// Description: Normalizes interchange artifacts into deterministic typed documents and child records.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text;
using System.Text.Json;
using Chishiki.Security.Analysis;
using Chishiki.Security.Formats;
using Chishiki.Security.Vulnerability.Models;

namespace Chishiki.Security.Ingestion;

/// <summary>Identifies supported input document families.</summary>
public enum SecurityArtifactFormat
{
    /// <summary>OSV vulnerability document.</summary>
    Osv,
    /// <summary>CSAF advisory.</summary>
    Csaf,
    /// <summary>CycloneDX inventory.</summary>
    CycloneDx,
    /// <summary>SPDX JSON inventory.</summary>
    Spdx,
    /// <summary>OpenVEX assertions.</summary>
    OpenVex,
    /// <summary>SARIF scanner results.</summary>
    Sarif,
    /// <summary>Semgrep native rules.</summary>
    Semgrep,
    /// <summary>OVAL XML definitions.</summary>
    Oval,
    /// <summary>Native Sigma document.</summary>
    Sigma,
    /// <summary>Native Nuclei document.</summary>
    Nuclei,
    /// <summary>Native YARA text artifact.</summary>
    Yara
}

/// <summary>Identifies normalized child collections available for C# queries.</summary>
public enum SecurityRecordKind
{
    /// <summary>Compiled or native rule definitions.</summary>
    Rules,
    /// <summary>Inventory components.</summary>
    Components,
    /// <summary>Scanner findings.</summary>
    Findings,
    /// <summary>Contextual VEX statements.</summary>
    VexStatements
}

/// <summary>Provides stable source/document identity and exact source content.</summary>
/// <param name="SourceId">The source or target-scoped producer identity.</param>
/// <param name="DocumentId">The stable external document identity.</param>
/// <param name="Format">The input format.</param>
/// <param name="Content">The bounded original content.</param>
/// <param name="IsYaml">Whether a YAML-capable format uses YAML.</param>
public sealed record SecurityArtifact(string SourceId, string DocumentId, SecurityArtifactFormat Format, string Content, bool IsYaml = false);

/// <summary>Represents a stable normalized child row.</summary>
/// <param name="Id">The document-local child identity.</param>
/// <param name="Payload">The canonical JSON content.</param>
public sealed record NormalizedSecurityRow(string Id, string Payload);

/// <summary>Represents a deterministic replacement snapshot of one source document.</summary>
public sealed record NormalizedSecurityArtifact
{
    /// <summary>Gets the exact original source artifact.</summary>
    public required SecurityArtifact Original { get; init; }
    /// <summary>Gets the canonical converted document.</summary>
    public required string Payload { get; init; }
    /// <summary>Gets the normalized content and compiler version digest.</summary>
    public required string ContentHash { get; init; }
    /// <summary>Gets original artifact provenance.</summary>
    public required string RawHash { get; init; }
    /// <summary>Gets whether rule execution is supported, independent of read support.</summary>
    public required string ExecutionStatus { get; init; }
    /// <summary>Gets compiled or native rules.</summary>
    public IReadOnlyList<NormalizedSecurityRow> Rules { get; init; } = [];
    /// <summary>Gets inventory components.</summary>
    public IReadOnlyList<NormalizedSecurityRow> Components { get; init; } = [];
    /// <summary>Gets scanner findings.</summary>
    public IReadOnlyList<NormalizedSecurityRow> Findings { get; init; } = [];
    /// <summary>Gets contextual product-scoped VEX statements.</summary>
    public IReadOnlyList<NormalizedSecurityRow> VexStatements { get; init; } = [];
}

/// <summary>Converts documents without executing imported rules, probes or exploit code.</summary>
public static class SecurityArtifactNormalizer
{
    /// <summary>Gets the normalization/compiler contract version.</summary>
    public const string Version = "1";

    /// <summary>Parses and converts a source document into an idempotent replacement snapshot.</summary>
    /// <param name="artifact">The original input document.</param>
    /// <returns>Canonical data and family-specific child rows.</returns>
    public static NormalizedSecurityArtifact Normalize(SecurityArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(artifact);
        ArgumentException.ThrowIfNullOrWhiteSpace(artifact.SourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(artifact.DocumentId);
        if (Encoding.UTF8.GetByteCount(artifact.SourceId) > 512 || Encoding.UTF8.GetByteCount(artifact.DocumentId) > 512)
            throw new InvalidDataException("Artifact identities exceed the index-safe byte limit.");
        if (Encoding.UTF8.GetByteCount(artifact.Content) > 8 * 1024 * 1024)
            throw new InvalidDataException("Artifact exceeds 8 MiB.");
        if (artifact.IsYaml && artifact.Format is not (SecurityArtifactFormat.Semgrep or SecurityArtifactFormat.Sigma or SecurityArtifactFormat.Nuclei))
            throw new InvalidDataException("YAML is not supported for this document family.");
        var parseContent = artifact.Content.StartsWith('\uFEFF') ? artifact.Content[1..] : artifact.Content;
        var bytes = artifact.IsYaml ? SecurityDocumentReader.YamlToJson(parseContent) : Encoding.UTF8.GetBytes(parseContent);
        object value;
        var rules = new List<NormalizedSecurityRow>();
        var components = new List<NormalizedSecurityRow>();
        var findings = new List<NormalizedSecurityRow>();
        var statements = new List<NormalizedSecurityRow>();
        var status = "FactsOnly";
        switch (artifact.Format)
        {
            case SecurityArtifactFormat.Osv:
                var osv = SecurityDocumentReader.Read<OsvDocument>(bytes);
                if (osv.Id != artifact.DocumentId)
                    throw new InvalidDataException("OSV identity must match the external document ID.");
                osv.Aliases = osv.Aliases.Select(Identifier).Select(identifier => identifier.Value).Distinct(StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal).ToList();
                osv.Related = osv.Related.Select(Identifier).Select(identifier => identifier.Value).Distinct(StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal).ToList();
                osv.Modified = osv.Modified.ToUniversalTime();
                osv.Withdrawn = osv.Withdrawn?.ToUniversalTime();
                value = osv;
                var entry = new SecurityEntry
                {
                    SourceId = artifact.SourceId,
                    SourceEntryId = osv.Id,
                    Kind = EntryKind.Vulnerability,
                    WithdrawnAt = osv.Withdrawn,
                    Aliases = osv.Aliases.Append(osv.Id).Select(Identifier).Distinct().ToArray(),
                    RelatedEntries = osv.Related.Select(Identifier).Distinct().ToArray(),
                    AffectedProducts = [.. osv.Affected.Select(affected => new AffectedProduct
                    {
                        Name = affected.Package?.Name, Ecosystem = affected.Package?.Ecosystem, PackageUrl = affected.Package?.Purl,
                        KnownAffectedVersions = affected.Versions,
                        VersionRanges = [.. affected.Ranges.Select(range => new VersionRange
                        {
                            Type = range.Type, Repository = range.Repo,
                            Events = range.Events.SelectMany(item => item).Select(item => new VersionRangeEvent { Type = item.Key, Version = item.Value }).ToArray()
                        })]
                    })]
                };
                rules.AddRange(SecurityRuleCompiler.Compile(entry).Select(rule => Row(rule.RuleId, rule)));
                status = "NuGetOnlyOtherEcosystemsUnsupported";
                break;

            case SecurityArtifactFormat.Csaf:
                value = SecurityDocumentReader.Read<CsafDocument>(bytes);
                status = "ApplicabilityCompilerRequired";
                break;

            case SecurityArtifactFormat.CycloneDx:
                var bom = SecurityDocumentReader.Read<CycloneDxDocument>(bytes);
                value = bom;
                void AddComponents(IEnumerable<BomComponent> items, int depth)
                {
                    if (depth > 64)
                    {
                        throw new InvalidDataException("Inventory nesting exceeds 64 levels.");
                    }

                    foreach (var component in items)
                    {
                        var id = component.Reference ?? component.Purl;
                        if (string.IsNullOrWhiteSpace(id))
                            throw new InvalidDataException("Inventory components require bom-ref or purl.");
                        components.Add(Row(id, component));
                        AddComponents(component.Components, depth + 1);
                    }
                }
                AddComponents(bom.Components, 0);
                break;

            case SecurityArtifactFormat.Spdx:
                var spdx = SecurityDocumentReader.Read<SpdxDocument>(bytes);
                value = spdx;
                components.AddRange(spdx.Packages.Select(package => !string.IsNullOrWhiteSpace(package.Id) ? Row(package.Id, package)
                    : throw new InvalidDataException("SPDX packages require SPDXID.")));
                break;

            case SecurityArtifactFormat.OpenVex:
                var vex = SecurityDocumentReader.Read<OpenVexDocument>(bytes);
                vex.Timestamp = vex.Timestamp.ToUniversalTime();
                value = vex;
                statements.AddRange(vex.Statements.Select(statement =>
                {
                    var identity = JsonSerializer.SerializeToElement(new { statement.Vulnerability, statement.Products });
                    return Row(SecurityDocumentReader.Hash(SecurityDocumentReader.Canonicalize(identity)), statement);
                }));
                status = "IssuerTrustAndProductScopeRequired";
                break;

            case SecurityArtifactFormat.Sarif:
                var sarif = SecurityDocumentReader.Read<SarifDocument>(bytes);
                value = sarif;
                foreach (var run in sarif.Runs)
                {
                    foreach (var result in run.Results)
                    {
                        _ = result.Extensions.TryGetValue("partialFingerprints", out var fingerprints);
                        _ = result.Extensions.TryGetValue("properties", out var properties);
                        _ = result.Extensions.TryGetValue("ruleIndex", out var ruleIndex);
                        // Unlocated findings need their native payload identity to avoid collapsing different components.
                        var identity = JsonSerializer.SerializeToElement(new
                        {
                            run.Tool,
                            result.RuleId,
                            result.Locations,
                            fingerprints = fingerprints.ValueKind == JsonValueKind.Undefined ? (JsonElement?)null : fingerprints,
                            properties = properties.ValueKind == JsonValueKind.Undefined ? (JsonElement?)null : properties,
                            ruleIndex = ruleIndex.ValueKind == JsonValueKind.Undefined ? (JsonElement?)null : ruleIndex,
                            unlocated = result.Locations.Count == 0 ? result : null
                        });
                        findings.Add(Row(SecurityDocumentReader.Hash(SecurityDocumentReader.Canonicalize(identity)), result));
                    }
                }
                break;

            case SecurityArtifactFormat.Semgrep:
                var semgrep = SecurityDocumentReader.Read<SemgrepDocument>(bytes);
                value = semgrep;
                rules.AddRange(semgrep.Rules.Select(rule => Row(rule.Id, rule)));
                status = "NativeSemgrepExecutorRequired";
                break;

            case SecurityArtifactFormat.Oval:
                var xml = SecurityDocumentReader.ReadOval(parseContent);
                value = new OvalDocument { Xml = xml.ToString(System.Xml.Linq.SaveOptions.DisableFormatting) };
                rules.Add(Row(artifact.DocumentId, value));
                status = "NativeOvalExecutorRequired";
                break;

            case SecurityArtifactFormat.Sigma:
                var sigma = SecurityDocumentReader.Read<SigmaDocument>(bytes);
                value = sigma;
                rules.Add(Row(sigma.Id ?? artifact.DocumentId, sigma));
                status = "NativeSigmaExecutorRequired";
                break;

            case SecurityArtifactFormat.Nuclei:
                var nuclei = SecurityDocumentReader.Read<NucleiDocument>(bytes);
                value = nuclei;
                rules.Add(Row(nuclei.Id, nuclei));
                status = "NativeNucleiExecutorRequired";
                break;
            case SecurityArtifactFormat.Yara:
                value = new YaraDocument { Source = artifact.Content };
                rules.Add(Row(artifact.DocumentId, value));
                status = "NativeYaraExecutorRequired";
                break;

            default:
                throw new NotSupportedException("Unknown security artifact format.");
        }
        var payload = SecurityDocumentReader.Canonicalize(JsonSerializer.SerializeToElement(value, SecurityDocumentReader.Options));
        return rules.Count + components.Count + findings.Count + statements.Count > 100_000
            || Encoding.UTF8.GetByteCount(payload) + rules.Concat(components).Concat(findings).Concat(statements).Sum(row => (long)Encoding.UTF8.GetByteCount(row.Payload)) > 32L * 1024 * 1024
            ? throw new InvalidDataException("Converted document exceeds the projection budget.")
            : new NormalizedSecurityArtifact
            {
                Original = artifact,
                Payload = payload,
                RawHash = SecurityDocumentReader.Hash(artifact.Content),
                ContentHash = SecurityDocumentReader.Hash(Version + ":" + artifact.Format + ":" + payload),
                ExecutionStatus = status,
                Rules = Unique(rules),
                Components = Unique(components),
                Findings = Unique(findings),
                VexStatements = Unique(statements)
            };
    }

    /// <summary>Preserves explicit identifier namespaces without conflating related identifiers and aliases.</summary>
    /// <param name="value">The source identifier.</param>
    /// <returns>A namespace-qualified source identifier.</returns>
    private static EntryIdentifier Identifier(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var separator = value.IndexOf('-');
        var identifierNamespace = separator > 0 ? value[..separator].ToUpperInvariant() : "OSV";
        return new EntryIdentifier { Namespace = identifierNamespace, Value = identifierNamespace is "CVE" or "GHSA" or "CWE" or "CAPEC" ? value.ToUpperInvariant() : value };
    }

    /// <summary>Creates deterministic child content.</summary>
    private static NormalizedSecurityRow Row<T>(string id, T value) => new(id,
        SecurityDocumentReader.Canonicalize(JsonSerializer.SerializeToElement(value, SecurityDocumentReader.Options)));

    /// <summary>Rejects conflicting duplicate identities instead of silently overwriting data.</summary>
    private static NormalizedSecurityRow[] Unique(List<NormalizedSecurityRow> rows) => rows.Select(row =>
        !string.IsNullOrWhiteSpace(row.Id) && Encoding.UTF8.GetByteCount(row.Id) <= 1536 ? row
            : throw new InvalidDataException("Child identity is empty or exceeds its index-safe byte limit.")).GroupBy(row => row.Id, StringComparer.Ordinal)
        .Select(group => group.Select(row => row.Payload).Distinct(StringComparer.Ordinal).Count() == 1 ? group.First()
            : throw new InvalidDataException("Conflicting duplicate child identity.")).OrderBy(row => row.Id, StringComparer.Ordinal).ToArray();

}

/// <summary>Describes one immutable original artifact version.</summary>
/// <param name="ContentHash">The exact UTF-8 content digest.</param>
/// <param name="Format">The source format discriminator.</param>
/// <param name="RetrievedAt">The archival timestamp.</param>
public sealed record SecurityArtifactVersion(string ContentHash, string Format, DateTimeOffset RetrievedAt);

/// <summary>Describes committed write counts, not only the input page length.</summary>
/// <param name="Inserted">New normalized documents.</param>
/// <param name="Updated">Changed normalized documents.</param>
/// <param name="Unchanged">Identical normalized documents skipped.</param>
/// <param name="ChildWrites">Changed child rows written.</param>
public sealed record SecurityWriteStatistics(int Inserted, int Updated, int Unchanged, int ChildWrites);

/// <summary>Persists a complete converted document snapshot atomically.</summary>
public interface ISecurityArtifactStore
{
    /// <summary>Stores only new or changed data while preserving original artifacts.</summary>
    /// <param name="artifact">The converted source document.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Actual write statistics.</returns>
    Task<SecurityWriteStatistics> SaveAsync(NormalizedSecurityArtifact artifact, CancellationToken cancellationToken = default);

    /// <summary>Records a bounded, sanitized failed operation independently of its rolled-back data.</summary>
    /// <param name="sourceId">The source identity.</param>
    /// <param name="documentId">The external document identity.</param>
    /// <param name="failureKind">The non-sensitive failure category.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task RecordFailureAsync(string sourceId, string documentId, string failureKind, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

/// <summary>Produces a bounded artifact-ingestion report.</summary>
public sealed record SecurityArtifactReport
{
    /// <summary>Gets a unique execution identity.</summary>
    public Guid RunId { get; init; } = Guid.NewGuid();
    /// <summary>Gets the completion timestamp.</summary>
    public DateTimeOffset CompletedAt { get; init; } = DateTimeOffset.UtcNow;
    /// <summary>Gets actual accumulated write counters.</summary>
    public required SecurityWriteStatistics Statistics { get; init; }
    /// <summary>Gets the processed document count.</summary>
    public int Documents { get; init; }
}

/// <summary>Coordinates streaming, bounded-memory conversion and idempotent persistence.</summary>
public sealed class SecurityArtifactIngestionService(ISecurityArtifactStore store)
{
    /// <summary>Records a sanitized failure report.</summary>
    /// <param name="sourceId">The source identity.</param>
    /// <param name="documentId">The external document identity.</param>
    /// <param name="failureKind">The failure category.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task representing report persistence.</returns>
    public Task RecordFailureAsync(string sourceId, string documentId, string failureKind, CancellationToken cancellationToken = default) =>
        store.RecordFailureAsync(sourceId, documentId, failureKind, cancellationToken);

    /// <summary>Converts and commits each document independently; failures are propagated for safe replay.</summary>
    /// <param name="artifacts">The streaming input sequence.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>Committed aggregate write statistics.</returns>
    public async Task<SecurityArtifactReport> IngestAsync(IAsyncEnumerable<SecurityArtifact> artifacts, CancellationToken cancellationToken = default)
    {
        var inserted = 0;
        var updated = 0;
        var unchanged = 0;
        var children = 0;
        var documents = 0;
        await foreach (var artifact in artifacts.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var normalized = SecurityArtifactNormalizer.Normalize(artifact);
            var result = await store.SaveAsync(normalized, cancellationToken).ConfigureAwait(false);
            inserted += result.Inserted;
            updated += result.Updated;
            unchanged += result.Unchanged;
            children += result.ChildWrites;
            documents++;
        }
        return new SecurityArtifactReport { Documents = documents, Statistics = new(inserted, updated, unchanged, children) };
    }
}
