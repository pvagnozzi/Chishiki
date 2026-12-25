// -----------------------------------------------------------------------------
// File:        SecurityDocumentReader.cs
// Author:      Piergiorgio Vagnozzi
// Description: Reads bounded security documents and produces deterministic JSON content hashes.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using YamlDotNet.Serialization;

namespace Chishiki.Security.Formats;

/// <summary>Reads supported interchange formats; this is not full certification against all standard schemas.</summary>
public static class SecurityDocumentReader
{
    /// <summary>Gets shared case-sensitive JSON interchange options.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    /// <summary>Creates immutable interchange options to keep fingerprints stable across callers.</summary>
    /// <returns>The shared read-only JSON configuration.</returns>
    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, MaxDepth = 64 };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }

    /// <summary>Reads and minimally validates a typed JSON document.</summary>
    /// <typeparam name="T">The supported interchange document type.</typeparam>
    /// <param name="json">The UTF-8 JSON content.</param>
    /// <returns>An editable document retaining unmodeled fields.</returns>
    public static T Read<T>(ReadOnlyMemory<byte> json) where T : ExtensibleDocument
    {
        if (json.Length > 8 * 1024 * 1024)
            throw new InvalidDataException("The security document exceeds 8 MiB.");
        if (json.Length >= 3 && json.Span[0] == 0xEF && json.Span[1] == 0xBB && json.Span[2] == 0xBF)
            json = json[3..];
        using var tree = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 64 });
        ValidateKeys(tree.RootElement);
        var value = JsonSerializer.Deserialize<T>(json.Span, Options) ?? throw new JsonException("A document cannot be null.");
        switch (value)
        {
            case OsvDocument osv when string.IsNullOrWhiteSpace(osv.Id) || osv.Modified == default:
                throw new JsonException("OSV requires id and modified.");
            case OsvDocument osv:
                foreach (var affected in osv.Affected)
                {
                    foreach (var range in affected.Ranges)
                    {
                        if (range.Type is not ("SEMVER" or "ECOSYSTEM" or "GIT") || (range.Type == "GIT" && string.IsNullOrWhiteSpace(range.Repo)))
                            throw new JsonException("Invalid OSV range type or repository.");
                        foreach (var boundary in range.Events)
                        {
                            if (boundary.Count != 1 || boundary.Keys.Any(key => key is not ("introduced" or "fixed" or "last_affected" or "limit")))
                                throw new JsonException("OSV events require exactly one supported boundary.");
                        }
                    }
                }

                break;
            case CycloneDxDocument bom when bom.BomFormat != "CycloneDX" || !tree.RootElement.TryGetProperty("specVersion", out _):
                throw new JsonException("CycloneDX requires its format and specification version.");
            case SpdxDocument spdx when string.IsNullOrWhiteSpace(spdx.SpdxVersion) || string.IsNullOrWhiteSpace(spdx.DocumentNamespace):
                throw new JsonException("SPDX requires version and document namespace.");
            case SarifDocument sarif when sarif.Version != "2.1.0" || !tree.RootElement.TryGetProperty("runs", out _):
                throw new JsonException("Only SARIF 2.1.0 documents with runs are supported.");
            case CsafDocument csaf when csaf.Document is null || string.IsNullOrWhiteSpace(csaf.Document.CsafVersion):
                throw new JsonException("CSAF requires document metadata.");
            case OpenVexDocument vex:
                if (string.IsNullOrWhiteSpace(vex.Id) || string.IsNullOrWhiteSpace(vex.Author) || vex.Timestamp == default || vex.Context.ValueKind == JsonValueKind.Undefined)
                    throw new JsonException("OpenVEX requires identity, author and timestamp.");
                foreach (var statement in vex.Statements)
                {
                    if (statement.Status is not ("affected" or "not_affected" or "fixed" or "under_investigation") || statement.Products.Count == 0
                        || statement.Products.Any(product => string.IsNullOrWhiteSpace(product.Id))
                        || (string.IsNullOrWhiteSpace(statement.Vulnerability.Id) && string.IsNullOrWhiteSpace(statement.Vulnerability.Name)))
                    {
                        throw new JsonException("Invalid product-scoped VEX statement.");
                    }

                    if (statement.Status == "not_affected" && string.IsNullOrWhiteSpace(statement.Justification) && string.IsNullOrWhiteSpace(statement.ImpactStatement))
                        throw new JsonException("A not_affected assertion requires justification or an impact statement.");
                }
                break;
            case SigmaDocument sigma when string.IsNullOrWhiteSpace(sigma.Title) || sigma.LogSource.ValueKind != JsonValueKind.Object || sigma.Detection.ValueKind != JsonValueKind.Object:
                throw new JsonException("Sigma requires title, logsource and detection.");
            case NucleiDocument nuclei when string.IsNullOrWhiteSpace(nuclei.Id) || nuclei.Info.ValueKind != JsonValueKind.Object:
                throw new JsonException("Nuclei requires id and info.");
            case SemgrepDocument semgrep:
                if (!tree.RootElement.TryGetProperty("rules", out _) || semgrep.Rules.Any(rule => string.IsNullOrWhiteSpace(rule.Id) || rule.Languages.Count == 0)
                    || semgrep.Rules.Select(rule => rule.Id).Distinct(StringComparer.Ordinal).Count() != semgrep.Rules.Count)
                {
                    throw new JsonException("Semgrep requires unique rule IDs and languages.");
                }

                break;
        }
        return value;
    }

    /// <summary>Reads bounded Semgrep YAML while rejecting duplicate keys and excessive recursion.</summary>
    /// <param name="yaml">The native rule document.</param>
    /// <returns>An editable Semgrep rule pack.</returns>
    public static SemgrepDocument ReadSemgrepYaml(string yaml) => Read<SemgrepDocument>(YamlToJson(yaml));

    /// <summary>Converts bounded YAML objects to JSON without executing tags or rules.</summary>
    /// <param name="yaml">The YAML input.</param>
    /// <returns>UTF-8 JSON retaining native pattern operators.</returns>
    public static byte[] YamlToJson(string yaml)
    {
        ArgumentNullException.ThrowIfNull(yaml);
        if (Encoding.UTF8.GetByteCount(yaml) > 8 * 1024 * 1024)
            throw new InvalidDataException("The YAML exceeds 8 MiB.");
        var value = new DeserializerBuilder().WithDuplicateKeyChecking().WithMaximumRecursion(64)
            .WithAttemptingUnquotedStringTypeDeserialization().Build().Deserialize<object>(yaml);
        var budget = 100_000;
        var byteBudget = 8 * 1024 * 1024;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(ConvertYaml(value, ref budget, ref byteBudget), Options);
        return bytes.Length > 8 * 1024 * 1024 ? throw new InvalidDataException("Expanded YAML exceeds 8 MiB.") : bytes;
    }

    /// <summary>Reads bounded OVAL XML with external entities and DTDs disabled.</summary>
    /// <param name="xml">The XML input.</param>
    /// <returns>The original structured OVAL definitions document.</returns>
    public static XDocument ReadOval(string xml)
    {
        using var input = new StringReader(xml);
        using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8 * 1024 * 1024 });
        var document = XDocument.Load(reader);
        return document.Root?.Name.LocalName != "oval_definitions" ? throw new InvalidDataException("Expected OVAL definitions.") : document;
    }

    /// <summary>Serializes a typed security document without losing extension fields.</summary>
    /// <typeparam name="T">The document type.</typeparam>
    /// <param name="document">The edited document.</param>
    /// <returns>The serialized UTF-8 content.</returns>
    public static byte[] Write<T>(T document) => JsonSerializer.SerializeToUtf8Bytes(document, Options);

    /// <summary>Canonicalizes object key ordering while preserving ordered arrays and expression trees.</summary>
    /// <param name="value">The JSON value.</param>
    /// <returns>Deterministic JSON for content comparison.</returns>
    public static string Canonicalize(JsonElement value)
    {
        ValidateKeys(value);
        using var output = new MemoryStream();
        using (var writer = new Utf8JsonWriter(output))
            WriteCanonical(writer, value);
        return Encoding.UTF8.GetString(output.ToArray());
    }

    /// <summary>Computes an uppercase SHA-256 digest of exact UTF-8 content.</summary>
    /// <param name="content">The content to fingerprint.</param>
    /// <returns>The content digest.</returns>
    public static string Hash(string content) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    /// <summary>Rejects ambiguous duplicate JSON object properties recursively.</summary>
    private static void ValidateKeys(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in value.EnumerateObject())
            {
                if (!keys.Add(property.Name))
                    throw new JsonException("Duplicate JSON property.");
                ValidateKeys(property.Value);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
                ValidateKeys(item);
        }
    }

    /// <summary>Writes stable JSON without treating an ordered range/event array as a set.</summary>
    private static void WriteCanonical(Utf8JsonWriter writer, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            writer.WriteStartObject();
            foreach (var property in value.EnumerateObject().OrderBy(property => property.Name, StringComparer.Ordinal))
            { writer.WritePropertyName(property.Name); WriteCanonical(writer, property.Value); }
            writer.WriteEndObject();
        }
        else if (value.ValueKind == JsonValueKind.Array)
        { writer.WriteStartArray(); foreach (var item in value.EnumerateArray()) WriteCanonical(writer, item); writer.WriteEndArray(); }
        else if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number))
        {
            writer.WriteRawValue(number.ToString("G29", CultureInfo.InvariantCulture));
        }
        else
        {
            value.WriteTo(writer);
        }
    }

    /// <summary>Converts YAML collections with a strict expansion budget.</summary>
    private static object? ConvertYaml(object? value, ref int budget, ref int byteBudget, int depth = 0)
    {
        if (depth > 64)
            throw new InvalidDataException("YAML nesting budget exceeded.");
        if (--budget < 0)
            throw new InvalidDataException("YAML expansion budget exceeded.");
        if (value is string text)
        {
            byteBudget -= Encoding.UTF8.GetByteCount(text);
            return byteBudget < 0 ? throw new InvalidDataException("Expanded YAML byte budget exceeded.") : (object)text;
        }
        if (value is IDictionary<object, object> mapping)
        {
            var result = new Dictionary<string, object?>();
            foreach (var pair in mapping)
            {
                if (pair.Key is not string key)
                    throw new InvalidDataException("YAML object keys must be strings.");
                byteBudget -= Encoding.UTF8.GetByteCount(key);
                if (byteBudget < 0)
                    throw new InvalidDataException("Expanded YAML byte budget exceeded.");
                result.Add(key, ConvertYaml(pair.Value, ref budget, ref byteBudget, depth + 1));
            }
            return result;
        }
        if (value is IEnumerable<object> sequence)
        { var result = new List<object?>(); foreach (var item in sequence) result.Add(ConvertYaml(item, ref budget, ref byteBudget, depth + 1)); return result; }
        return value;
    }
}
