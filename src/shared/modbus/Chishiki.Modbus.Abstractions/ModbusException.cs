// -----------------------------------------------------------------------------
// File:        ModbusException.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exception thrown when a Modbus slave returns an error response.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Modbus.Abstractions;

/// <summary>
/// Thrown when a Modbus slave returns an exception response (function code | 0x80)
/// or when a communication error occurs at the transport level.
/// </summary>
public sealed class ModbusException : IOException
{
    /// <summary>Gets the Modbus slave address that returned the error.</summary>
    public byte SlaveAddress { get; }

    /// <summary>Gets the function code from the original request.</summary>
    public ModbusFunctionCode FunctionCode { get; }

    /// <summary>Gets the Modbus exception code reported by the slave.</summary>
    public ModbusExceptionCode ExceptionCode { get; }

    /// <summary>Initialises a new protocol-level Modbus exception.</summary>
    /// <param name="slaveAddress">The slave address that returned the error.</param>
    /// <param name="functionCode">The original request function code.</param>
    /// <param name="exceptionCode">The exception code reported by the slave.</param>
    public ModbusException(
        byte slaveAddress,
        ModbusFunctionCode functionCode,
        ModbusExceptionCode exceptionCode)
        : base($"Modbus slave 0x{slaveAddress:X2} returned exception 0x{(byte)exceptionCode:X2} " +
               $"({exceptionCode}) for function 0x{(byte)functionCode:X2} ({functionCode}).")
    {
        SlaveAddress = slaveAddress;
        FunctionCode = functionCode;
        ExceptionCode = exceptionCode;
    }

    /// <summary>Initialises a new transport-level Modbus communication exception.</summary>
    /// <param name="message">Human-readable error description.</param>
    /// <param name="innerException">Optional underlying exception.</param>
    public ModbusException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
