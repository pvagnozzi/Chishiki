// -----------------------------------------------------------------------------
// File:        DocumentationWriter.cs
// Author:      Piergiorgio Vagnozzi
// Description: Adds declaration-specific XML documentation without changing C# tokens.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Security;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

/// <summary>Provides a conservative declaration-documentation migration for existing source files.</summary>
internal static partial class DocumentationWriter
{
    /// <summary>Adds missing declaration comments and verifies that every executable token is unchanged.</summary>
    /// <param name="path">The source file to document.</param>
    /// <returns>The number of documented declarations.</returns>
    internal static int Document(string path)
    {
        var original = File.ReadAllText(path);
        var source = SourceText.From(original);
        var options = new CSharpParseOptions(documentationMode: DocumentationMode.Parse);
        var root = CSharpSyntaxTree.ParseText(source, options).GetRoot();
        var changes = new List<TextChange>();
        var newline = original.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        foreach (var node in root.DescendantNodes().OfType<MemberDeclarationSyntax>().Where(IsDeclaration))
        {
            if (node.GetLeadingTrivia().Any(trivia => trivia.GetStructure() is DocumentationCommentTriviaSyntax)) continue;
            var position = node.SpanStart;
            var prefix = source.ToString(TextSpan.FromBounds(source.Lines.GetLineFromPosition(position).Start, position));
            var indent = new string(' ', prefix.TakeWhile(char.IsWhiteSpace).Count());
            var lines = Describe(node);
            var text = (string.IsNullOrWhiteSpace(prefix) ? "" : newline + indent) +
                string.Join(newline + indent, lines.Select(line => "/// " + line)) + newline + indent;
            changes.Add(new(new TextSpan(position, 0), text));
        }
        if (changes.Count == 0) return 0;
        var updated = source.WithChanges(changes).ToString();
        updated = ModifiedHeader().Replace(updated, "// Modified:    2026-12-12", 1);
        var revised = CSharpSyntaxTree.ParseText(updated, options).GetRoot();
        if (!root.DescendantTokens().Select(token => (token.RawKind, token.Text))
            .SequenceEqual(revised.DescendantTokens().Select(token => (token.RawKind, token.Text))))
            throw new InvalidOperationException($"Documentation changed executable tokens in {path}.");
        File.WriteAllText(path, updated);
        return changes.Count;
    }

    /// <summary>Identifies declaration kinds included in the documentation inventory.</summary>
    /// <param name="node">The candidate syntax node.</param>
    /// <returns>Whether the node represents a documented declaration.</returns>
    internal static bool IsDeclaration(MemberDeclarationSyntax node) => node is BaseTypeDeclarationSyntax or
        BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or FieldDeclarationSyntax or
        EventFieldDeclarationSyntax or DelegateDeclarationSyntax or EnumMemberDeclarationSyntax;

    /// <summary>Describes a declaration using its type, parameters, attributes and existing behavioral test name.</summary>
    /// <param name="node">The undocumented declaration.</param>
    /// <returns>XML lines suitable for a declaration comment.</returns>
    private static List<string> Describe(MemberDeclarationSyntax node)
    {
        var name = node switch
        {
            BaseTypeDeclarationSyntax type => type.Identifier.Text,
            MethodDeclarationSyntax method => method.Identifier.Text,
            ConstructorDeclarationSyntax constructor => constructor.Identifier.Text,
            PropertyDeclarationSyntax property => property.Identifier.Text,
            FieldDeclarationSyntax field => string.Join(", ", field.Declaration.Variables.Select(variable => variable.Identifier.Text)),
            EventFieldDeclarationSyntax field => string.Join(", ", field.Declaration.Variables.Select(variable => variable.Identifier.Text)),
            EventDeclarationSyntax @event => @event.Identifier.Text,
            EnumMemberDeclarationSyntax member => member.Identifier.Text,
            DelegateDeclarationSyntax callback => callback.Identifier.Text,
            _ => node.Kind().ToString()
        };
        var words = Words(name);
        var summary = node switch
        {
            ConstructorDeclarationSyntax => $"Initializes a new {Escape(name)} instance with the supplied dependencies.",
            DestructorDeclarationSyntax => "Releases resources during finalization.",
            FieldDeclarationSyntax => $"Stores {Escape(words)} for this type's operations.",
            EventFieldDeclarationSyntax or EventDeclarationSyntax => $"Notifies subscribers when {Escape(words)} occurs.",
            PropertyDeclarationSyntax property => $"Gets{(property.AccessorList?.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration) || accessor.IsKind(SyntaxKind.InitAccessorDeclaration)) == true ? " or sets" : "")} {Escape(words)}.",
            EnumMemberDeclarationSyntax => $"Represents the {Escape(words)} value.",
            BaseTypeDeclarationSyntax => $"Defines the {Escape(words)} contract and implementation members.",
            DelegateDeclarationSyntax => $"Defines the callback signature for {Escape(words)}.",
            MethodDeclarationSyntax method when method.AttributeLists.ToString().Contains("Test", StringComparison.Ordinal) => $"Verifies the {Escape(words)} scenario.",
            MethodDeclarationSyntax method when method.AttributeLists.ToString().Contains("LoggerMessage", StringComparison.Ordinal) => $"Records the structured {Escape(words)} diagnostic.",
            MethodDeclarationSyntax method when method.Modifiers.Any(SyntaxKind.OverrideKeyword) => null,
            _ => $"Performs the {Escape(words)} operation using the supplied arguments."
        };
        var lines = new List<string> { summary is null ? "<inheritdoc />" : $"<summary>{summary}</summary>" };
        var parameters = node switch
        {
            BaseMethodDeclarationSyntax method => method.ParameterList.Parameters,
            DelegateDeclarationSyntax callback => callback.ParameterList.Parameters,
            IndexerDeclarationSyntax indexer => indexer.ParameterList.Parameters,
            TypeDeclarationSyntax type => type.ParameterList?.Parameters ?? default,
            _ => default
        };
        foreach (var parameter in parameters)
        {
            var description = parameter.Type?.ToString().EndsWith("CancellationToken", StringComparison.Ordinal) == true
                ? "Token observed to cancel the operation." : $"The {Escape(Words(parameter.Identifier.Text))} argument.";
            lines.Add($"<param name=\"{Escape(parameter.Identifier.Text.TrimStart('@'))}\">{description}</param>");
        }
        if (node is MethodDeclarationSyntax { ReturnType: var returnType } && returnType.ToString() != "void")
            lines.Add($"<returns>The operation result as {Escape(returnType.ToString())}.</returns>");
        return lines;
    }

    /// <summary>Converts identifiers and behavioral test names into readable words.</summary>
    /// <param name="identifier">The C# identifier.</param>
    /// <returns>The human-readable identifier.</returns>
    private static string Words(string identifier) => WordBoundary().Replace(identifier.TrimStart('_').Replace('_', ' '), "$1 $2").ToLowerInvariant();

    /// <summary>Escapes text for XML documentation.</summary>
    /// <param name="value">The declaration text.</param>
    /// <returns>The safe XML text.</returns>
    private static string Escape(string value) => SecurityElement.Escape(value) ?? "";

    /// <summary>Matches the standard modification header.</summary>
    [GeneratedRegex(@"// Modified:\s+\d{4}-\d{2}-\d{2}")]
    private static partial Regex ModifiedHeader();

    /// <summary>Finds word boundaries in a PascalCase or camelCase identifier.</summary>
    [GeneratedRegex(@"([a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}
