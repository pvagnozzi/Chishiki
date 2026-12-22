// -----------------------------------------------------------------------------
// File:        PropertySortPredicate.cs
// Author:      Piergiorgio Vagnozzi
// Description: Query sort payload implementing property sort predicate contract for API endpoints.
// Created:     2026-09-13
// Modified:    2026-09-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services.Abstraction.Query;

namespace Chishiki.Web.Server.Payloads.Query;

/// <summary>
/// Property sort payload.
/// </summary>
/// <param name="Name">The property name to sort.</param>
/// <param name="Descending">Whether sorting is descending.</param>
public sealed record PropertySortPredicate(string Name, bool Descending = false) : IPropertySortPredicate;
