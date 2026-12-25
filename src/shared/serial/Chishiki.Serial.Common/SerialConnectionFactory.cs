// -----------------------------------------------------------------------------
// File:        SerialConnectionFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base factory for creating platform-specific ISerialConnection instances.
// Created:     2026-04-26
// Modified:    2026-10-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.Serial.Common;

/// <summary>
/// Abstract base factory that validates arguments and delegates connection creation
/// to platform-specific subclasses.
/// </summary>
/// <param name="loggerFactory">Factory used to create loggers for new connections.</param>
public abstract class SerialConnectionFactory(ILoggerFactory loggerFactory) : ISerialConnectionFactory
{
    /// <summary>Stores the logger factory used for newly created connections.</summary>
    private readonly ILoggerFactory _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));

    #region ISerialConnectionFactory

    /// <inheritdoc/>
    public ISerialConnection CreateConnection(string portName, SerialConnectionOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(portName);
        ArgumentNullException.ThrowIfNull(options);
        return CreateConnectionCore(portName, options, _loggerFactory.CreateLogger<SerialConnection>());
    }

    /// <inheritdoc/>
    public abstract IReadOnlyList<string> GetAvailablePorts();

    #endregion

    #region Abstract Core

    /// <summary>Platform-specific connection creation.</summary>
    /// <param name="portName">The validated port name.</param>
    /// <param name="options">The validated connection options.</param>
    /// <param name="logger">A logger instance for the new connection.</param>
    /// <returns>A new, closed <see cref="ISerialConnection"/>.</returns>
    protected abstract ISerialConnection CreateConnectionCore(
        string portName,
        SerialConnectionOptions options,
        ILogger<SerialConnection> logger);
    #endregion
}
