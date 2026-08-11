// -----------------------------------------------------------------------------
// File:        ModbusMaster.Logging.cs
// Author:      Piergiorgio Vagnozzi
// Description: Source-generated log messages for ModbusMaster.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Common;

/// <summary>Source-generated log messages for <see cref="ModbusMaster"/>.</summary>
internal static partial class ModbusMasterLogging
{
    [LoggerMessage(Level = LogLevel.Debug,
        Message = "Sending Modbus request to slave 0x{SlaveAddress:X2}: FC=0x{FunctionCode:X2}, PDU length={PduLength}")]
    public static partial void LogSendingRequest(
        ILogger logger, byte slaveAddress, byte functionCode, int pduLength);

    [LoggerMessage(Level = LogLevel.Debug,
        Message = "Received Modbus response from slave 0x{SlaveAddress:X2}: {ResponseLength} bytes")]
    public static partial void LogReceivedResponse(
        ILogger logger, byte slaveAddress, int responseLength);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Modbus transaction to slave 0x{SlaveAddress:X2} failed on attempt {Attempt}/{MaxAttempts}; retrying")]
    public static partial void LogRetrying(
        ILogger logger, byte slaveAddress, int attempt, int maxAttempts, Exception ex);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "Modbus transaction to slave 0x{SlaveAddress:X2} failed after all retries")]
    public static partial void LogTransactionFailed(
        ILogger logger, byte slaveAddress, Exception ex);
}
