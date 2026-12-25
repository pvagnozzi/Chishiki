// -----------------------------------------------------------------------------
// File:        TcpModbusSlaveNetwork.Logging.cs
// Author:      Piergiorgio Vagnozzi
// Description: Source-generated log messages for TcpModbusSlaveNetwork.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Tcp;

/// <summary>Source-generated log messages for <see cref="TcpModbusSlaveNetwork"/>.</summary>
internal static partial class TcpModbusSlaveNetworkLogging
{
    /// <summary>Records the structured log listening diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="port">The port argument.</param>
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Modbus TCP slave network listening on port {Port}")]
    public static partial void LogListening(ILogger logger, int port);

    /// <summary>Records the structured log client connected diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="remoteEndPoint">The remote end point argument.</param>
    [LoggerMessage(Level = LogLevel.Debug,
        Message = "Modbus TCP client connected: {RemoteEndPoint}")]
    public static partial void LogClientConnected(ILogger logger, object? remoteEndPoint);

    /// <summary>Records the structured log unknown unit diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="unitId">The unit id argument.</param>
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Modbus TCP request for unknown unit ID 0x{UnitId:X2}; ignoring")]
    public static partial void LogUnknownUnit(ILogger logger, byte unitId);

    /// <summary>Records the structured log client error diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="ex">The ex argument.</param>
    [LoggerMessage(Level = LogLevel.Error,
        Message = "Modbus TCP client connection error")]
    public static partial void LogClientError(ILogger logger, Exception ex);
}
