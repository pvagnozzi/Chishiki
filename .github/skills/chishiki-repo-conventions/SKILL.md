---
name: chishiki-repo-conventions
description: Repository-specific Chishiki architecture, C# documentation, logging and verification rules. Use when making or reviewing changes in this repository.
---

# Chishiki Repository Conventions

Read root `AGENTS.md` first, then inspect the live repository tree and nearby code.

- Make minimal safe edits and preserve unrelated user changes.
- Treat architecture descriptions as guidance; confirm implementation and project paths in `Chishiki.slnx`.
- Shared libraries must not depend unnecessarily on runnable hosts.
- Preserve the standard C# file header and update `Modified:` on meaningful edits.
- Keep XML documentation complete and in English, documenting parameters, return values and thrown exceptions.
- Use `[LoggerMessage]` partial methods, PascalCase placeholders and an exception parameter last. Never call `logger.LogXxx(...)` directly.
- Follow `.editorconfig`; prefer file-scoped namespaces, primary constructors for DI, `System.Text.Json`, and cancellation-aware async I/O.
- Use regions only when they help navigation among distinct member groups.
- Keep MCP tools thin, discoverable via MCP attributes, with `snake_case` tool names and structured JSON results.
- Verify Orleans contracts and implementation locations against the current tree; delegate long-running I/O to workers.
- Run the smallest relevant test project; use `dotnet build Chishiki.slnx` and `dotnet test Chishiki.slnx` for solution-wide validation.
- Report blockers instead of masking them. Do not launch subagents without user authorization.

Related skills: `chishiki-rag-development`, `chishiki-orleans-grains`, `chishiki-mcp-tools`, `chishiki-aspire-host`.
