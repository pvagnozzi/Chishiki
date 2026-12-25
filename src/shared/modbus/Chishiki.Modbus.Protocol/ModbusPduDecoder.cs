// -----------------------------------------------------------------------------
// File:        ModbusPduDecoder.cs
// Author:      Piergiorgio Vagnozzi
// Description: Parses Modbus response PDUs into strongly-typed results.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;

namespace Chishiki.Modbus.Protocol;

/// <summary>
/// Parses Modbus response PDU bytes (after framing has been stripped by the transport)
/// and returns strongly-typed results. Validates the function code, byte count, and
/// raises <see cref="ModbusException"/> for exception responses.
/// </summary>
public static class ModbusPduDecoder
{
    /// <summary>Stores exception flag for this type's operations.</summary>
    private const byte ExceptionFlag = 0x80;

    #region Coil / Discrete Input Reads

    /// <summary>Parses an FC01 (Read Coils) or FC02 (Read Discrete Inputs) response PDU.</summary>
    /// <param name="response">Raw PDU bytes starting with the function code.</param>
    /// <param name="slaveAddress">Slave address for exception reporting.</param>
    /// <param name="requestedCount">Number of coils/inputs requested.</param>
    /// <returns>Boolean array of coil/input states.</returns>
    public static bool[] ParseReadCoilsOrInputs(
        ReadOnlySpan<byte> response,
        byte slaveAddress,
        ushort requestedCount)
    {
        CheckExceptionResponse(response, slaveAddress);
        ValidateMinLength(response, 2);

        var byteCount = response[1];
        ValidatePayloadLength(response, 2 + byteCount);

        var result = new bool[requestedCount];

        for (var i = 0; i < requestedCount; i++)
        {
            result[i] = (response[2 + (i / 8)] & (1 << (i % 8))) != 0;
        }

        return result;
    }

    #endregion

    #region Register Reads

    /// <summary>Parses an FC03/FC04 (Read Registers) or FC23 (part) response PDU.</summary>
    /// <param name="response">Raw PDU bytes starting with the function code.</param>
    /// <param name="slaveAddress">Slave address for exception reporting.</param>
    /// <param name="requestedCount">Number of registers requested.</param>
    /// <returns>Array of 16-bit register values in high-byte-first order.</returns>
    public static ushort[] ParseReadRegisters(
        ReadOnlySpan<byte> response,
        byte slaveAddress,
        ushort requestedCount)
    {
        CheckExceptionResponse(response, slaveAddress);
        ValidateMinLength(response, 2);

        var byteCount = response[1];
        ValidatePayloadLength(response, 2 + byteCount);

        if (byteCount != requestedCount * 2)
        {
            throw new ModbusException(
                $"Response byte count ({byteCount}) does not match expected count ({requestedCount * 2}).");
        }

        var result = new ushort[requestedCount];

        for (var i = 0; i < requestedCount; i++)
        {
            result[i] = (ushort)((response[2 + (i * 2)] << 8) | response[3 + (i * 2)]);
        }

        return result;
    }

    #endregion

    #region Write Echo Validation (FC05, FC06, FC15, FC16)

    /// <summary>Validates the echo response for FC05 (Write Single Coil).</summary>
    public static void ValidateWriteSingleCoilResponse(
        ReadOnlySpan<byte> response,
        byte slaveAddress,
        ushort expectedAddress,
        bool expectedValue)
    {
        CheckExceptionResponse(response, slaveAddress);
        ValidateMinLength(response, 5);

        var address = (ushort)((response[1] << 8) | response[2]);
        var value = (ushort)((response[3] << 8) | response[4]);
        var expected = expectedValue ? (ushort)0xFF00 : (ushort)0x0000;

        if (address != expectedAddress || value != expected)
        {
            throw new ModbusException("FC05 echo response does not match the request.");
        }
    }

    /// <summary>Validates the echo response for FC06 (Write Single Register).</summary>
    public static void ValidateWriteSingleRegisterResponse(
        ReadOnlySpan<byte> response,
        byte slaveAddress,
        ushort expectedAddress,
        ushort expectedValue)
    {
        CheckExceptionResponse(response, slaveAddress);
        ValidateMinLength(response, 5);

        var address = (ushort)((response[1] << 8) | response[2]);
        var value = (ushort)((response[3] << 8) | response[4]);

        if (address != expectedAddress || value != expectedValue)
        {
            throw new ModbusException("FC06 echo response does not match the request.");
        }
    }

    /// <summary>Validates the confirmation response for FC15 (Write Multiple Coils) or FC16 (Write Multiple Registers).</summary>
    public static void ValidateWriteMultipleResponse(
        ReadOnlySpan<byte> response,
        byte slaveAddress,
        ushort expectedStartAddress,
        ushort expectedCount)
    {
        CheckExceptionResponse(response, slaveAddress);
        ValidateMinLength(response, 5);

        var address = (ushort)((response[1] << 8) | response[2]);
        var count = (ushort)((response[3] << 8) | response[4]);

        if (address != expectedStartAddress || count != expectedCount)
        {
            throw new ModbusException("Write multiple response does not match the request.");
        }
    }

    #endregion

    #region FC22 Mask Write

    /// <summary>Validates the echo response for FC22 (Mask Write Register).</summary>
    public static void ValidateMaskWriteResponse(
        ReadOnlySpan<byte> response,
        byte slaveAddress,
        ushort expectedAddress,
        ushort expectedAndMask,
        ushort expectedOrMask)
    {
        CheckExceptionResponse(response, slaveAddress);
        ValidateMinLength(response, 7);

        var address = (ushort)((response[1] << 8) | response[2]);
        var andMask = (ushort)((response[3] << 8) | response[4]);
        var orMask = (ushort)((response[5] << 8) | response[6]);

        if (address != expectedAddress || andMask != expectedAndMask || orMask != expectedOrMask)
        {
            throw new ModbusException("FC22 echo response does not match the request.");
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>Performs the check exception response operation using the supplied arguments.</summary>
    /// <param name="pdu">The pdu argument.</param>
    /// <param name="slaveAddress">The slave address argument.</param>
    private static void CheckExceptionResponse(ReadOnlySpan<byte> pdu, byte slaveAddress)
    {
        if (pdu.Length < 2)
        {
            throw new ModbusException("Response PDU is too short.");
        }

        if ((pdu[0] & ExceptionFlag) != 0)
        {
            var fc = (ModbusFunctionCode)(pdu[0] & ~ExceptionFlag);
            var code = (ModbusExceptionCode)pdu[1];
            throw new ModbusException(slaveAddress, fc, code);
        }
    }

    /// <summary>Performs the validate min length operation using the supplied arguments.</summary>
    /// <param name="pdu">The pdu argument.</param>
    /// <param name="min">The min argument.</param>
    private static void ValidateMinLength(ReadOnlySpan<byte> pdu, int min)
    {
        if (pdu.Length < min)
        {
            throw new ModbusException($"Response PDU is too short (expected ≥{min}, got {pdu.Length}).");
        }
    }

    /// <summary>Performs the validate payload length operation using the supplied arguments.</summary>
    /// <param name="pdu">The pdu argument.</param>
    /// <param name="expected">The expected argument.</param>
    private static void ValidatePayloadLength(ReadOnlySpan<byte> pdu, int expected)
    {
        if (pdu.Length < expected)
        {
            throw new ModbusException(
                $"Response PDU payload is truncated (expected {expected} bytes, got {pdu.Length}).");
        }
    }

    #endregion
}
