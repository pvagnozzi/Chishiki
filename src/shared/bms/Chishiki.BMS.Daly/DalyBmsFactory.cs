// -----------------------------------------------------------------------------
// File:        DalyBmsFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory for creating Daly BMS master and slave instances.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Daly;

/// <summary>Factory that creates <see cref="DalyBmsMaster"/> and <see cref="DalyBmsSlave"/> instances.</summary>
public sealed class DalyBmsFactory : BmsFactory
{
    /// <summary>Stores logger factory for this type's operations.</summary>
    private readonly ILoggerFactory? _loggerFactory;

    /// <summary>Initialises a new <see cref="DalyBmsFactory"/>.</summary>
    public DalyBmsFactory(ILoggerFactory? loggerFactory = null)
        : base(loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc/>
    protected override BmsProtocol Protocol => BmsProtocol.Daly;

    /// <inheritdoc/>
    public override IBmsMaster CreateMaster(IBmsTransport transport, BmsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new DalyBmsMaster(transport, options, _loggerFactory?.CreateLogger<DalyBmsMaster>());
    }

    /// <inheritdoc/>
    public override IBmsSlave CreateSlave(IBmsTransport transport)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new DalyBmsSlave(transport, null, _loggerFactory?.CreateLogger<DalyBmsSlave>());
    }
}
