// -----------------------------------------------------------------------------
// File:        IBmsFactory.cs
// Author:      Piergiorgio Vagnozzi
// Description: Factory interface for creating BMS masters, slaves, and transports.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Serial.Abstractions;

namespace Chishiki.BMS.Abstractions;

/// <summary>Factory for creating protocol-specific BMS masters and slaves.</summary>
public interface IBmsFactory
{
    /// <summary>Creates a BMS transport over the supplied serial connection.</summary>
    IBmsTransport CreateTransport(ISerialConnection serial, BmsOptions? options = null);
    /// <summary>Creates a BMS master using the supplied transport.</summary>
    IBmsMaster CreateMaster(IBmsTransport transport, BmsOptions? options = null);
    /// <summary>Creates a BMS slave using the supplied transport.</summary>
    IBmsSlave CreateSlave(IBmsTransport transport);
}
