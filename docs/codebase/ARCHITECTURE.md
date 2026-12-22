---
title: Verified architecture
description: Hosting boundaries observed while configuring development tools.
---

## Hosting boundaries

The Aspire AppHost declares container resources and starts the MCP project.
Reusable libraries and host projects are separate solution entries.
The project reference graph within the solution resolves to existing files;
this check does not verify source-level dependency rules or compilation.

## Traced request flow

MCP startup registers ServiceDefaults, OpenAPI, HTTP MCP transport and
assembly-discovered tools/prompts. An HTTP request to `/mcp` reaches the MCP
endpoint mapped by the SDK. Development mode also maps OpenAPI and health
endpoints; ServiceDefaults maps metrics and configures telemetry.

[TODO] Trace a domain-specific tool through persistence before documenting an
end-to-end RAG or ingestion data flow. The editor/container task did not require
a comprehensive domain implementation audit.

## Configuration and initialization

AppHost infrastructure is code-defined with endpoint, volume and environment
configuration. `WaitFor` is used for several resource dependencies.
ServiceDefaults registers service discovery, resilience, health checks and
OpenTelemetry via hosting/DI extension methods.

## BMS boundaries and limitations

The BMS libraries separate shared contracts (`Chishiki.BMS.Abstractions`),
serial transport and master/slave lifecycle (`Chishiki.BMS.Common`), frame
codecs (`Chishiki.BMS.Protocol`), and protocol-specific adapters. Masters
depend on `IBmsTransport`; slave transports must also implement
`IBmsListenerTransport` to receive and send independently. The serial
transport collects a response until an inter-frame silence and applies a
response deadline. Protocol adapters, not the transport, validate frame
content.

The current Daly, JK and Pylontech implementations have known protocol and
firmware coverage gaps. Seplos uses a v2 ASCII framing implementation based on
public documentation, but has not been verified on hardware. Daly and Seplos
MOSFET and balancing controls currently throw `NotSupportedException`. Do not
rely on these adapters for battery control or safety monitoring without
independent validation against the exact device and firmware.

Daly UART reads use host address `0x40` and commands `0x90` (pack values),
`0x93` (MOSFETs and remaining capacity), `0x94` (measurement counts),
`0x95` (cell voltages) and `0x96` (temperatures), based on the
[Daly UART/485 protocol](https://docs.rs/crate/dalybms/latest/source/docs/Daly%20UART_485%20Communications%20Protocol%20V1.2.pdf).
The master requires the complete sequence in one transport response and checks
each frame and its index. It accepts both zero-based numbering described by the
document and one-based numbering seen in
[published device output](https://github.com/maland16/daly-bms-uart/blob/main/example-sketch/daly-bms-example/example-output.txt).
An inter-frame gap longer than the configured silence can truncate a response;
the master rejects that response rather than returning partial measurements.
Total capacity and cycle count are not derived from the documented fields and
remain at their model defaults; state of health is also not measured.
`DalyProtocol.ReadTemperature` now takes one encoded byte rather than two.

Custom slave transports previously implementing only `IBmsTransport` must
implement `IBmsListenerTransport`; otherwise `ListenAsync` throws
`NotSupportedException`. Masters and slaves dispose their transport when
disposed, so callers should not share a transport across independently owned
instances.

## Modbus data-store boundary

The Modbus slave accesses tables through `IModbusSlaveDataStore` and
`IModbusDataCollection<T>`. Multiple-coil and multiple-register requests are
validated and written through one `SetValues` call. The default array-backed
collection validates the complete range and holds one lock for the write,
preventing partial updates when a range is outside the store. A custom
collection must provide its own corresponding range and concurrency guarantees.
The single-transport slave and TCP slave network share
`ModbusSlave.ProcessRequest` for PDU validation and dispatch. TCP responses
echo the transaction identifier received on the connection. Single-coil writes
accept only `0xFF00` and `0x0000`; invalid values do not change the store.

## Development boundary

VS Code launches the existing AppHost or MCP project, rather than introducing
another orchestration system. Docker-in-Docker is development infrastructure
only. Application/domain source code was not refactored for editor support.

## Evidence

- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/AppHost.cs`.
- `src/mcp/Chishiki.MCP.Host/Program.cs`.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.ServiceDefaults/Extensions.cs`.
- `.vscode/launch.json`, `.devcontainer/devcontainer.json`.
