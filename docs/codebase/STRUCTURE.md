---
title: Verified repository structure
description: Current project layout and development entry points.
---

## Layout

| Path | Observed role |
| --- | --- |
| `src/infrastructure/aspire` | AppHost and ServiceDefaults. |
| `src/mcp` | ASP.NET Core MCP host. |
| `src/agents/core` | Agent abstractions, ingestion and providers. |
| `src/agents/plugins` | Plugin SDK and code-analysis plugin. |
| `src/agents/ui` | No UI project found during inspection. |
| `src/backend` | Web API project outside the solution. |
| `src/shared` | AI, core, BMS, Modbus, serial, Orleans and vision libraries. |
| `src/iot/shared` | IoT backend and model projects. |
| `src/testsuite` | TestSuite.Core library. |
| `tests` | Domain-specific NUnit test projects. |
| `containers`, `scripts` | Existing container assets and operational tooling. |
| `.vscode`, `.devcontainer` | Shared editor and container configuration. |

## Entry points and key files

`Chishiki.slnx` contains 75 project entries. `Chishiki.code-workspace` opens one
root folder so inherited build/package settings and file paths stay coherent.
`AppHost.cs` orchestrates infrastructure; MCP `Program.cs` maps `/mcp`.

## Intent versus reality

Some guidance describes Blazor/Avalonia applications and a flatter agents tree.
Those UI projects were not present in the live tree inspected for this setup.
The backend and mobile projects remain visible but outside the existing solution.
Repo-local Pi skill paths referenced by guidance were absent.

## Evidence

- `Chishiki.slnx`, `Chishiki.code-workspace`.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/AppHost.cs`.
- `src/mcp/Chishiki.MCP.Host/Program.cs`.
- `src/backend/Chishiki.Backend.WebApi/Chishiki.Backend.WebApi.csproj`.
- `AGENTS.md`, `README.md`.
