// -----------------------------------------------------------------------------
// File:        ModbusExceptionCode.cs
// Author:      Piergiorgio Vagnozzi
// Description: Modbus exception codes returned in error responses.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>Modbus exception codes (Modbus spec §7).</summary>
public enum ModbusExceptionCode : byte
{
    /// <summary>The function code is not supported by the slave.</summary>
    IllegalFunction = 0x01,

    /// <summary>The data address is out of range for the slave.</summary>
    IllegalDataAddress = 0x02,

    /// <summary>A value in the request data is not valid for the slave.</summary>
    IllegalDataValue = 0x03,

    /// <summary>An unrecoverable error occurred while the slave was attempting to perform the requested action.</summary>
    SlaveDeviceFailure = 0x04,

    /// <summary>The slave has accepted the request and is processing it — takes a long time.</summary>
    Acknowledge = 0x05,

    /// <summary>The slave is engaged in processing a long-duration command; the master should retry later.</summary>
    SlaveDeviceBusy = 0x06,

    /// <summary>The slave cannot perform the program function — negative acknowledge.</summary>
    NegativeAcknowledge = 0x07,

    /// <summary>The slave detected a parity error reading extended memory.</summary>
    MemoryParityError = 0x08,

    /// <summary>A gateway was unable to allocate an internal communication path.</summary>
    GatewayPathUnavailable = 0x0A,

    /// <summary>The gateway target device did not respond in time.</summary>
    GatewayTargetDeviceFailedToRespond = 0x0B,
}
