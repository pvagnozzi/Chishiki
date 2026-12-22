// -----------------------------------------------------------------------------
// File:        IIoTEntity.cs
// Author:      Piergiorgio Vagnozzi
// Description: Base contract for IoT entities with a Guid identifier and audit fields.
// Created:     2026-06-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.IoT.Models.Common;

/// <summary>Defines the base contract for IoT entities.</summary>
public interface IIoTEntity
{
    /// <summary>Gets the unique identifier for this IoT entity.</summary>
    Guid Id { get; }

    /// <summary>Gets the time when this IoT entity was created.</summary>
    DateTimeOffset CreatedAt { get; }

    /// <summary>Gets the time when this IoT entity was last updated.</summary>
    DateTimeOffset UpdatedAt { get; }
}
