// -----------------------------------------------------------------------------
// File:        Program.cs
// Author:      Piergiorgio Vagnozzi
// Description: Inventories C# documentation gaps and exact repeated method bodies.
// Created:     2026-12-12
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
// Accept the repository root explicitly when running from another directory.
var root = Path.GetFullPath(args.Length == 0 ? Environment.CurrentDirectory : args[0]);
if (args.Contains("--disposable-inheritance", StringComparer.Ordinal))
{
 Environment.ExitCode = DisposableAudit.Run(root);
 return;
}
var missing = new List<string>();
var headerProblems = new List<string>();
string[] headerFields = ["// File:", "// Author:", "// Description:", "// Created:", "// Modified:", "// Copyright (c)", "// Licensed under the MIT License."];
var bodies = new Dictionary<string,List<string>>();
int files=0, members=0;
string[] sourceDirectories = ["src", "tests"];
foreach(var path in sourceDirectories.SelectMany(dir=>Directory.EnumerateFiles(Path.Combine(root,dir),"*.cs",SearchOption.AllDirectories)).Where(p=>!p.Split(Path.DirectorySeparatorChar).Any(x=>x is "bin" or "obj"))) {
 files++;
 if (args.Contains("--await-assertions", StringComparer.Ordinal) && Path.GetRelativePath(root, path).StartsWith("tests", StringComparison.Ordinal)) AsyncAssertionWriter.Repair(path);
 if (args.Contains("--document", StringComparer.Ordinal)) DocumentationWriter.Document(path);
 var source = File.ReadAllText(path);
 var header = source[..Math.Min(2000, source.Length)];
 foreach (var field in headerFields.Where(field => !header.Contains(field, StringComparison.Ordinal)))
  headerProblems.Add(Path.GetRelativePath(root, path).Replace('\\', '/') + ": missing " + field);
 var fileHeader = header.Split('\n').FirstOrDefault(line => line.StartsWith("// File:", StringComparison.Ordinal));
 if (fileHeader is not null && fileHeader[8..].Trim() != Path.GetFileName(path))
  headerProblems.Add(Path.GetRelativePath(root, path).Replace('\\', '/') + ": incorrect File header");
 var tree=CSharpSyntaxTree.ParseText(source,new CSharpParseOptions(documentationMode:DocumentationMode.Parse));
 foreach(var node in tree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>().Where(n=>n is BaseTypeDeclarationSyntax or BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or FieldDeclarationSyntax or EventFieldDeclarationSyntax or DelegateDeclarationSyntax or EnumMemberDeclarationSyntax)) {
  members++;
  var loc=Path.GetRelativePath(root,path).Replace('\\','/')+":"+(tree.GetLineSpan(node.Span).StartLinePosition.Line+1);
  if(!node.GetLeadingTrivia().Any(t=>t.HasStructure && t.GetStructure() is DocumentationCommentTriviaSyntax)) missing.Add(loc+" "+node.Kind()+" "+node.ToString().Split('\n')[0].Trim());
  // Exact token matching finds safe extraction candidates, not semantic near-duplicates.
  if(node is MethodDeclarationSyntax method && method.Body is not null && method.Body.Statements.Count>=4) {
   var body=string.Join(" ",method.Body.DescendantTokens().Select(t=>t.Text));
   if(!bodies.TryGetValue(body,out var list)) bodies[body]=list=new();
   list.Add(loc+" "+method.Identifier.Text);
  }
 }
}
Console.WriteLine($"Files: {files}; declarations: {members}; missing XML documentation: {missing.Count}");
Console.WriteLine("HEADER PROBLEMS: " + headerProblems.Count);
foreach (var item in headerProblems) Console.WriteLine(item);
Console.WriteLine("MISSING DOCUMENTATION");
foreach(var item in missing)Console.WriteLine(item);
Console.WriteLine("DUPLICATED METHOD BODIES (4+ statements)");
foreach(var group in bodies.Values.Where(v=>v.Count>1))Console.WriteLine(string.Join(" | ",group));
