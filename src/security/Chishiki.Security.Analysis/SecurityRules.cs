// -----------------------------------------------------------------------------
// File:        SecurityRules.cs
// Author:      Piergiorgio Vagnozzi
// Description: Defines common rule envelopes, evidence and typed dependency evaluation.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;
using Chishiki.Security.Formats;
using Chishiki.Security.Vulnerability.Models;
using NuGet.Versioning;

namespace Chishiki.Security.Analysis;

/// <summary>Distinguishes a finding from unknown or unavailable evaluation.</summary>
public enum EvaluationOutcome
{
    /// <summary>Evidence satisfies the predicate.</summary>
    Match,
    /// <summary>Available evidence excludes the predicate.</summary>
    NoMatch,
    /// <summary>Evidence is insufficient.</summary>
    Unknown,
    /// <summary>The evaluator cannot interpret the predicate.</summary>
    Unsupported
}

/// <summary>Separates analysis families without conflating facts and detectors.</summary>
public enum SecurityRuleKind
{
    /// <summary>Package version applicability.</summary>
    Dependency,
    /// <summary>Product and environment applicability.</summary>
    ProductEnvironment,
    /// <summary>Native source-code pattern.</summary>
    SourcePattern,
    /// <summary>Source-code data-flow predicate.</summary>
    SourceTaint,
    /// <summary>Configuration assessment.</summary>
    Configuration,
    /// <summary>Secret detection.</summary>
    Secret,
    /// <summary>Binary assessment.</summary>
    Binary,
    /// <summary>Explicitly authorized runtime assessment.</summary>
    Runtime
}

/// <summary>Represents a versioned rule retaining native semantics and provenance.</summary>
public sealed record SecurityRule
{
    /// <summary>Gets the stable source-scoped rule identifier.</summary>
    public required string RuleId { get; init; }
    /// <summary>Gets the source identifier.</summary>
    public required string SourceId { get; init; }
    /// <summary>Gets the source advisory identifier.</summary>
    public required string SourceEntryId { get; init; }
    /// <summary>Gets source-provided equivalent vulnerability identifiers.</summary>
    public IReadOnlyList<EntryIdentifier> Identifiers { get; init; } = [];
    /// <summary>Gets related weaknesses, attack patterns or other non-equivalent entries.</summary>
    public IReadOnlyList<EntryIdentifier> RelatedEntries { get; init; } = [];
    /// <summary>Gets the compiler version used to create the rule.</summary>
    public string CompilerVersion { get; init; } = "1";
    /// <summary>Gets the rule family.</summary>
    public SecurityRuleKind Kind { get; init; }
    /// <summary>Gets the required evaluator.</summary>
    public required string Evaluator { get; init; }
    /// <summary>Gets the structured package applicability, if any.</summary>
    public AffectedProduct? Product { get; init; }
    /// <summary>Gets original structured applicability or native rule operators.</summary>
    public JsonElement? NativePredicate { get; init; }
    /// <summary>Gets whether the advisory was withdrawn by this specific source.</summary>
    public bool Withdrawn { get; init; }
}

/// <summary>Represents an evidence-bound finding or explicitly uncertain evaluation.</summary>
public sealed record SecurityFinding
{
    /// <summary>Gets the detector identity.</summary>
    public required string RuleId { get; init; }
    /// <summary>Gets the component identity.</summary>
    public required string ComponentId { get; init; }
    /// <summary>Gets the outcome.</summary>
    public EvaluationOutcome Outcome { get; init; }
    /// <summary>Gets the explanation, not an inferred exploitability claim.</summary>
    public required string Reason { get; init; }
    /// <summary>Gets equivalent vulnerability identifiers from the evaluated source.</summary>
    public IReadOnlyList<EntryIdentifier> Identifiers { get; init; } = [];
    /// <summary>Gets related non-equivalent security identifiers.</summary>
    public IReadOnlyList<EntryIdentifier> RelatedEntries { get; init; } = [];
    /// <summary>Gets the original dependency or source evidence.</summary>
    public IReadOnlyList<string> Evidence { get; init; } = [];
}

/// <summary>Compiles available applicability constraints; taxonomies and KEV remain facts.</summary>
public static class SecurityRuleCompiler
{
    /// <summary>Creates package rules without turning unstructured narrative into code checks.</summary>
    /// <param name="entry">The normalized source contribution.</param>
    /// <returns>Source-specific applicability rules.</returns>
    public static IReadOnlyList<SecurityRule> Compile(SecurityEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.Kind != EntryKind.Vulnerability)
            return [];
        if (entry.Applicability is { } applicability)
        {
            var hash = SecurityDocumentReader.Hash(SecurityDocumentReader.Canonicalize(applicability));
            return [new SecurityRule
            {
                RuleId = entry.SourceId + ":" + entry.SourceEntryId + ":environment:" + hash,
                SourceId = entry.SourceId, SourceEntryId = entry.SourceEntryId,
                Identifiers = entry.Aliases, RelatedEntries = entry.RelatedEntries,
                Kind = SecurityRuleKind.ProductEnvironment, Evaluator = "native-applicability-compiler-required",
                NativePredicate = applicability, Withdrawn = entry.WithdrawnAt.HasValue || entry.IsDeleted
            }];
        }
        return entry.AffectedProducts.Select(product =>
        {
            var predicate = JsonSerializer.SerializeToElement(product);
            var hash = SecurityDocumentReader.Hash(SecurityDocumentReader.Canonicalize(predicate));
            return new SecurityRule
            {
                RuleId = entry.SourceId + ":" + entry.SourceEntryId + ":" + hash,
                SourceId = entry.SourceId,
                SourceEntryId = entry.SourceEntryId,
                Product = product,
                Identifiers = entry.Aliases,
                RelatedEntries = entry.RelatedEntries,
                Kind = product.Cpe is null ? SecurityRuleKind.Dependency : SecurityRuleKind.ProductEnvironment,
                Evaluator = product.Cpe is null ? "nuget-version-v1" : "cpe-environment-unsupported",
                Withdrawn = entry.WithdrawnAt.HasValue || entry.IsDeleted,
                NativePredicate = entry.Applicability ?? predicate
            };
        }).DistinctBy(rule => rule.RuleId).ToArray();
    }
}

/// <summary>Evaluates NuGet applicability; unsupported ecosystems and syntax are never treated as safe.</summary>
public static class DependencyRuleEvaluator
{
    /// <summary>Evaluates a package against one source-specific constraint.</summary>
    /// <param name="rule">The compiled rule.</param>
    /// <param name="component">The inventory component.</param>
    /// <returns>An outcome with reproducible component evidence.</returns>
    public static SecurityFinding Evaluate(SecurityRule rule, BomComponent component)
    {
        var id = component.Reference ?? component.Purl ?? component.Name;
        SecurityFinding Result(EvaluationOutcome outcome, string reason) => new()
        { RuleId = rule.RuleId, ComponentId = id, Outcome = outcome, Reason = reason, Identifiers = rule.Identifiers, RelatedEntries = rule.RelatedEntries, Evidence = [component.Name, component.Version ?? "unknown"] };
        if (rule.Evaluator != "nuget-version-v1")
            return Result(EvaluationOutcome.Unsupported, "The requested evaluator is not installed.");
        if (rule.Withdrawn)
            return Result(EvaluationOutcome.Unknown, "This source withdrew the advisory; consult remaining sources.");
        if (rule.Product is not { } product)
            return Result(EvaluationOutcome.Unsupported, "No dependency predicate is available.");
        if (product.Cpe is not null)
            return Result(EvaluationOutcome.Unsupported, "CPE applicability requires the complete environment tree.");
        if (!string.Equals(product.Ecosystem, "NUGET", StringComparison.OrdinalIgnoreCase))
            return Result(EvaluationOutcome.Unsupported, "The ecosystem has no installed version evaluator.");
        if (string.IsNullOrWhiteSpace(product.Name) || string.IsNullOrWhiteSpace(component.Name))
            return Result(EvaluationOutcome.Unknown, "Package identity is incomplete.");
        if (!string.Equals(product.Name, component.Name, StringComparison.OrdinalIgnoreCase))
            return Result(EvaluationOutcome.NoMatch, "Different NuGet package.");
        if (component.Purl is null || !component.Purl.StartsWith("pkg:nuget/", StringComparison.OrdinalIgnoreCase))
            return Result(EvaluationOutcome.Unknown, "The inventory does not establish the NuGet ecosystem.");
        var purlIdentity = component.Purl["pkg:nuget/".Length..].Split('?', '#')[0].Split('@');
        if (!string.Equals(Uri.UnescapeDataString(purlIdentity[0]), component.Name, StringComparison.OrdinalIgnoreCase))
            return Result(EvaluationOutcome.Unknown, "Package name and purl disagree.");
        if (!NuGetVersion.TryParse(component.Version, out var version))
            return Result(EvaluationOutcome.Unknown, "The installed version is missing or invalid.");
        if (purlIdentity.Length > 1 && (!NuGetVersion.TryParse(purlIdentity[1], out var purlVersion)
            || !VersionComparer.VersionRelease.Equals(version, purlVersion)))
        {
            return Result(EvaluationOutcome.Unknown, "Package version and purl disagree.");
        }

        if (product.PackageUrl is not null && !product.PackageUrl.StartsWith("pkg:nuget/", StringComparison.OrdinalIgnoreCase))
            return Result(EvaluationOutcome.Unknown, "The source package URL disagrees with its ecosystem.");
        if (product.PackageUrl is not null && !string.Equals(Uri.UnescapeDataString(product.PackageUrl["pkg:nuget/".Length..].Split('?', '#', '@')[0]),
            product.Name, StringComparison.OrdinalIgnoreCase))
        {
            return Result(EvaluationOutcome.Unknown, "The source package name and package URL disagree.");
        }

        if (product.KnownAffectedVersions.Any(value => !NuGetVersion.TryParse(value, out _)))
            return Result(EvaluationOutcome.Unsupported, "An explicit affected version cannot be interpreted as NuGet.");
        if (product.KnownAffectedVersions.Any(value => NuGetVersion.TryParse(value, out var known) && VersionComparer.VersionRelease.Equals(version, known)))
            return Result(EvaluationOutcome.Match, "The source explicitly lists this affected version.");
        var matches = false;
        var evaluated = false;
        foreach (var range in product.VersionRanges)
        {
            if (range.Type != "ECOSYSTEM")
                return Result(EvaluationOutcome.Unsupported, "This range requires strict SemVer ordering or Git ancestry, not NuGet ordering.");
            NuGetVersion? start = null;
            var open = false;
            foreach (var boundary in range.Events)
            {
                if (boundary.Type == "introduced")
                {
                    if (open)
                        return Result(EvaluationOutcome.Unsupported, "Overlapping source range events.");
                    if (boundary.Version != "0" && !NuGetVersion.TryParse(boundary.Version, out start))
                        return Result(EvaluationOutcome.Unsupported, "Invalid introduction boundary.");
                    if (boundary.Version == "0")
                        start = null;
                    open = true;
                }
                else if (boundary.Type is "fixed" or "last_affected" or "limit")
                {
                    if (!open || !NuGetVersion.TryParse(boundary.Version, out var end))
                        return Result(EvaluationOutcome.Unsupported, "Invalid range event ordering or boundary.");
                    if (start is not null && VersionComparer.VersionRelease.Compare(start, end) > 0)
                        return Result(EvaluationOutcome.Unsupported, "Range boundaries are reversed.");
                    var lower = start is null || VersionComparer.VersionRelease.Compare(version, start) >= 0;
                    var upper = VersionComparer.VersionRelease.Compare(version, end);
                    matches |= lower && (boundary.Type == "last_affected" ? upper <= 0 : upper < 0);
                    evaluated = true;
                    open = false;
                }
                else
                {
                    return Result(EvaluationOutcome.Unsupported, "Unknown range event.");
                }
            }
            if (open)
            { matches |= start is null || VersionComparer.VersionRelease.Compare(version, start) >= 0; evaluated = true; }
        }
        if (evaluated)
            return Result(matches ? EvaluationOutcome.Match : EvaluationOutcome.NoMatch, "Evaluated source-specific NuGet intervals.");
        if (product.KnownAffectedVersions.Count > 0)
            return Result(EvaluationOutcome.NoMatch, "Version not in the explicit affected list.");
        if (!string.IsNullOrWhiteSpace(product.AffectedVersions))
        {
            var expression = product.AffectedVersions;
            if (expression.Contains(',') || expression.StartsWith('<') || expression.StartsWith('>') || expression.StartsWith('='))
            {
                var conditions = expression.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var result = true;
                foreach (var condition in conditions)
                {
                    var prefix = condition.StartsWith(">=", StringComparison.Ordinal) || condition.StartsWith("<=", StringComparison.Ordinal) ? condition[..2] : condition[..1];
                    if (prefix is not (">=" or "<=" or ">" or "<" or "=") || !NuGetVersion.TryParse(condition[prefix.Length..].Trim(), out var limit))
                        return Result(EvaluationOutcome.Unsupported, "Unsupported advisory range grammar.");
                    var comparison = VersionComparer.VersionRelease.Compare(version, limit);
                    result &= prefix switch { ">=" => comparison >= 0, "<=" => comparison <= 0, ">" => comparison > 0, "<" => comparison < 0, _ => comparison == 0 };
                }
                return Result(result ? EvaluationOutcome.Match : EvaluationOutcome.NoMatch, "Evaluated advisory comparator conjunction.");
            }
            if (NuGet.Versioning.VersionRange.TryParse(expression, out var range))
                return Result(range.Satisfies(version) ? EvaluationOutcome.Match : EvaluationOutcome.NoMatch, "Evaluated NuGet range.");
        }
        return Result(EvaluationOutcome.Unsupported, "No supported affected-version predicate.");
    }
}
