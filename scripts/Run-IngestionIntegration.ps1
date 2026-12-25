# -----------------------------------------------------------------------------
# File:        Run-IngestionIntegration.ps1
# Author:      Piergiorgio Vagnozzi
# Description: Runs real S3-compatible and Kafka ingestion tests using disposable loopback-only containers.
# Created:     2026-12-12
# Modified:    2026-12-12
# -----------------------------------------------------------------------------
# Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
# Licensed under the MIT License. See LICENSE in the project root for license information.
# -----------------------------------------------------------------------------

[CmdletBinding()]
param()
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$prefix = 'chishiki-audit-' + [Guid]::NewGuid().ToString('N')
$created = [System.Collections.Generic.List[string]]::new()
$variables = @('CHISHIKI_TEST_S3', 'CHISHIKI_TEST_S3_ACCESS', 'CHISHIKI_TEST_S3_SECRET', 'CHISHIKI_TEST_KAFKA')
$previous = @{}
foreach ($name in $variables) { $previous[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }

# Reserve a candidate ephemeral port; container startup will fail safely if another process races us.
function Get-AvailablePort {
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try { return $listener.LocalEndpoint.Port } finally { $listener.Stop() }
}

try {
    & docker info --format '{{.ServerVersion}}'
    if ($LASTEXITCODE -ne 0) { throw 'A running Docker engine is required.' }
    $s3Port = Get-AvailablePort
    $kafkaPort = Get-AvailablePort
    while ($kafkaPort -eq $s3Port) { $kafkaPort = Get-AvailablePort }
    $access = 'audit-' + [Guid]::NewGuid().ToString('N')
    $secret = [Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N')
    $s3Name = $prefix + '-s3'
    & docker run -d --name $s3Name -p "127.0.0.1:${s3Port}:9000" -e "RUSTFS_ACCESS_KEY=$access" -e "RUSTFS_SECRET_KEY=$secret" -e 'RUSTFS_CONSOLE_ENABLE=false' 'rustfs/rustfs@sha256:69bd3c4d8d79b74723bfd68c9fbd9085155d4d4b44a5a136d87502f3075cc68c' /data
    if ($LASTEXITCODE -ne 0) { throw 'Failed to start the disposable S3 service.' }
    $created.Add($s3Name)
    $kafkaName = $prefix + '-kafka'
    & docker run -d --name $kafkaName -p "127.0.0.1:${kafkaPort}:29092" 'docker.redpanda.com/redpandadata/redpanda@sha256:5e6ef104f48f430c25b5ddf1e1bef83394086d51ad6e752b78d10a018f74833d' redpanda start --overprovisioned --smp 1 --memory 512M --reserve-memory 0M --node-id 0 --check=false --kafka-addr 0.0.0.0:29092 --advertise-kafka-addr "127.0.0.1:$kafkaPort"
    if ($LASTEXITCODE -ne 0) { throw 'Failed to start the disposable Kafka service.' }
    $created.Add($kafkaName)
    $deadline = [DateTimeOffset]::UtcNow.AddSeconds(90)
    do {
        try { $s3Ready = (Invoke-WebRequest "http://127.0.0.1:$s3Port/health" -TimeoutSec 2).StatusCode -eq 200 } catch { $s3Ready = $false }
        & docker exec $kafkaName rpk cluster health *> $null
        $kafkaReady = $LASTEXITCODE -eq 0
        if ($s3Ready -and $kafkaReady) { break }
        Start-Sleep -Seconds 1
    } while ([DateTimeOffset]::UtcNow -lt $deadline)
    if (-not ($s3Ready -and $kafkaReady)) { throw 'Timed out waiting for disposable test infrastructure.' }
    $env:CHISHIKI_TEST_S3 = "127.0.0.1:$s3Port"
    $env:CHISHIKI_TEST_S3_ACCESS = $access
    $env:CHISHIKI_TEST_S3_SECRET = $secret
    $env:CHISHIKI_TEST_KAFKA = "127.0.0.1:$kafkaPort"
    & dotnet test (Join-Path $root 'tests/Chishiki.Agent.Ingestion.Tests/Chishiki.Agent.Ingestion.Tests.csproj') --filter 'TestCategory=Integration'
    if ($LASTEXITCODE -ne 0) { throw 'Ingestion infrastructure tests failed.' }
}
finally {
    foreach ($name in $created) { & docker rm -f $name *> $null }
    foreach ($name in $variables) { [Environment]::SetEnvironmentVariable($name, $previous[$name], 'Process') }
}
