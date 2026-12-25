// -----------------------------------------------------------------------------
// File:        SecurityAnalysisCoordinator.cs
// Author:      Piergiorgio Vagnozzi
// Description: Coordinates inventory applicability analysis and SARIF result export.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.Json;
using Chishiki.Security.Formats;

namespace Chishiki.Security.Analysis;

/// <summary>Retains evaluations and reproducible input snapshot identities.</summary>
/// <param name="InventoryHash">The canonical inventory digest.</param>
/// <param name="RuleSetHash">The canonical rule-pack digest.</param>
/// <param name="Evaluations">All evaluated predicates, including unsupported and uncertain cases.</param>
public sealed record SecurityAnalysisReport(string InventoryHash, string RuleSetHash, IReadOnlyList<SecurityFinding> Evaluations);

/// <summary>Coordinates typed dependency analysis without launching external tools or runtime probes.</summary>
public static class SecurityAnalysisCoordinator
{
    /// <summary>Indexes inventory names before evaluating source-specific package predicates.</summary>
    /// <param name="inventory">The inventory snapshot.</param>
    /// <param name="rules">The compiled source-specific rule pack.</param>
    /// <param name="inventoryComplete">Whether missing components can be excluded by this inventory.</param>
    /// <returns>Reproducible evaluations; applicability matches are not proof of exploitation.</returns>
    public static SecurityAnalysisReport Analyze(CycloneDxDocument inventory, IEnumerable<SecurityRule> rules, bool inventoryComplete = false)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(rules);
        var definitions = rules.OrderBy(rule => rule.RuleId, StringComparer.Ordinal).ToArray();
        var components = Flatten(inventory.Components).ToArray();
        var byName = components.ToLookup(component => component.Name, StringComparer.OrdinalIgnoreCase);
        var parentsByChild = inventory.Dependencies.SelectMany(edge => edge.DependsOn.Select(child => (Child: child, Parent: edge.Reference)))
            .ToLookup(edge => edge.Child, StringComparer.Ordinal);
        var findings = new List<SecurityFinding>();
        foreach (var rule in definitions)
        {
            if (rule.Kind != SecurityRuleKind.Dependency || rule.Product?.Name is not { Length: > 0 } name)
            {
                findings.Add(new()
                {
                    RuleId = rule.RuleId,
                    Identifiers = rule.Identifiers,
                    RelatedEntries = rule.RelatedEntries,
                    ComponentId = inventory.SerialNumber ?? "inventory",
                    Outcome = EvaluationOutcome.Unsupported,
                    Reason = "A specialized source, environment or native-engine evaluator is required."
                });
                continue;
            }
            var candidates = byName[name].ToArray();
            if (candidates.Length == 0)
            {
                findings.Add(new()
                {
                    RuleId = rule.RuleId,
                    Identifiers = rule.Identifiers,
                    RelatedEntries = rule.RelatedEntries,
                    ComponentId = inventory.SerialNumber ?? "inventory",
                    Outcome = inventoryComplete ? EvaluationOutcome.NoMatch : EvaluationOutcome.Unknown,
                    Reason = inventoryComplete ? "The complete inventory does not contain this package." : "The inventory may be incomplete."
                });
            }

            foreach (var component in candidates)
            {
                var finding = DependencyRuleEvaluator.Evaluate(rule, component);
                var reference = component.Reference ?? component.Purl;
                var parents = reference is null ? Enumerable.Empty<string>() : parentsByChild[reference].Select(edge => edge.Parent).Distinct(StringComparer.Ordinal);
                findings.Add(finding with { Evidence = finding.Evidence.Concat(parents.Select(parent => "dependency-parent:" + parent)).ToArray() });
            }
        }
        return new(SecurityDocumentReader.Hash(SecurityDocumentReader.Canonicalize(JsonSerializer.SerializeToElement(inventory, SecurityDocumentReader.Options))),
            SecurityDocumentReader.Hash(SecurityDocumentReader.Canonicalize(JsonSerializer.SerializeToElement(definitions))), findings);
    }

    /// <summary>Exports matching applicability findings and reports non-executable cases separately.</summary>
    /// <param name="report">The reproducible analysis report.</param>
    /// <returns>A SARIF 2.1.0 document retaining input hashes and uncertain evaluations.</returns>
    public static SarifDocument ToSarif(SecurityAnalysisReport report)
    {
        var run = new SarifRun
        {
            Tool = JsonSerializer.SerializeToElement(new
            {
                driver = new
                {
                    name = "Chishiki.Security.Analysis",
                    version = "1",
                    rules = report.Evaluations.Select(finding => finding.RuleId).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).Select(id => new { id }).ToArray()
                }
            }),
            Results = report.Evaluations.Where(finding => finding.Outcome == EvaluationOutcome.Match).Select(finding => new SarifResult
            {
                RuleId = finding.RuleId,
                Level = "warning",
                Message = JsonSerializer.SerializeToElement(new { text = finding.Reason }),
                Extensions = new() { ["properties"] = JsonSerializer.SerializeToElement(new { finding.ComponentId, finding.Identifiers, finding.RelatedEntries, finding.Evidence, report.InventoryHash, report.RuleSetHash }) }
            }).ToList(),
            Extensions = new()
            {
                ["properties"] = JsonSerializer.SerializeToElement(new
                {
                    report.InventoryHash,
                    report.RuleSetHash,
                    unsupported = report.Evaluations.Where(finding => finding.Outcome == EvaluationOutcome.Unsupported),
                    unknown = report.Evaluations.Where(finding => finding.Outcome == EvaluationOutcome.Unknown)
                })
            }
        };
        return new SarifDocument { Runs = [run] };
    }

    /// <summary>Flattens component nesting without allowing unbounded recursion.</summary>
    private static IEnumerable<BomComponent> Flatten(IEnumerable<BomComponent> components, int depth = 0)
    {
        if (depth > 64)
            throw new InvalidDataException("Inventory nesting exceeds 64 levels.");
        foreach (var component in components)
        { yield return component; foreach (var child in Flatten(component.Components, depth + 1)) yield return child; }
    }
}
