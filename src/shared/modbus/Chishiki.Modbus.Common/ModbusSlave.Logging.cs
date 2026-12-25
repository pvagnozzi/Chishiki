// -----------------------------------------------------------------------------
// File:        ModbusSlave.Logging.cs
// Author:      Piergiorgio Vagnozzi
// Description: Source-generated log messages for ModbusSlave.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Common;

/// <summary>Source-generated log messages for <see cref="ModbusSlave"/>.</summary>
internal static partial class ModbusSlaveLogging
{
    /// <summary>Records the structured log request error diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="unitId">The unit id argument.</param>
    /// <param name="ex">The ex argument.</param>
    [LoggerMessage(Level = LogLevel.Error,
        Message = "Modbus slave 0x{UnitId:X2} encountered an error processing a request")]
    public static partial void LogRequestError(ILogger logger, byte unitId, Exception ex);

    /// <summary>Records the structured log request processed diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="unitId">The unit id argument.</param>
    /// <param name="functionCode">The function code argument.</param>
    [LoggerMessage(Level = LogLevel.Debug,
        Message = "Modbus slave 0x{UnitId:X2} processed FC=0x{FunctionCode:X2} request")]
    public static partial void LogRequestProcessed(ILogger logger, byte unitId, byte functionCode);
}
