#Requires -Version 7.0
<#
.SYNOPSIS
    Installs recommended VS Code extensions and checks local prerequisites.
.PARAMETER CheckOnly
    Report missing extensions without installing them.
.EXAMPLE
    pwsh -File ./scripts/Initialize-VSCodeEnvironment.ps1
#>
[CmdletBinding()]
param(
    [switch] $CheckOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$recommendationsPath = Join-Path $repositoryRoot '.vscode/extensions.json'
$recommendations = (Get-Content -Raw -LiteralPath $recommendationsPath | ConvertFrom-Json).recommendations
$missing = [System.Collections.Generic.List[string]]::new()

foreach ($tool in @('code', 'git', 'dotnet', 'docker', 'aspire', 'kubectl', 'helm')) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        $missing.Add($tool)
        Write-Warning "$tool is not available on PATH."
    }
}

if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    $sdks = & dotnet --list-sdks
    if ($LASTEXITCODE -ne 0) {
        throw 'Unable to list installed .NET SDKs.'
    }
    if (-not ($sdks | Where-Object { $_ -match '^11\.\d+\.\d+' })) {
        $missing.Add('.NET SDK 11')
        Write-Warning 'Install the .NET 11 SDK and runtime.'
    }
}

if (Get-Command docker -ErrorAction SilentlyContinue) {
    $dockerOs = & docker info --format '{{.OSType}}' 2>$null
    if ($LASTEXITCODE -ne 0) {
        $missing.Add('running Docker daemon')
        Write-Warning 'Docker is installed, but its daemon is not available.'
    }
    elseif ($dockerOs -ne 'linux') {
        $missing.Add('Docker Linux containers')
        Write-Warning 'Switch Docker to Linux containers for the Dev Container and Aspire.'
    }
}

if (Get-Command code -ErrorAction SilentlyContinue) {
    $installedExtensions = & code --list-extensions
    if ($LASTEXITCODE -ne 0) {
        throw 'Unable to list VS Code extensions.'
    }

    foreach ($extension in $recommendations) {
        if ($installedExtensions -contains $extension) {
            Write-Host "Installed: $extension"
        }
        elseif ($CheckOnly) {
            $missing.Add("VS Code extension $extension")
            Write-Warning "Missing VS Code extension: $extension"
        }
        else {
            & code --install-extension $extension
            if ($LASTEXITCODE -ne 0) {
                throw "Failed to install VS Code extension: $extension"
            }
        }
    }
}

if ($missing.Count -gt 0) {
    Write-Error "Missing prerequisites: $($missing -join ', '). See docs/vscode-development.md."
}

Write-Host 'VS Code prerequisites are available.'
