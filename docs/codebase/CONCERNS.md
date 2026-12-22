---
title: Development concerns
description: Verified blockers and unresolved development-environment limits.
---

## Environment blockers

The observations below describe an earlier development-container investigation.
On 2026-11-22, a Windows solution rebuild without restore succeeded. Docker
and Snyk were not available in that environment, so this does not establish
container readiness or security-scan status.

The host exposed SDK 10.0.200, but CLI startup required
Microsoft.NETCore.App 10.0.4, which was not installed. Repairing the local
SDK/runtime is separate from repository editor settings.

The development container built and started, selected stable SDK 10.0.200 and
ran a nested `hello-world` container successfully. This does not prove that all
AppHost services are healthy.

The whole-solution build reached compilation and reported 68 existing errors,
including CS8795 in `Chishiki.Web.Server/Services/ModelModule.cs`.
Package versions and application source in the modified working tree were
preserved. [TODO] Resolve existing compilation errors as a separate task.
The targeted MCP build also failed with seven OpenAPI type/reference errors in
generated code. Working container infrastructure does not remove these
application compilation blockers.

The initial build also reported NU1900 when audit requests reached the private
package feed. Explicit nuget.org audit sources now keep vulnerability auditing
enabled without requiring private-feed authentication for audit data.
A subsequent targeted MCP restore succeeded without those audit warnings.

## Intent versus reality

- Guidance described xUnit, while inspected test projects use NUnit.
- Guidance referred to missing Pi skill files and removed UI project paths.
- `docs/README.md` described Exocortex rather than the root Chishiki intent.
- The backend Web API outside the solution references missing projects.
- The live AppHost SDK is 13.1.0, rather than the 9.x label in root documentation.

These discrepancies are recorded, not resolved through unrelated refactors.

## Runtime constraints

The existing security profile assigns port 9000 to MinIO and SonarQube.
Native OpenCV dependencies currently include the Windows runtime.
The Linux Dev Container does not provide serial hardware, GPU passthrough or
mobile development toolchains. Docker-in-Docker requires elevated privileges.

## Maintenance observations

The sampled recent Git history did not establish a repeated high-churn file:
reported paths each appeared once in the inspected 90-day window.
[TODO] Perform broader history/complexity analysis if refactoring becomes a
separate task. No vulnerability or performance audit was performed here.

## Intent decisions

The user approved Docker-in-Docker and local Visual Studio Keymap installation.
No further intent decision blocks this editor configuration.

## Evidence

- `README.md`, `docs/README.md`, `AGENTS.md`.
- `Chishiki.slnx`, `Directory.Packages.props`.
- `src/backend/Chishiki.Backend.WebApi/Chishiki.Backend.WebApi.csproj`.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/AppHost.cs`.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/Chishiki.Infrastructure.Aspire.AppHost.csproj`.
- `tests/Chishiki.MCP.Host.Tests/Chishiki.MCP.Host.Tests.csproj`.
- `.devcontainer/devcontainer.json`.
