// -----------------------------------------------------------------------------
// File:        Specification.cs
// Author:      Piergiorgio Vagnozzi
// Description: Base specification class for domain queries with filter, include, and sort expressions.
// Created:     2024-04-15
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using System.Linq.Expressions;

using Chishiki.Data.Models;

namespace Chishiki.Data.Specifications;

/// <summary>Defines a query specification containing filters, includes, and sorting expressions.</summary>
/// <typeparam name="TKey">The type of the key.</typeparam>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <seealso cref="ISpecification&lt;TKey, TEntity&gt;" />
public record Specification<TKey, TEntity> : ISpecification<TKey, TEntity>
    where TEntity : IEntity<TKey>
{
    /// <summary>Initializes a new instance of the <see cref="Specification{TKey, TEntity}"/> class.</summary>
    /// <param name="where">The predicate used to filter entities.</param>
    /// <param name="filterExpressions">The filter conditions to apply.</param>
    /// <param name="includeExpressions">The related entities to include.</param>
    /// <param name="sortExpressions">The sort expressions to apply.</param>
    public Specification(
        Expression<Func<TEntity, bool>>? where = null,
        IEnumerable<IFilterConditionExpression>? filterExpressions = null,
        IEnumerable<IIncludeExpression>? includeExpressions = null,
        IEnumerable<ISortExpression>? sortExpressions = null)
    {
        Where = where;
        Filters = filterExpressions?.ToArray() ?? [];
        Includes = includeExpressions?.ToArray() ?? [];
        Sort = sortExpressions?.ToArray() ?? [];
    }

    /// <summary>Gets the optional predicate used to filter entities.</summary>
    public Expression<Func<TEntity, bool>>? Where { get; }

    /// <summary>Gets the filter conditions to apply.</summary>
    public IFilterConditionExpression[] Filters { get; }

    /// <summary>Gets the related entities to include.</summary>
    public IIncludeExpression[] Includes { get; }

    /// <summary>Gets the sort expressions to apply.</summary>
    public ISortExpression[] Sort { get; }
}


