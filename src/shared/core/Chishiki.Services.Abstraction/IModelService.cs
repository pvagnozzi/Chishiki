// -----------------------------------------------------------------------------
// File:        IModelService.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IModelService.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction;

/// <summary>
/// Model service interface.
/// </summary>
/// <typeparam name="TKey">The type of the key.</typeparam>
/// <typeparam name="TListModel">The type of the list model.</typeparam>
/// <typeparam name="TDetailModel">The type of the detail model.</typeparam>
public interface IModelService<in TKey, TListModel, TDetailModel> : IReadOnlyModelService<TKey, TListModel, TDetailModel>
    where TListModel : class
    where TDetailModel : class
{
    /// <summary>
    /// Creates the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="detail">The detail.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns></returns>
    Task CreateAsync(IServiceContext context, TDetailModel detail, Guid correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="id">The id.</param>
    /// <param name="detail">The detail.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns></returns>
    Task UpdateAsync(IServiceContext context, TKey id, TDetailModel detail, Guid correlationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns></returns>
    Task DeleteAsync(IServiceContext context, TKey id, Guid correlationId, CancellationToken cancellationToken = default);
}
