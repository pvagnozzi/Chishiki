// -----------------------------------------------------------------------------
// File:        ModelModule.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exposes HTTP model endpoints and delegates operations to an IModelService.
// Created:     2026-09-27
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services;
using Chishiki.Services.Abstraction;
using Chishiki.Web.Server.Endpoints;
using Chishiki.Web.Server.Payloads.Query;
using Chishiki.Web.Server.Payloads.Responses;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Chishiki.Web.Server.Services;

/// <summary>
/// Model module.
/// </summary>
/// <typeparam name="TKey">Key type</typeparam>
/// <typeparam name="TListModel">The type of the list model.</typeparam>
/// <typeparam name="TDetailModel">The type of the detail model.</typeparam>
/// <seealso cref="Service" />
public partial class ModelModule<TKey, TListModel, TDetailModel> : Service
    where TListModel : class
    where TDetailModel : class
{
    /// <summary>Gets the logger used by generated logging methods.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a model module with its service and logger.</summary>
    /// <param name="service">The model service used for data operations.</param>
    /// <param name="logger">The logger used by the base service.</param>
    public ModelModule(IModelService<TKey, TListModel, TDetailModel> service, ILogger logger) : base(logger)
    {
        ModelService = service;
        _logger = logger;
    }

    /// <summary>Gets the model service.</summary>
    private IModelService<TKey, TListModel, TDetailModel> ModelService { get; }

    /// <summary>
    /// Gets the by identifier asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <returns></returns>
    // ReSharper disable once VirtualMemberNeverOverridden.Global
    public virtual async Task<Results<Ok<ModelResponse<TDetailModel>>, BadRequest>> GetByIdAsync(
        HttpContext context, TKey id, Guid correlationId)
    {
        try
        {
            LogGetByIdStarted(id, correlationId);
            var detailResult = await ModelService.GetByIdAsync(ToServiceContext(context), id, correlationId);
            LogGetByIdCompleted(id, correlationId, detailResult);

            var response = new ModelResponse<TDetailModel>(detailResult);
            return TypedResults.Ok(response);
        }
        catch (Exception ex)
        {
            LogGetByIdFailed(id, correlationId, ex);
            throw;
        }
    }

    /// <summary>
    /// Lists the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="query">The query.</param>
    /// <returns></returns>
    // ReSharper disable once VirtualMemberNeverOverridden.Global
    public virtual async Task<Results<Ok<ListResponse<TListModel>>, BadRequest>> ListAsync(
        HttpContext context, [FromBody] ListQuery query)
    {
        try
        {
            LogListStarted(query);
            var listResult = await ModelService.ListAsync(ToServiceContext(context), query);
            LogListCompleted(query, listResult);

            var response = listResult.ToListResponse();
            return TypedResults.Ok(response);
        }
        catch (Exception ex)
        {
            LogListFailed(query, ex);
            throw;
        }

    }

    /// <summary>
    /// Lists the paged asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="query">The query.</param>
    /// <returns></returns>
    // ReSharper disable once VirtualMemberNeverOverridden.Global
    public virtual async Task<Results<Ok<PagedListResponse<TListModel>>, BadRequest>> ListPagedAsync(
        HttpContext context, [FromBody] PagedListQuery query)
    {
        try
        {
            LogListPagedStarted(query);
            var listResult = await ModelService.ListPagedAsync(ToServiceContext(context), query);
            LogListPagedCompleted(query, listResult);

            var response = listResult.ToPagedListResponse();
            return TypedResults.Ok(response);
        }
        catch (Exception ex)
        {
            LogListPagedFailed(query, ex);
            throw;
        }
    }

    /// <summary>
    /// Creates the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="model">The model.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <returns></returns>
    // ReSharper disable once VirtualMemberNeverOverridden.Global
    public virtual async Task<Results<Ok, BadRequest>> CreateAsync(HttpContext context, TDetailModel model, Guid correlationId)
    {
        try
        {
            LogCreateStarted(model, correlationId);
            await ModelService.CreateAsync(ToServiceContext(context), model, correlationId);
            LogCreateCompleted(model, correlationId);
            return TypedResults.Ok();
        }
        catch (Exception ex)
        {
            LogCreateFailed(model, correlationId, ex);
            throw;
        }
    }

    /// <summary>
    /// Updates the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="id">The id</param>
    /// <param name="model">The model.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <returns></returns>
    // ReSharper disable once VirtualMemberNeverOverridden.Global
    public virtual async Task<Results<Ok, NotFound, BadRequest>> UpdateAsync(HttpContext context, TKey id,
        TDetailModel model, Guid correlationId)
    {
        try
        {
            LogUpdateStarted(id, model, correlationId);
            await ModelService.UpdateAsync(ToServiceContext(context), id, model, correlationId);
            LogUpdateCompleted(id, model, correlationId);
            return TypedResults.Ok();
        }
        catch (Exception ex)
        {
            LogUpdateFailed(model, correlationId, ex);
            throw;
        }
    }

    /// <summary>
    /// Deletes the asynchronous.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="correlationId">The correlation identifier.</param>
    /// <returns></returns>
    // ReSharper disable once VirtualMemberNeverOverridden.Global
    public virtual async Task<Results<Ok, NotFound, BadRequest>> DeleteAsync(HttpContext context, TKey id,
        Guid correlationId)
    {
        try
        {
            LogDeleteStarted(id, correlationId);
            await ModelService.DeleteAsync(ToServiceContext(context), id, correlationId);
            LogDeleteCompleted(id, correlationId);
            return TypedResults.Ok();
        }
        catch (Exception ex)
        {
            LogDeleteFailed(id, correlationId, ex);
            throw;
        }
    }

    /// <summary>
    /// Converts to ServiceContext.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns></returns>
    // ReSharper disable once VirtualMemberNeverOverridden.Global
    // ReSharper disable once UnusedParameter.Global
    protected virtual IServiceContext ToServiceContext(HttpContext context) => new ServiceContext();

    /// <summary>Logs the start of a model lookup.</summary>
    [LoggerMessage(EventId = 1, Level = LogLevel.Trace, Message = "GetByIdAsync {Id}/{CorrelationId}")]
    private partial void LogGetByIdStarted(object? id, Guid correlationId);

    /// <summary>Logs the result of a model lookup.</summary>
    [LoggerMessage(EventId = 2, Level = LogLevel.Trace, Message = "GetByIdAsync {Id}/{CorrelationId}: {Result}")]
    private partial void LogGetByIdCompleted(object? id, Guid correlationId, object? result);

    /// <summary>Logs a model lookup failure.</summary>
    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "GetByIdAsync {Id}/{CorrelationId} failed.")]
    private partial void LogGetByIdFailed(object? id, Guid correlationId, Exception exception);

    /// <summary>Logs the start of a model listing.</summary>
    [LoggerMessage(EventId = 4, Level = LogLevel.Trace, Message = "ListAsync {Query}")]
    private partial void LogListStarted(object? query);

    /// <summary>Logs the result of a model listing.</summary>
    [LoggerMessage(EventId = 5, Level = LogLevel.Trace, Message = "ListAsync {Query}: {ListResult}")]
    private partial void LogListCompleted(object? query, object? listResult);

    /// <summary>Logs a model listing failure.</summary>
    [LoggerMessage(EventId = 6, Level = LogLevel.Error, Message = "ListAsync {Query} failed.")]
    private partial void LogListFailed(object? query, Exception exception);

    /// <summary>Logs the start of a paged model listing.</summary>
    [LoggerMessage(EventId = 7, Level = LogLevel.Trace, Message = "ListPagedAsync {Query}")]
    private partial void LogListPagedStarted(object? query);

    /// <summary>Logs the result of a paged model listing.</summary>
    [LoggerMessage(EventId = 8, Level = LogLevel.Trace, Message = "ListPagedAsync {Query}: {ListResult}")]
    private partial void LogListPagedCompleted(object? query, object? listResult);

    /// <summary>Logs a paged model listing failure.</summary>
    [LoggerMessage(EventId = 9, Level = LogLevel.Error, Message = "ListPagedAsync {Query} failed.")]
    private partial void LogListPagedFailed(object? query, Exception exception);

    /// <summary>Logs the start of model creation.</summary>
    [LoggerMessage(EventId = 10, Level = LogLevel.Trace, Message = "CreateAsync {Detail}/{CorrelationId}")]
    private partial void LogCreateStarted(object? detail, Guid correlationId);

    /// <summary>Logs successful model creation.</summary>
    [LoggerMessage(EventId = 11, Level = LogLevel.Trace, Message = "CreateAsync {Detail}/{CorrelationId}: completed")]
    private partial void LogCreateCompleted(object? detail, Guid correlationId);

    /// <summary>Logs a model creation failure.</summary>
    [LoggerMessage(EventId = 12, Level = LogLevel.Error, Message = "CreateAsync {Detail}/{CorrelationId} failed.")]
    private partial void LogCreateFailed(object? detail, Guid correlationId, Exception exception);

    /// <summary>Logs the start of a model update.</summary>
    [LoggerMessage(EventId = 13, Level = LogLevel.Trace, Message = "UpdateAsync {Id}/{Detail}/{CorrelationId}")]
    private partial void LogUpdateStarted(object? id, object? detail, Guid correlationId);

    /// <summary>Logs successful model update.</summary>
    [LoggerMessage(EventId = 14, Level = LogLevel.Trace, Message = "UpdateAsync {Id}/{Detail}/{CorrelationId}: completed")]
    private partial void LogUpdateCompleted(object? id, object? detail, Guid correlationId);

    /// <summary>Logs a model update failure.</summary>
    [LoggerMessage(EventId = 15, Level = LogLevel.Error, Message = "UpdateAsync {Detail}/{CorrelationId} failed.")]
    private partial void LogUpdateFailed(object? detail, Guid correlationId, Exception exception);

    /// <summary>Logs the start of a model deletion.</summary>
    [LoggerMessage(EventId = 16, Level = LogLevel.Trace, Message = "DeleteAsync {Id}/{CorrelationId}")]
    private partial void LogDeleteStarted(object? id, Guid correlationId);

    /// <summary>Logs successful model deletion.</summary>
    [LoggerMessage(EventId = 17, Level = LogLevel.Trace, Message = "DeleteAsync {Id}/{CorrelationId}: completed")]
    private partial void LogDeleteCompleted(object? id, Guid correlationId);

    /// <summary>Logs a model deletion failure.</summary>
    [LoggerMessage(EventId = 18, Level = LogLevel.Error, Message = "DeleteAsync {Id}/{CorrelationId} failed.")]
    private partial void LogDeleteFailed(object? id, Guid correlationId, Exception exception);
}
