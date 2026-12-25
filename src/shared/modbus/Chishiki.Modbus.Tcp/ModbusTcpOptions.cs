// -----------------------------------------------------------------------------
// File:        ModbusTcpOptions.cs
// Author:      Piergiorgio Vagnozzi
// Description: TCP-specific options for Modbus TCP transport.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Tcp;

/// <summary>Configuration options specific to the Modbus TCP transport.</summary>
public sealed class ModbusTcpOptions
{
    /// <summary>Gets the TCP hostname or IP address of the Modbus TCP server. Default: "localhost".</summary>
    public string Host { get; init; } = "localhost";

    /// <summary>Gets the TCP port number. Default: 502 (IANA-assigned Modbus port).</summary>
    public int Port { get; init; } = 502;

    /// <summary>Gets the TCP connect timeout. Default: 5 seconds.</summary>
    public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>Gets the receive timeout for complete MBAP-framed responses. Default: 1 second.</summary>
    public TimeSpan ReceiveTimeout { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>Gets the base <see cref="ModbusOptions"/> to apply to the master.</summary>
    public ModbusOptions MasterOptions { get; init; } = new();
}
