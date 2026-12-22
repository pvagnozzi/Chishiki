// -----------------------------------------------------------------------------
// File:        IReadOnlyModelService.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IReadOnlyModelService.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services.Abstraction.Query;

namespace Chishiki.Services.Abstraction;

/// <summary>
/// ReadOnly Model Service Interface.
/// </summary>
/// <typeparam name="TKey">The type of the key.</typeparam>
/// <typeparam name="TListModel">The type of the list model.</typeparam>
/// <typeparam name="TDetailModel">The type of the detail model.</typeparam>
/// <seealso cref="IService" />
public interface IReadOnlyModelService<in TKey, TListModel, TDetailModel> : IService
    where TListModel : class
    where TDetailModel : class
{
    /// <summary>
    /// Gets the by identifier asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns></returns>
    Task<TDetailModel?> GetByIdAsync(IServiceContext context, TKey id, Guid correlationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="query">The query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns></returns>
    Task<TListModel[]> ListAsync(IServiceContext context, IListQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the paged asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="query">The query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns></returns>
    Task<IPagedList<TListModel>> ListPagedAsync(IServiceContext context, IPagedListQuery query,
        CancellationToken cancellationToken = default);
}
