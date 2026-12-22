// -----------------------------------------------------------------------------
// File:        BmsFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Default IBmsFactory base — protocol implementations override CreateMaster/CreateSlave.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.Serial.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Common;

/// <summary>
/// Default <see cref="IBmsFactory"/> that provides transport creation and delegates
/// master/slave creation to protocol-specific sub-factories.
/// </summary>
public abstract class BmsFactory : IBmsFactory
{
    /// <summary>Stores logger factory for this type's operations.</summary>
    private readonly ILoggerFactory? _loggerFactory;

    /// <summary>Gets the logger factory for use by sub-factories.</summary>
    protected ILoggerFactory? LoggerFactory => _loggerFactory;

    /// <summary>Initialises a new <see cref="BmsFactory"/>.</summary>
    /// <param name="loggerFactory">Optional logger factory.</param>
    protected BmsFactory(ILoggerFactory? loggerFactory = null)
    {
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc/>
    public IBmsTransport CreateTransport(ISerialConnection serial, BmsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(serial);
        return new BmsSerialTransport(Protocol, serial, options);
    }

    /// <inheritdoc/>
    public abstract IBmsMaster CreateMaster(IBmsTransport transport, BmsOptions? options = null);

    /// <inheritdoc/>
    public abstract IBmsSlave CreateSlave(IBmsTransport transport);

    /// <summary>Gets the BMS protocol for which this factory creates components.</summary>
    protected abstract BmsProtocol Protocol { get; }

    /// <summary>
    /// Convenience: creates a transport and master in a single call.
    /// </summary>
    public IBmsMaster CreateMaster(ISerialConnection serial, BmsOptions? options = null)
    {
        var transport = CreateTransport(serial, options);
        return CreateMaster(transport, options);
    }

    /// <summary>
    /// Convenience: creates a transport and slave in a single call.
    /// </summary>
    public IBmsSlave CreateSlave(ISerialConnection serial, BmsOptions? options = null)
    {
        var transport = CreateTransport(serial, options);
        return CreateSlave(transport);
    }
}
