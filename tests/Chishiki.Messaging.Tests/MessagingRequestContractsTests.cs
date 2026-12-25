// -----------------------------------------------------------------------------
// File:        MessagingRequestContractsTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers constructor and property behavior for shared messaging request contracts.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Globalization;
using Chishiki.Data.Models;
using Chishiki.Data.Specifications;
using Chishiki.Messaging.Abstractions.Commands;
using Chishiki.Messaging.Abstractions.Queries;
using Chishiki.Messaging.Common;
using Chishiki.Messaging.Common.Commands;
using Chishiki.Messaging.Common.Queries;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Messaging.Tests;

/// <summary>Provides coverage for simple messaging contracts, generic base records, and publisher plumbing.</summary>
public sealed class MessagingRequestContractsTests
{
    /// <summary>Verifies the expected behavior for the “Command Requests Preserve Correlation Identifier Id And Model” scenario.</summary>
    [Test]
    public void CommandRequests_PreserveCorrelationIdentifierIdAndModel()
    {
        var correlationId = Guid.NewGuid();
        var model = new SampleModel(7, "Ada");

        var command = new TestCommand(correlationId);
        var idCommand = new TestIdCommand(42, correlationId);
        var modelCommand = new TestModelCommand(model, correlationId);
        var createCommand = new TestCreateCommand(model, correlationId);
        var updateCommand = new TestUpdateCommand(42, model, correlationId);
        var deleteCommand = new TestDeleteCommand(42, correlationId);

        Assert.Multiple(() =>
        {
            Assert.That(command.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(idCommand.Id, Is.EqualTo(42));
            Assert.That(idCommand.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(modelCommand.Model, Is.SameAs(model));
            Assert.That(modelCommand.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(createCommand.Model, Is.SameAs(model));
            Assert.That(createCommand.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(updateCommand.Id, Is.EqualTo(42));
            Assert.That(updateCommand.Model, Is.SameAs(model));
            Assert.That(deleteCommand.Id, Is.EqualTo(42));
            Assert.That(deleteCommand.CorrelationId, Is.EqualTo(correlationId));
        });
    }

    /// <summary>Verifies the expected behavior for the “Query Requests Preserve Correlation Identifier And Specialized Arguments” scenario.</summary>
    [Test]
    public void QueryRequests_PreserveCorrelationIdentifierAndSpecializedArguments()
    {
        var correlationId = Guid.NewGuid();
        var specification = new TestSpecification();

        var query = new TestQuery(correlationId);
        var byIdQuery = new TestGetByIdQuery(13, correlationId);
        var firstOrDefaultQuery = new TestGetFirstOrDefaultQuery(specification, correlationId);
        var listQuery = new TestListQuery(correlationId);
        var pagedListQuery = new TestPagedListQuery(correlationId);

        Assert.Multiple(() =>
        {
            Assert.That(query.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(byIdQuery.Id, Is.EqualTo(13));
            Assert.That(byIdQuery.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(firstOrDefaultQuery.Specification, Is.SameAs(specification));
            Assert.That(firstOrDefaultQuery.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(listQuery.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(pagedListQuery.CorrelationId, Is.EqualTo(correlationId));
        });
    }

    /// <summary>Verifies the expected behavior for the “Request Model Base Preserves Initialized State” scenario.</summary>
    [Test]
    public void RequestModelBase_PreservesInitializedState()
    {
        var createdOn = DateTimeOffset.Parse("2026-06-10T08:00:00+00:00", CultureInfo.InvariantCulture);
        var updatedOn = createdOn.AddMinutes(5);

        var model = new RequestModelBase<int>
        {
            Id = 99,
            CreatedOn = createdOn,
            UpdatedOn = updatedOn,
        };

        Assert.Multiple(() =>
        {
            Assert.That(model.Id, Is.EqualTo(99));
            Assert.That(model.CreatedOn, Is.EqualTo(createdOn));
            Assert.That(model.UpdatedOn, Is.EqualTo(updatedOn));
        });
    }

    /// <summary>Verifies the expected behavior for the “Request Publisher Stores Logger And Dispatches Overridden Members” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task RequestPublisher_StoresLoggerAndDispatchesOverriddenMembers()
    {
        var logger = Substitute.For<ILogger>();
        var publisher = new TestRequestPublisher(logger);
        var query = new TestStringQuery(Guid.NewGuid());
        var command = new TestCommand(Guid.NewGuid());

        var result = await publisher.SendQueryAsync<TestStringQuery, string>(query);
        await publisher.SendCommandAsync(command);

        Assert.Multiple(() =>
        {
            Assert.That(publisher.CapturedLogger, Is.SameAs(logger));
            Assert.That(result, Is.EqualTo("query-result"));
            Assert.That(publisher.LastCommand, Is.SameAs(command));
            Assert.That(publisher.LastQuery, Is.SameAs(query));
        });
    }

    /// <summary>Defines the sample model contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    /// <param name="Name">The name argument.</param>
    private sealed record SampleModel(int Id, string Name);

    /// <summary>Defines the test entity contract and implementation members.</summary>
    private sealed class TestEntity : IEntity<int>
    {
        /// <summary>Gets id.</summary>
        public int Id => throw new NotImplementedException();

        /// <summary>Gets created at.</summary>
        public DateTimeOffset CreatedAt => throw new NotImplementedException();

        /// <summary>Gets updated at.</summary>
        public DateTimeOffset UpdatedAt => throw new NotImplementedException();
    }

    /// <summary>Defines the test specification contract and implementation members.</summary>
    private sealed class TestSpecification : ISpecification<int, TestEntity>
    {
        /// <summary>Gets where.</summary>
        public System.Linq.Expressions.Expression<Func<TestEntity, bool>>? Where => null;

        /// <summary>Gets includes.</summary>
        public IIncludeExpression[] Includes => [];

        /// <summary>Gets filters.</summary>
        public IFilterConditionExpression[] Filters => [];

        /// <summary>Gets sort.</summary>
        public ISortExpression[] Sort => [];
    }

    /// <summary>Defines the test command contract and implementation members.</summary>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestCommand(Guid CorrelationId) : CommandRequest(CorrelationId);

    /// <summary>Defines the test id command contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestIdCommand(int Id, Guid CorrelationId) : IdCommandRequest<int>(Id, CorrelationId);

    /// <summary>Defines the test model command contract and implementation members.</summary>
    /// <param name="Model">The model argument.</param>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestModelCommand(SampleModel Model, Guid CorrelationId) : ModelCommandRequest<int, SampleModel>(Model, CorrelationId);

    /// <summary>Defines the test create command contract and implementation members.</summary>
    /// <param name="Model">The model argument.</param>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestCreateCommand(SampleModel Model, Guid CorrelationId) : CreateCommandRequest<int, SampleModel>(Model, CorrelationId);

    /// <summary>Defines the test delete command contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestDeleteCommand(int Id, Guid CorrelationId) : DeleteByIdCommandRequest<int, TestEntity>(Id, CorrelationId);

    /// <summary>Defines the test update command contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    /// <param name="Model">The model argument.</param>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestUpdateCommand(int Id, SampleModel Model, Guid CorrelationId) : UpdateByIdCommandRequest<int, SampleModel>(Id, Model, CorrelationId);

    /// <summary>Defines the test query contract and implementation members.</summary>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestQuery(Guid CorrelationId) : QueryRequest<TestEntity>(CorrelationId);

    /// <summary>Defines the test string query contract and implementation members.</summary>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestStringQuery(Guid CorrelationId) : QueryRequest<string>(CorrelationId), IQueryRequest<string>;

    /// <summary>Defines the test get by id query contract and implementation members.</summary>
    /// <param name="Id">The id argument.</param>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestGetByIdQuery(int Id, Guid CorrelationId) : GetByIdQueryRequest<int, TestEntity>(Id, CorrelationId);

    /// <summary>Defines the test get first or default query contract and implementation members.</summary>
    /// <param name="Specification">The specification argument.</param>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestGetFirstOrDefaultQuery(ISpecification<int, TestEntity> Specification, Guid CorrelationId)
        : GetFirstOrDefaultQueryRequest<int, TestEntity>(Specification, CorrelationId);

    /// <summary>Defines the test list query contract and implementation members.</summary>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestListQuery(Guid CorrelationId) : ListQueryRequest<SampleModel>(CorrelationId);

    /// <summary>Defines the test paged list query contract and implementation members.</summary>
    /// <param name="CorrelationId">The correlation id argument.</param>
    private sealed record TestPagedListQuery(Guid CorrelationId) : PagedListQueryRequest<SampleModel>(CorrelationId);

    /// <summary>Defines the test request publisher contract and implementation members.</summary>
    /// <param name="logger">The logger argument.</param>
    private sealed class TestRequestPublisher(ILogger logger) : RequestPublisher(logger)
    {
        /// <summary>Gets captured logger.</summary>
        public ILogger CapturedLogger => Logger;

        /// <summary>Gets or sets last command.</summary>
        public ICommandRequest? LastCommand { get; private set; }

        /// <summary>Gets or sets last query.</summary>
        public IQueryRequest<string>? LastQuery { get; private set; }

        /// <inheritdoc />
        /// <param name="query">The query argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;TResult&gt;.</returns>
        public override Task<TResult> SendQueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        {
            LastQuery = query as IQueryRequest<string>;
            return Task.FromResult((TResult)(object)"query-result");
        }

        /// <inheritdoc />
        /// <param name="command">The command argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public override Task SendCommandAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        {
            LastCommand = command;
            return Task.CompletedTask;
        }
    }
}
