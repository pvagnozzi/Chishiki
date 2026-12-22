---
title: Repository conventions
description: Source and editor conventions relevant to development setup.
---

## Naming and formatting

Project and C# filenames use PascalCase names in the inspected tree.
EditorConfig specifies UTF-8, LF, final newlines and a 120-character limit.
C# uses four-space indentation; JSON and XML project/configuration files use
two spaces. File-scoped namespaces and primary constructors are preferred.
System directives are sorted first.

## Documentation and logging

Repository C# guidance mandates a standard copyright/file header, English XML
documentation and meaningful modification dates.
MCP startup uses `[LoggerMessage]` source-generated methods.
This is a convention, not a claim that every existing file complies.

## Error handling and asynchronous code

The MCP entry point logs fatal startup/runtime exceptions and rethrows them.
Shared-library guidance requires forwarding cancellation and
`ConfigureAwait(false)` for asynchronous library code.
[TODO] Verify domain-specific error contracts when modifying each feature.

## Editor behavior

The workspace retains existing instruction settings, enables Roslyn
solution-wide diagnostics and uses the C# formatter for C# files.
Build outputs are excluded from file watching and search.
Visual Studio shortcuts come from the official keymap, not a nonfunctional
workspace-local keybindings file.

## Evidence

- `.editorconfig`, `.vscode/settings.json`, `.vscode/extensions.json`.
- `.github/instructions/chishiki-conventions.instructions.md`.
- `src/mcp/Chishiki.MCP.Host/Program.cs`.
- `tests/Chishiki.Core.Tests/CoreInfrastructureTests.cs`.
