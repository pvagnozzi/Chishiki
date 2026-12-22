---
title: Verified testing setup
description: Test discovery, task runners and platform constraints.
---

## Framework and organization

Tests live under domain-specific projects in `tests`.
Inspected test manifests reference NUnit, NUnit3TestAdapter and
Microsoft.NET.Test.Sdk; selected projects also reference NSubstitute and
coverlet.collector. Existing test methods do not uniformly follow the naming
pattern in repository guidance.

## Execution

**Test: Chishiki Full Suite** runs `dotnet test Chishiki.slnx`.
**Test: With Coverage** adds the XPlat collector and a `TestResults` directory.
C# Dev Kit provides per-test execution/debugging after restore/build.

## Integration and hardware

The MCP test manifest references ASP.NET Core's test host package.
The AppHost test project has an Aspire testing dependency available centrally.
[TODO] Verify which individual tests start real services before running them in
CI or a constrained environment.

Windows serial, hardware and native OpenCV tests need their supported runtime
and devices; enabling Windows targeting on Linux is not OS emulation.
Mobile tests outside the solution require separate platform toolchains.

## Coverage and validation status

On 2026-11-22, a Windows solution rebuild without restore succeeded. The
targeted Daly and shared serial test projects passed; this does not establish
hardware compatibility or verify documentation for non-public members.

[TODO] No enforced solution-wide coverage threshold was established by this
focused inspection. The inspected GitHub workflows directory was empty.
The solution currently targets .NET 11. A local
`dotnet build .\Chishiki.slnx --no-restore` completed with zero warnings and
zero errors. A local `dotnet test .\Chishiki.slnx --no-restore` run passed
346 tests across 25 test assemblies with no failures. Platform-specific serial
projects without tests on the current host report no tests rather than a pass.

## Evidence

- `.vscode/tasks.json`.
- `tests/Chishiki.MCP.Host.Tests/Chishiki.MCP.Host.Tests.csproj`.
- `tests/Chishiki.Serial.Windows.Tests/Chishiki.Serial.Windows.Tests.csproj`.
- `tests/Chishiki.Core.Tests/CoreInfrastructureTests.cs`.
- `Directory.Packages.props`.
