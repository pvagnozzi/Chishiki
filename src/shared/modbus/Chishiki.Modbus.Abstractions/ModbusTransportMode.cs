// -----------------------------------------------------------------------------
// File:        ModbusTransportMode.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus transmission mode enumeration.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>Physical/framing mode used to transmit Modbus messages.</summary>
public enum ModbusTransportMode
{
    /// <summary>Modbus RTU: binary encoding with CRC-16, typically over RS-485/RS-232.</summary>
    Rtu,

    /// <summary>Modbus ASCII: ASCII encoding with LRC, typically over RS-232.</summary>
    Ascii,

    /// <summary>Modbus TCP: binary PDU wrapped in a 6-byte MBAP header over TCP/IP port 502.</summary>
    Tcp,
}
