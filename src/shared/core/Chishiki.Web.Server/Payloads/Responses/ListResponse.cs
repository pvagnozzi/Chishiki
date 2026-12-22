// -----------------------------------------------------------------------------
// File:        ListResponse.cs
// Author:      Piergiorgio Vagnozzi
// Description: API payload that wraps a collection of model items.
// Created:     2026-09-13
// Modified:    2026-09-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Web.Server.Payloads.Responses;

/// <summary>
/// List response payload.
/// </summary>
/// <typeparam name="TModel">The model type.</typeparam>
public sealed record ListResponse<TModel>(IReadOnlyCollection<TModel> Items)
    where TModel : class;
