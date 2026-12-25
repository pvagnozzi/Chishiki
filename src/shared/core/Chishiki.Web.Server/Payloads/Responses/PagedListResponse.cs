// -----------------------------------------------------------------------------
// File:        PagedListResponse.cs
// Author:      Piergiorgio Vagnozzi
// Description: API payload that wraps paged result data and metadata.
// Created:     2026-09-13
// Modified:    2026-09-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Web.Server.Payloads.Responses;

/// <summary>
/// Paged list response payload.
/// </summary>
/// <typeparam name="TModel">The model type.</typeparam>
public sealed record PagedListResponse<TModel>(
    IEnumerable<TModel> Items,
    int PageIndex,
    int PageSize,
    int TotalCount,
    int TotalPages)
    where TModel : class;
