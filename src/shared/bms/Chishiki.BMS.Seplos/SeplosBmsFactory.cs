// -----------------------------------------------------------------------------
// File:        SeplosBmsFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory for creating Seplos BMS master and slave instances.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Seplos;

/// <summary>Factory that creates <see cref="SeplosBmsMaster"/> and <see cref="SeplosBmsSlave"/> instances.</summary>
public sealed class SeplosBmsFactory : BmsFactory
{
    /// <summary>Stores lf for this type's operations.</summary>
    private readonly ILoggerFactory? _lf;

    /// <summary>Initialises a new <see cref="SeplosBmsFactory"/>.</summary>
    public SeplosBmsFactory(ILoggerFactory? lf = null) : base(lf) { _lf = lf; }

    /// <inheritdoc/>
    protected override BmsProtocol Protocol => BmsProtocol.Seplos;

    /// <inheritdoc/>
    public override IBmsMaster CreateMaster(IBmsTransport transport, BmsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new SeplosBmsMaster(transport, options, _lf?.CreateLogger<SeplosBmsMaster>());
    }

    /// <inheritdoc/>
    public override IBmsSlave CreateSlave(IBmsTransport transport)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new SeplosBmsSlave(transport, null, _lf?.CreateLogger<SeplosBmsSlave>());
    }
}
