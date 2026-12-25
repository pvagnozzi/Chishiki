---
title: Verified stack
description: Runtime and dependency inventory for the VS Code setup.
---

## Runtime and language

The solution uses SDK-style C# projects targeting .NET 11; the Windows serial
projects target `net11.0-windows`. Mobile projects outside the solution target
Android/iOS. No root `global.json` was present at inspection.
C# 15 is stated in `.editorconfig`; check per-project language overrides before
introducing version-specific syntax.

## Frameworks and dependencies

NuGet central package management and transitive pinning are enabled.
`Directory.Packages.props` is the version inventory, not evidence that every
listed package is used by every project.

| Area | Evidence-backed components |
| --- | --- |
| Hosting | ASP.NET Core 11, Aspire AppHost SDK 17.0.0. |
| AI | Semantic Kernel, OllamaSharp, OpenAI-compatible connectors. |
| Actors | Orleans SDK, server and Redis integrations. |
| Data | EF Core, Npgsql, System.Text.Json and MessagePack references. |
| Streaming/storage | Confluent Kafka and MinIO package entries. |
| Vision | OpenCvSharp and a Windows native runtime package. |
| Tests | NUnit, NUnit3TestAdapter, NSubstitute, coverlet. |

## Development tooling

The CLI commands are `dotnet restore/build/test/format`.
VS Code uses C# Dev Kit and the Roslyn language server.
The Linux Dev Container uses the .NET 11 Noble image, the .NET 11.0.100 SDK
feature and Docker-in-Docker.
The development Dockerfile removes an unused Yarn apt source to avoid the
base image's observed package-signature failure during feature installation.

The development host has .NET SDK 11.0.100 installed.

## Evidence

- `Chishiki.slnx`.
- `Directory.Packages.props`, `Directory.Build.props`, `.editorconfig`.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/Chishiki.Infrastructure.Aspire.AppHost.csproj`.
- `src/shared/serial/Chishiki.Serial.Windows/Chishiki.Serial.Windows.csproj`.
- `.devcontainer/devcontainer.json`, `.devcontainer/Dockerfile`.
