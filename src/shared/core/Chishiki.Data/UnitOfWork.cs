// -----------------------------------------------------------------------------
// File:        UnitOfWork.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base class implementing the Unit of Work pattern with async disposal.
// Created:     2024-04-15
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Data.Abstractions;
using Chishiki.Data.Audit;
using Chishiki.Data.Models;
using Microsoft.Extensions.Logging;

namespace Chishiki.Data;

/// <summary>Provides the shared unit-of-work implementation with repository and audit access.</summary>
/// <seealso cref="Disposable" />
/// <seealso cref="IUnitOfWork" />
public abstract partial class UnitOfWork : Disposable, IUnitOfWork
{
    /// <summary>Gets the repository mapper used to build the repository factory.</summary>
    private readonly IRepositoryMapper _repositoryMapper;

    /// <summary>Gets the logger factory used to construct repository services.</summary>
    protected ILoggerFactory LoggerFactory { get; }

    /// <summary>Initializes a new unit-of-work instance.</summary>
    /// <param name="repositoryMapper">The repository mapper.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    protected UnitOfWork(IRepositoryMapper repositoryMapper, ILoggerFactory loggerFactory)
        : base((loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger<UnitOfWork>())
    {
        _repositoryMapper = repositoryMapper ?? throw new ArgumentNullException(nameof(repositoryMapper));
        LoggerFactory = loggerFactory;
    }

    #region Properties

    /// <summary>Gets the repository factory. .</summary>
    /// <value>
    /// The repository factory.
    /// </value>
    private IRepositoryFactory RepositoryFactory =>
        field ??= BuildRepositoryFactory(_repositoryMapper, LoggerFactory);

    #endregion

    #region Repository Access

    /// <summary>Gets the read only repository. .</summary>
    /// <typeparam name="TKey">The type of the key.</typeparam>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <returns>The read-only repository for the requested entity type.</returns>
    public IReadOnlyRepository<TKey, TEntity> GetReadOnlyRepository<TKey, TEntity>()
        where TEntity : class, IEntity<TKey>
    {
        LogGetReadOnlyRepository(Logger, typeof(TEntity));
        var result = RepositoryFactory.CreateReadOnlyRepository<TKey, TEntity>();
        return result;
    }

    /// <summary>Gets the repository.</summary>
    /// <typeparam name="TKey">The type of the key.</typeparam>
    /// <typeparam name="TEntity">The type of the entity.</typeparam>
    /// <returns>The repository for the requested entity type.</returns>
    public IRepository<TKey, TEntity> GetRepository<TKey, TEntity>()
        where TEntity : class, IEntity<TKey>
    {
        LogGetRepository(Logger, typeof(TEntity));
        var result = RepositoryFactory.CreateRepository<TKey, TEntity>();
        return result;
    }

    #endregion

    #region Save Operations

    /// <summary>Saves the unit-of-work changes asynchronously.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        LogSaveChangesAsync(Logger);
        await SaveUnitOfWorkAsync(cancellationToken);
        LogSaveChangesAsyncCompleted(Logger);
    }

    #endregion

    #region Audit Operations

    /// <summary>Saves audit records asynchronously.</summary>
    /// <typeparam name="T">The audit record type.</typeparam>
    /// <param name="audits">The audit records to save.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    public virtual Task SaveAuditsAsync<T>(IList<T> audits,
        CancellationToken cancellationToken = default)
        where T : class, IEntityAudit, new() => Task.CompletedTask;

    /// <summary>Gets audit records for an authenticated user asynchronously.</summary>
    /// <typeparam name="T">The audit record type.</typeparam>
    /// <param name="authenticatedUserId">The identifier of the authenticated user.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task that contains the user's audit records.</returns>
    public virtual Task<IList<T>> GetAuditsAsync<T>(Guid authenticatedUserId,
        CancellationToken cancellationToken = default)
        where T : class, IEntityAudit, new() => Task.FromResult<IList<T>>([]);

    #endregion

    #region Disposal

    /// <summary>Disposes the resources. .</summary>
    protected override void DisposeManaged()
    {
        LogDisposeResources(Logger);
        DisposeUnitOfWork();
        base.DisposeManaged();
    }

    #endregion

    #region Abstract Hooks

    /// <summary>Builds the repository factory. .</summary>
    /// <param name="repositoryMapper">The repository mapper.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <returns></returns>
    protected abstract IRepositoryFactory BuildRepositoryFactory(IRepositoryMapper repositoryMapper,
        ILoggerFactory loggerFactory);

    /// <summary>Disposes the unit of work. .</summary>
    protected abstract void DisposeUnitOfWork();

    /// <summary>Saves the unit of work asynchronous.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns></returns>
    protected abstract Task SaveUnitOfWorkAsync(CancellationToken cancellationToken = default);

    #endregion

    #region Log Messages

    /// <summary>Records the structured log get read only repository diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="entity">The entity argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "GetReadOnlyRepository '{Entity}'")]
    private static partial void LogGetReadOnlyRepository(ILogger logger, Type entity);

    /// <summary>Records the structured log get repository diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    /// <param name="entity">The entity argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "GetRepository '{Entity}'")]
    private static partial void LogGetRepository(ILogger logger, Type entity);

    /// <summary>Records the structured log save changes async diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "SaveChangesAsync")]
    private static partial void LogSaveChangesAsync(ILogger logger);

    /// <summary>Records the structured log save changes async completed diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "SaveChangesAsync: completed")]
    private static partial void LogSaveChangesAsyncCompleted(ILogger logger);

    /// <summary>Records the structured log dispose resources diagnostic.</summary>
    /// <param name="logger">The logger argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "DisposeResources")]
    private static partial void LogDisposeResources(ILogger logger);

    #endregion
}
