---
title: VS Code development
description: Solution setup, Visual Studio shortcuts and the Linux Dev Container.
---

## Open the solution

Open `Chishiki.code-workspace` with **File: Open Workspace from File**, or open
the repository root. Do not open only `src`: solution-wide package versions,
EditorConfig and VS Code configuration live at the root.

Install the workspace's recommended extensions. C# Dev Kit provides Solution
Explorer, project navigation, debugging and test discovery.
`dotnet.defaultSolution` selects `Chishiki.slnx`.

On the host, run `pwsh -File ./scripts/Initialize-VSCodeEnvironment.ps1` to
install missing recommended extensions and check the prerequisites. Use
`-CheckOnly` to inspect without installing extensions. The script reports missing
tools; it does not install system packages or change Kubernetes configuration.
Install [.NET SDK 11](https://dotnet.microsoft.com/download/dotnet/11.0),
[Docker](https://docs.docker.com/get-docker/),
[Aspire CLI](https://aspire.dev/get-started/install-cli/),
[kubectl](https://kubernetes.io/docs/tasks/tools/) and
[Helm](https://helm.sh/docs/intro/install/) as needed, and start Docker.
PowerShell 7 and the `code` command must be available on `PATH`.

The existing solution contains 75 project entries. All referenced project files
and project-to-project references within that solution existed during inspection.
It is not a guarantee that those projects compile.

The backend Web API, mobile serial projects/tests and a legacy duplicate project
are outside the current solution. The backend still references missing projects.
They remain visible in the file explorer; they were not silently added to a
solution that previously excluded them.

## Build, test and debug

Use **Tasks: Run Task** for restore, build, rebuild, clean, tests, coverage and
format verification. **Build: Chishiki Solution** is the default build task.
Coverage output goes to `TestResults`.

Use the **Testing** view to run/debug individual NUnit tests after successful
restore/build. The live test projects use NUnit, not the xUnit framework described
by some repository guidance.

Use **Run and Debug** to select:

| Profile | Purpose |
| --- | --- |
| Debug: MCP Host | Standalone MCP server, HTTP profile, port 5010. |
| Debug: Aspire AppHost | Orchestrated infrastructure, HTTP dashboard on 15264. |
| Debug: Aspire AppHost (Security Profile) | Existing opt-in scanner profile. |

Aspire AppHost profiles use the Aspire debugger and build through the Aspire CLI.
F5 starts the selected AppHost interactively, opens the Aspire Dashboard in the
external browser and attaches C# Dev Kit to runnable .NET resources. The MCP
standalone profile continues to use the `dotnet` debugger.
Run tasks stay attached to their terminals; stop them with Ctrl+C or
**Tasks: Terminate Task**. They do not rely on guessed readiness messages.

Do not run standalone MCP and Aspire concurrently on the same configured ports.
SeaweedFS uses host port 9000 and SonarQube uses host port 9001 in the optional
security profile.

## Visual Studio shortcuts

The official `ms-vscode.vs-keybindings` extension is recommended locally and
installed automatically by the Dev Container customization.
It was also installed in the local VS Code instance with user approval.

| Shortcut on Windows/Linux | Action |
| --- | --- |
| Ctrl+Shift+B | Build the solution. |
| F5 / Ctrl+F5 | Start with / without debugging. |
| Shift+F5 | Stop debugging. |
| Ctrl+Shift+F5 | Restart debugging. |
| F9 | Toggle breakpoint. |
| Ctrl+Shift+F9 | Remove all breakpoints. |
| F10 / F11 / Shift+F11 | Step over / into / out. |
| Ctrl+F10 | Run to cursor while debugging. |
| Ctrl+K, Ctrl+D | Format document. |
| Ctrl+R, Ctrl+R | Rename symbol. |

VS Code cannot apply workspace-local `keybindings.json`.
The official keymap supplies the supported mappings without replacing personal
keyboard settings. Commands without an equivalent retain VS Code behavior.
Vim is disabled for this workspace to avoid modal interception. If another
keymap or a personal binding overrides a shortcut, use **Preferences: Open
Keyboard Shortcuts** to inspect its source and disable the competing keymap
for this workspace.

## Dev Container

Start Docker Desktop in Linux-container mode and install Dev Containers on the
host. Run **Dev Containers: Reopen in Container** from the repository workspace.

The `mcr.microsoft.com/devcontainers/base:3-ubuntu24.04` image provides the
base development environment. The .NET feature explicitly installs SDK
11.0.100 to match the solution target framework.
The Docker-in-Docker feature
provides a separate nested daemon and persistent Docker data volumes.
VS Code runs as `vscode`; Docker-in-Docker requires a privileged outer container.
No host Docker socket, personal credentials or serial devices are mounted.

The Aspire feature installs its CLI and editor extension. The Kubernetes feature
installs kubectl 1.36 and Helm 3; it does not create a cluster or mount a host
kubeconfig. Configure cluster access explicitly inside the container, using a
reachable API endpoint and your approved authentication method. `localhost` in
the container refers to the container, not the host. Choose a kubectl version
compatible with your cluster; Kubernetes supports a one-minor-version skew.
Do not copy credentials into the repository.

The configuration requests 4 CPUs, 16 GB RAM and 40 GB storage. These are
development sizing hints, not a measured guarantee: Ollama model size and the
optional scanner topology can require substantially more resources.

Creation runs `dotnet --info`, not the full application or an unattended restore.
Run **Restore: Chishiki Solution**, then build or choose a debug profile.
This leaves restore diagnostics visible and does not hide pre-existing failures.
NuGet caches survive container restarts; recreating the container can require a
new restore. Nested Docker volumes are managed by the feature.

The **Ports** view forwards the dashboard, MCP and infrastructure HTTP ports.
Use the actual forwarded address if VS Code selects a different local port.
Database, Kafka broker, telemetry and resource-service ports are not
automatically forwarded to the host.
The HTTP AppHost profiles bind `localhost`, avoiding custom localhost DNS names
and certificate requirements in Linux. HTTPS profiles are unchanged.
HTTP is for local development only; dashboard authentication is not disabled.

## Platform and restore limits

`EnableWindowsTargeting=true` applies only inside the container, allowing Windows
target reference resolution. It does not emulate Windows APIs.
Serial/hardware tests and native OpenCV execution must use their supported OS
and hardware. The current OpenCV project references the Windows native runtime.
Android requires its workload/toolchain; iOS requires a supported macOS/Xcode
environment. The container does not install mobile workloads unnecessarily.

The root NuGet configuration keeps package source mappings but no longer depends
on Visual Studio's Windows-only offline package directory.
Vulnerability auditing explicitly uses nuget.org, avoiding audit requests to
the private feed without disabling NuGet Audit.
If a mapped private package is needed, authenticate through your organization's
approved credential provider. Never commit credentials or copy host tokens into
the container.

An earlier host inspection used .NET 10 and predates the solution's .NET 11
migration. Local development now requires the .NET 11 SDK/runtime; the Dev
Container pins SDK 11.0.100 independently of the host.
NuGet package versions are centrally managed in `Directory.Packages.props`.

## Verification outcome

The updated image built successfully and its .NET SDK, Aspire CLI, kubectl,
Helm and Docker CLI were checked. An earlier container configuration ran
`hello-world` on its nested Docker daemon; that result does not validate the
nested daemon in the updated image or application startup.

A whole-solution build with output redirected outside the repository reached
compilation but failed with 68 existing errors and 151 warnings before the audit
source adjustment. A subsequent MCP restore completed without audit warnings.
Examples include CS8795 errors in `Chishiki.Web.Server/Services/ModelModule.cs`.
The targeted MCP build also reported seven missing OpenAPI type/reference
errors in generated code, so MCP/Aspire application startup remains blocked.
Application source was not changed to fix unrelated compilation errors.
No application test-pass claim is made.

## Analysis and references

The repository analysis is split into [stack](codebase/STACK.md),
[structure](codebase/STRUCTURE.md), [architecture](codebase/ARCHITECTURE.md),
[conventions](codebase/CONVENTIONS.md), [integrations](codebase/INTEGRATIONS.md),
[testing](codebase/TESTING.md) and [concerns](codebase/CONCERNS.md).

Official documentation:

- [C# debugging](https://code.visualstudio.com/docs/csharp/debugger-settings).
- [VS Code keymaps](https://code.visualstudio.com/docs/configure/keybindings).
- [Visual Studio Keymap](https://marketplace.visualstudio.com/items?itemName=ms-vscode.vs-keybindings).
- [Dev Containers](https://code.visualstudio.com/docs/devcontainers/containers).
- [Aspire Dev Containers](https://aspire.dev/get-started/dev-containers/).
- [Kubernetes version skew policy](https://kubernetes.io/releases/version-skew-policy/).
- [NuGet Audit sources](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages#audit-sources).

### Evidence

- `Chishiki.slnx`, `.vscode/settings.json`, `.vscode/tasks.json`.
- `.vscode/launch.json`, `.vscode/extensions.json`, `Chishiki.code-workspace`.
- `.devcontainer/devcontainer.json`, `.devcontainer/Dockerfile`, `NuGet.Config`.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/Properties/launchSettings.json`.
- `src/backend/Chishiki.Backend.WebApi/Chishiki.Backend.WebApi.csproj`.
- `tests/Chishiki.Serial.Windows.Tests/Chishiki.Serial.Windows.Tests.csproj`.
