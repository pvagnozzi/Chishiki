// -----------------------------------------------------------------------------
// File:        ModbusPduEncoder.cs
// Author:      Piergiorgio Vagnozzi
// Description: Builds Modbus PDU byte arrays for all supported function codes.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Protocol;

/// <summary>
/// Builds Modbus Protocol Data Unit (PDU) byte arrays for request function codes.
/// A PDU begins with a 1-byte function code followed by function-specific data.
/// The framing (slave address, CRC, or MBAP header) is added by the transport layer.
/// </summary>
public static class ModbusPduEncoder
{
    #region Read Operations (FC01–FC04)

    /// <summary>FC01: Read Coils request PDU (5 bytes).</summary>
    public static byte[] ReadCoils(ushort startAddress, ushort count)
    {
        ValidateCoilCount(count, 2000);
        return BuildReadPdu(ModbusFunctionCode.ReadCoils, startAddress, count);
    }

    /// <summary>FC02: Read Discrete Inputs request PDU (5 bytes).</summary>
    public static byte[] ReadDiscreteInputs(ushort startAddress, ushort count)
    {
        ValidateCoilCount(count, 2000);
        return BuildReadPdu(ModbusFunctionCode.ReadDiscreteInputs, startAddress, count);
    }

    /// <summary>FC03: Read Holding Registers request PDU (5 bytes).</summary>
    public static byte[] ReadHoldingRegisters(ushort startAddress, ushort count)
    {
        ValidateRegisterCount(count, 125);
        return BuildReadPdu(ModbusFunctionCode.ReadHoldingRegisters, startAddress, count);
    }

    /// <summary>FC04: Read Input Registers request PDU (5 bytes).</summary>
    public static byte[] ReadInputRegisters(ushort startAddress, ushort count)
    {
        ValidateRegisterCount(count, 125);
        return BuildReadPdu(ModbusFunctionCode.ReadInputRegisters, startAddress, count);
    }

    #endregion

    #region Write Single (FC05, FC06)

    /// <summary>FC05: Write Single Coil request PDU (5 bytes).</summary>
    /// <param name="coilAddress">Zero-based coil address.</param>
    /// <param name="value"><c>true</c> = ON (0xFF00); <c>false</c> = OFF (0x0000).</param>
    public static byte[] WriteSingleCoil(ushort coilAddress, bool value)
    {
        ushort coilValue = value ? (ushort)0xFF00 : (ushort)0x0000;
        return
        [
            (byte)ModbusFunctionCode.WriteSingleCoil,
            (byte)(coilAddress >> 8), (byte)(coilAddress & 0xFF),
            (byte)(coilValue >> 8), (byte)(coilValue & 0xFF),
        ];
    }

    /// <summary>FC06: Write Single Register request PDU (5 bytes).</summary>
    public static byte[] WriteSingleRegister(ushort registerAddress, ushort value) =>
    [
        (byte)ModbusFunctionCode.WriteSingleRegister,
        (byte)(registerAddress >> 8), (byte)(registerAddress & 0xFF),
        (byte)(value >> 8), (byte)(value & 0xFF),
    ];

    #endregion

    #region Write Multiple (FC15, FC16)

    /// <summary>FC15: Write Multiple Coils request PDU.</summary>
    public static byte[] WriteMultipleCoils(ushort startAddress, bool[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Length == 0 || values.Length > 1968)
        {
            throw new ArgumentOutOfRangeException(nameof(values), "FC15 supports 1–1968 coils.");
        }

        var byteCount = (byte)((values.Length + 7) / 8);
        var pdu = new byte[6 + byteCount];
        pdu[0] = (byte)ModbusFunctionCode.WriteMultipleCoils;
        pdu[1] = (byte)(startAddress >> 8);
        pdu[2] = (byte)(startAddress & 0xFF);
        pdu[3] = (byte)(values.Length >> 8);
        pdu[4] = (byte)(values.Length & 0xFF);
        pdu[5] = byteCount;

        for (var i = 0; i < values.Length; i++)
        {
            if (values[i])
            {
                pdu[6 + i / 8] |= (byte)(1 << (i % 8));
            }
        }

        return pdu;
    }

    /// <summary>FC16: Write Multiple Registers request PDU.</summary>
    public static byte[] WriteMultipleRegisters(ushort startAddress, ushort[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Length == 0 || values.Length > 123)
        {
            throw new ArgumentOutOfRangeException(nameof(values), "FC16 supports 1–123 registers.");
        }

        var byteCount = (byte)(values.Length * 2);
        var pdu = new byte[6 + byteCount];
        pdu[0] = (byte)ModbusFunctionCode.WriteMultipleRegisters;
        pdu[1] = (byte)(startAddress >> 8);
        pdu[2] = (byte)(startAddress & 0xFF);
        pdu[3] = (byte)(values.Length >> 8);
        pdu[4] = (byte)(values.Length & 0xFF);
        pdu[5] = byteCount;

        for (var i = 0; i < values.Length; i++)
        {
            pdu[6 + i * 2] = (byte)(values[i] >> 8);
            pdu[7 + i * 2] = (byte)(values[i] & 0xFF);
        }

        return pdu;
    }

    #endregion

    #region Advanced (FC22, FC23)

    /// <summary>FC22: Mask Write Register request PDU (7 bytes).</summary>
    public static byte[] MaskWriteRegister(ushort registerAddress, ushort andMask, ushort orMask) =>
    [
        (byte)ModbusFunctionCode.MaskWriteRegister,
        (byte)(registerAddress >> 8), (byte)(registerAddress & 0xFF),
        (byte)(andMask >> 8), (byte)(andMask & 0xFF),
        (byte)(orMask >> 8), (byte)(orMask & 0xFF),
    ];

    /// <summary>FC23: Read/Write Multiple Registers request PDU.</summary>
    public static byte[] ReadWriteMultipleRegisters(
        ushort readStartAddress,
        ushort readCount,
        ushort writeStartAddress,
        ushort[] writeValues)
    {
        ArgumentNullException.ThrowIfNull(writeValues);
        ValidateRegisterCount(readCount, 125);
        if (writeValues.Length == 0 || writeValues.Length > 121)
        {
            throw new ArgumentOutOfRangeException(nameof(writeValues), "FC23 supports 1–121 write registers.");
        }

        var byteCount = (byte)(writeValues.Length * 2);
        var pdu = new byte[10 + byteCount];
        pdu[0] = (byte)ModbusFunctionCode.ReadWriteMultipleRegisters;
        pdu[1] = (byte)(readStartAddress >> 8);
        pdu[2] = (byte)(readStartAddress & 0xFF);
        pdu[3] = (byte)(readCount >> 8);
        pdu[4] = (byte)(readCount & 0xFF);
        pdu[5] = (byte)(writeStartAddress >> 8);
        pdu[6] = (byte)(writeStartAddress & 0xFF);
        pdu[7] = (byte)(writeValues.Length >> 8);
        pdu[8] = (byte)(writeValues.Length & 0xFF);
        pdu[9] = byteCount;

        for (var i = 0; i < writeValues.Length; i++)
        {
            pdu[10 + i * 2] = (byte)(writeValues[i] >> 8);
            pdu[11 + i * 2] = (byte)(writeValues[i] & 0xFF);
        }

        return pdu;
    }

    #endregion

    #region Private Helpers

    /// <summary>Performs the build read pdu operation using the supplied arguments.</summary>
    /// <param name="fc">The fc argument.</param>
    /// <param name="startAddress">The start address argument.</param>
    /// <param name="count">The count argument.</param>
    /// <returns>The operation result as byte[].</returns>
    private static byte[] BuildReadPdu(ModbusFunctionCode fc, ushort startAddress, ushort count) =>
    [
        (byte)fc,
        (byte)(startAddress >> 8), (byte)(startAddress & 0xFF),
        (byte)(count >> 8), (byte)(count & 0xFF),
    ];

    /// <summary>Performs the validate coil count operation using the supplied arguments.</summary>
    /// <param name="count">The count argument.</param>
    /// <param name="max">The max argument.</param>
    private static void ValidateCoilCount(ushort count, ushort max)
    {
        if (count == 0 || count > max)
        {
            throw new ArgumentOutOfRangeException(nameof(count), $"Count must be between 1 and {max}.");
        }
    }

    /// <summary>Performs the validate register count operation using the supplied arguments.</summary>
    /// <param name="count">The count argument.</param>
    /// <param name="max">The max argument.</param>
    private static void ValidateRegisterCount(ushort count, ushort max)
    {
        if (count == 0 || count > max)
        {
            throw new ArgumentOutOfRangeException(nameof(count), $"Count must be between 1 and {max}.");
        }
    }

    #endregion
}
