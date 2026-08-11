// -----------------------------------------------------------------------------
// File:        ModbusFunctionCode.cs
// Author:      Piergiorgio Vagnozzi
// Description: Standard Modbus function codes as defined in the Modbus specification.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>Standard Modbus function codes (Modbus spec §3).</summary>
public enum ModbusFunctionCode : byte
{
    /// <summary>Read Coils (FC01): read 1–2000 coil output states.</summary>
    ReadCoils = 0x01,

    /// <summary>Read Discrete Inputs (FC02): read 1–2000 discrete input states.</summary>
    ReadDiscreteInputs = 0x02,

    /// <summary>Read Holding Registers (FC03): read 1–125 holding register values.</summary>
    ReadHoldingRegisters = 0x03,

    /// <summary>Read Input Registers (FC04): read 1–125 input register values.</summary>
    ReadInputRegisters = 0x04,

    /// <summary>Write Single Coil (FC05): set a single coil output to ON or OFF.</summary>
    WriteSingleCoil = 0x05,

    /// <summary>Write Single Register (FC06): write a single 16-bit holding register.</summary>
    WriteSingleRegister = 0x06,

    /// <summary>Read Exception Status (FC07): read 8 coil status bits (serial only).</summary>
    ReadExceptionStatus = 0x07,

    /// <summary>Diagnostics (FC08): serial-line diagnostic sub-functions.</summary>
    Diagnostics = 0x08,

    /// <summary>Write Multiple Coils (FC15): write 1–1968 coil outputs.</summary>
    WriteMultipleCoils = 0x0F,

    /// <summary>Write Multiple Registers (FC16): write 1–123 holding registers.</summary>
    WriteMultipleRegisters = 0x10,

    /// <summary>Report Server ID (FC17): returns device description and run indicator.</summary>
    ReportServerId = 0x11,

    /// <summary>Mask Write Register (FC22): bitwise AND/OR mask on a single register.</summary>
    MaskWriteRegister = 0x16,

    /// <summary>Read/Write Multiple Registers (FC23): combined read and write in a single transaction.</summary>
    ReadWriteMultipleRegisters = 0x17,

    /// <summary>Read FIFO Queue (FC24): read up to 31 words from a FIFO queue register.</summary>
    ReadFifoQueue = 0x18,

    /// <summary>Read File Record (FC20).</summary>
    ReadFileRecord = 0x14,

    /// <summary>Write File Record (FC21).</summary>
    WriteFileRecord = 0x15,

    /// <summary>Encapsulated Interface Transport (FC43): MEI (0x0E) sub-function for device identification.</summary>
    EncapsulatedInterfaceTransport = 0x2B,
}
