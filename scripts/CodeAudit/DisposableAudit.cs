// -----------------------------------------------------------------------------
// File:        DisposableAudit.cs
// Author:      Piergiorgio Vagnozzi
// Description: Audits disposable source types and their Core base-class ancestry.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>Checks disposable inheritance using Roslyn rather than declaration text alone.</summary>
internal static class DisposableAudit
{
    /// <summary>Audits source classes, including interface and indirect base-class inheritance.</summary>
    /// <param name="root">The repository root.</param>
    /// <returns>Zero when only compliant classes or required framework subclasses remain.</returns>
    internal static int Run(string root)
    {
        var paths = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj")).ToArray();
        var trees = paths.Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path)).ToList();
        trees.Add(CSharpSyntaxTree.ParseText("global using System; global using System.IO; global using System.Threading; global using System.Threading.Tasks; global using System.Collections.Generic; global using System.Linq;"));
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        var dependencies = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.dll", SearchOption.AllDirectories)
            .Where(path => path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)
                && !Path.GetFileName(path).StartsWith("Chishiki.", StringComparison.Ordinal));
        var references = platform.Concat(dependencies).GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .Select(group => MetadataReference.CreateFromFile(group.First()));
        var compilation = CSharpCompilation.Create("DisposableSourceAudit", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var problems = 0;
        var checkedTypes = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var tree in trees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                if (model.GetDeclaredSymbol(declaration) is not INamedTypeSymbol type || type.TypeKind != TypeKind.Class
                    || !checkedTypes.Add(type)) continue;
                var interfaces = type.AllInterfaces.Select(item => item.ToDisplayString()).ToArray();
                var sync = interfaces.Contains("System.IDisposable", StringComparer.Ordinal);
                var async = interfaces.Contains("System.IAsyncDisposable", StringComparer.Ordinal);
                if (!sync && !async) continue;
                var bases = new List<INamedTypeSymbol>();
                for (var current = type; current is not null; current = current.BaseType) bases.Add(current);
                var compliant = (!sync || bases.Any(item => item.ToDisplayString() == "Chishiki.Disposable"))
                    && (!async || bases.Any(item => item.ToDisplayString() == "Chishiki.AsyncDisposable"));
                var label = Path.GetRelativePath(root, tree.FilePath).Replace('\\', '/') + ": " + type.ToDisplayString();
                if (compliant) Console.WriteLine("CORE: " + label);
                else if (bases.Skip(1).Any(item => item.Name is "Stream" or "DbContext" or "BackgroundService"
                    or "HttpMessageHandler" or "SafeHandle")) Console.WriteLine("FRAMEWORK BASE REQUIRED: " + label);
                else { Console.WriteLine("NONCOMPLIANT: " + label); problems++; }
            }
        }
        Console.WriteLine($"Disposable inheritance violations: {problems}. Framework exceptions cannot use multiple class inheritance.");
        return problems == 0 ? 0 : 1;
    }
}
