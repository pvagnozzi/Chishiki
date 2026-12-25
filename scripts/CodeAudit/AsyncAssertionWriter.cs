// -----------------------------------------------------------------------------
// File:        AsyncAssertionWriter.cs
// Author:      Piergiorgio Vagnozzi
// Description: Migrates directly discarded NUnit asynchronous assertions to awaited test operations.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

/// <summary>Repairs NUnit 5 assertions whose returned tasks were previously discarded.</summary>
internal static partial class AsyncAssertionWriter
{
    /// <summary>Awaits direct assertion statements and converts containing void tests to async Task.</summary>
    /// <param name="path">The test source file.</param>
    /// <returns>The number of repaired assertions.</returns>
    internal static int Repair(string path)
    {
        var original = File.ReadAllText(path);
        var root = CSharpSyntaxTree.ParseText(original).GetRoot();
        var changes = new List<TextChange>();
        var methods = new HashSet<MethodDeclarationSyntax>();
        foreach (var call in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (call.Expression is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "Assert" } } access ||
                access.Name.Identifier.Text is not ("ThrowsAsync" or "CatchAsync" or "DoesNotThrowAsync" or "ThatAsync")) continue;
            var method = call.FirstAncestorOrSelf<MethodDeclarationSyntax>();
            if (method is null || call.Ancestors().TakeWhile(node => node != method).Any(node => node is AnonymousFunctionExpressionSyntax)) continue;
            if (call.Parent is not ExpressionStatementSyntax && !(call.Parent is ArrowExpressionClauseSyntax && method.ReturnType.ToString() == "void")) continue;
            changes.Add(new(new TextSpan(call.SpanStart, 0), "await "));
            methods.Add(method);
        }
        foreach (var method in methods)
        {
            var isAsync = method.Modifiers.Any(SyntaxKind.AsyncKeyword);
            var returnType = method.ReturnType.ToString();
            if (returnType == "void") changes.Add(new(method.ReturnType.Span, isAsync ? "Task" : "async Task"));
            else if (!isAsync) changes.Add(new(new TextSpan(method.ReturnType.SpanStart, 0), "async "));
            if (!isAsync && returnType != "void")
            {
                foreach (var statement in method.DescendantNodes().OfType<ReturnStatementSyntax>().Where(statement =>
                    statement.Expression is not null && !statement.Ancestors().TakeWhile(node => node != method)
                        .Any(node => node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)))
                {
                    var replacement = returnType == "Task"
                        ? "{ await " + statement.Expression + "; return; }"
                        : "return await " + statement.Expression + ";";
                    changes.Add(new(statement.Span, replacement));
                }
            }
            if (!method.GetLeadingTrivia().ToFullString().Contains("<returns>", StringComparison.Ordinal))
            {
                var lineStart = original.LastIndexOf('\n', method.SpanStart) + 1;
                var indent = original[lineStart..method.SpanStart];
                changes.Add(new(new TextSpan(lineStart, 0), indent + "/// <returns>The asynchronous assertion operation.</returns>\n"));
            }
        }
        if (methods.Count == 0) return 0;
        var text = SourceText.From(original).WithChanges(changes).ToString();
        if (CSharpSyntaxTree.ParseText(text).GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
            throw new InvalidOperationException("Assertion migration produced invalid C# in " + path);
        text = ModifiedHeader().Replace(text, "${1}2026-12-12");
        File.WriteAllText(path, text);
        Console.WriteLine("AWAITED ASSERTIONS " + path + ": " + methods.Count + " tests");
        return methods.Count;
    }

    /// <summary>Matches the standard modification header without touching other source text.</summary>
    /// <returns>The generated header matcher.</returns>
    [GeneratedRegex(@"(?m)^(// Modified:\s*)[^\r\n]+")]
    private static partial Regex ModifiedHeader();
}
