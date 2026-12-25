// -----------------------------------------------------------------------------
// File:        IQuery.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IQuery.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction.Query;

/// <summary>
/// Query interface.
/// </summary>
public interface IQuery
{
    /// <summary>
    /// Gets the correlation identifier.
    /// </summary>
    /// <value>
    /// The correlation identifier.
    /// </value>
    Guid CorrelationId { get; }
}
