// -----------------------------------------------------------------------------
// File:        JkBmsFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory for JkBmsMaster and JkBmsSlave.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.JK;

/// <summary>Factory for <see cref="JkBmsMaster"/> and <see cref="JkBmsSlave"/>.</summary>
public sealed class JkBmsFactory : BmsFactory
{
    /// <summary>Stores lf for this type's operations.</summary>
    private readonly ILoggerFactory? _lf;
    /// <summary>Initialises a new <see cref="JkBmsFactory"/>.</summary>
    /// <param name="loggerFactory">Optional logger factory for diagnostic output.</param>
    public JkBmsFactory(ILoggerFactory? loggerFactory = null) : base(loggerFactory) { _lf = loggerFactory; }
    /// <inheritdoc/>
    protected override BmsProtocol Protocol => BmsProtocol.JK;
    /// <inheritdoc/>
    public override IBmsMaster CreateMaster(IBmsTransport transport, BmsOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new JkBmsMaster(transport, options, _lf?.CreateLogger<JkBmsMaster>());
    }
    /// <inheritdoc/>
    public override IBmsSlave CreateSlave(IBmsTransport transport)
    {
        ArgumentNullException.ThrowIfNull(transport);
        return new JkBmsSlave(transport, null, _lf?.CreateLogger<JkBmsSlave>());
    }
}
