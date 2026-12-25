// -----------------------------------------------------------------------------
// File:        MappingExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for MappingExtensions.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Data.Models;
using Chishiki.Data.Specifications;
using Chishiki.Web.Server.Payloads.Query;
using Chishiki.Web.Server.Payloads.Responses;

namespace Chishiki.Web.Server.Endpoints;

/// <summary>
/// Mapping Extensions.
/// </summary>
// ReSharper disable once UnusedType.Global
public static class MappingExtensions
{
    /// <summary>
    /// Converts to specification.
    /// </summary>
    /// <typeparam name="TKey">The type of the key.</typeparam>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <typeparam name="TQuery">The type of the query.</typeparam>
    /// <param name="query">The query.</param>
    /// <returns></returns>
    private static Specification<TKey, TEntity> ToSpecification<TKey, TEntity, TQuery>(this TQuery query)
        where TQuery : ListQuery
        where TEntity : class, IEntity<TKey> =>
        new(
            filterExpressions: query.Filters.Select(ToFilterConditionExpression),
            sortExpressions: query.Sorts.Select(ToSortExpression));

    /// <summary>
    /// Converts to specification.
    /// </summary>
    /// <typeparam name="TKey">The type of the key.</typeparam>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="query">The query.</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static Specification<TKey, TEntity> ToSpecification<TKey, TEntity>(this ListQuery query)
        where TEntity : class, IEntity<TKey> where TKey : struct =>
        query.ToSpecification<TKey, TEntity, ListQuery>();

    /// <summary>
    /// Converts to specification.
    /// </summary>
    /// <typeparam name="TKey">The type of the key.</typeparam>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <param name="query">The query.</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static PagedSpecification<TKey, TEntity> ToSpecification<TKey, TEntity>(
        this PagedListQuery query)
        where TEntity : class, IEntity<TKey> where TKey : struct =>
        new(
            filterExpressions: query.Filters.Select(ToFilterConditionExpression),
            sortExpressions: query.Sorts.Select(ToSortExpression),
            pageIndex: query.PageIndex,
            pageSize: query.PageSize);

    /// <summary>
    /// Converts to FilterConditionExpression.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <returns></returns>
    private static FilterConditionExpression ToFilterConditionExpression(this PropertyFilter source) =>
        new(source.Name, (FilterConditionOperator)source.FilterOperator, source.Value, source.IgnoreCasing);

    /// <summary>
    /// Converts to SortExpression.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <returns></returns>
    private static SortExpression ToSortExpression(this PropertySortPredicate source) =>
        new(source.Name, source.Descending);

    /// <summary>
    /// Converts an enumerable to ListResponse.
    /// </summary>
    /// <typeparam name="T">List item type.</typeparam>
    /// <param name="items">The source items.</param>
    /// <returns>The list response.</returns>
    public static ListResponse<T> ToListResponse<T>(this IEnumerable<T> items)
        where T : class =>
        new([.. items]);

    /// <summary>
    /// Converts to PagedListResponse.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="page">The page.</param>
    /// <returns></returns>
    public static PagedListResponse<T> ToPagedListResponse<T>(this IPagedList<T> page)
        where T : class =>
        new(page.Items, page.PageIndex, page.PageSize, page.TotalCount, page.TotalPages);

    /// <summary>
    /// Converts to PagedListResponse.
    /// </summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    /// <typeparam name="TDest">The type of the dest.</typeparam>
    /// <param name="page">The page.</param>
    /// <param name="mapper">The mapper.</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static PagedListResponse<TDest> ToPagedListResponse<TSource, TDest>(this IPagedList<TSource> page,
        Func<TSource, TDest> mapper)
        where TSource : class where TDest : class => new(page.Items.Select(mapper), page.PageIndex, page.PageSize,
        page.TotalCount, page.TotalPages);
}
