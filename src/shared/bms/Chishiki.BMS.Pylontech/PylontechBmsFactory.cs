// -----------------------------------------------------------------------------
// File:        PylontechBmsFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory for creating Pylontech BMS master and slave instances.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Pylontech;

/// <summary>Factory that creates <see cref="PylontechBmsMaster"/> and <see cref="PylontechBmsSlave"/> instances.</summary>
public sealed class PylontechBmsFactory : BmsFactory
{
    /// <summary>Stores logger factory for this type's operations.</summary>
    private readonly ILoggerFactory? _loggerFactory;

    /// <summary>Initialises a new <see cref="PylontechBmsFactory"/>.</summary>
    public PylontechBmsFactory(ILoggerFactory? loggerFactory = null)
        : base(loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc/>
    protected override BmsProtocol Protocol => BmsProtocol.Pylontech;

    /// <inheritdoc/>
    public override IBmsMaster CreateMaster(IBmsTransport transport, BmsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new PylontechBmsMaster(
            transport,
            options,
            _loggerFactory?.CreateLogger<PylontechBmsMaster>());
    }

    /// <inheritdoc/>
    public override IBmsSlave CreateSlave(IBmsTransport transport)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new PylontechBmsSlave(
            transport,
            null,
            _loggerFactory?.CreateLogger<PylontechBmsSlave>());
    }
}
