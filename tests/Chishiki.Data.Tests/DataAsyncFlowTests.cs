// -----------------------------------------------------------------------------
// File:        DataAsyncFlowTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers data seeding flows, repository extension helpers, and async query paging behavior.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Linq.Expressions;
using Chishiki.Data;
using Chishiki.Data.Abstractions;
using Chishiki.Data.EFCore;
using Chishiki.Data.Models;
using Chishiki.Data.Specifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Data.Tests;

/// <summary>Provides focused tests for async repository helpers, seeding flows, and async query paging.</summary>
[TestFixture]
public sealed class DataAsyncFlowTests
{
    /// <summary>Verifies the expected behavior for the “Repository List Async Wraps Expression In Specification” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task RepositoryListAsyncWrapsExpressionInSpecification()
    {
        var repository = Substitute.For<IReadOnlyRepository<int, TestEntity>>();
        IList<TestEntity> expected = [new() { Id = 1, Name = "Ada" }];
        ISpecification<int, TestEntity>? captured = null;
        Expression<Func<TestEntity, bool>> filter = entity => entity.Name == "Ada";

        _ = repository.ListAsync(Arg.Do<ISpecification<int, TestEntity>>(spec => captured = spec), Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await repository.ListAsync(filter);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.SameAs(expected));
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.Where!.Compile()(expected[0]), Is.True);
        });
    }

    /// <summary>Verifies the expected behavior for the “Unit Of Work List Async Uses Read Only Repository And Disposes It” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task UnitOfWorkListAsyncUsesReadOnlyRepositoryAndDisposesIt()
    {
        var repository = Substitute.For<IReadOnlyRepository<int, TestEntity>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        IList<TestEntity> expected = [new() { Id = 2, Name = "Grace" }];
        Expression<Func<TestEntity, bool>> filter = entity => entity.Id == 2;

        _ = unitOfWork.GetReadOnlyRepository<int, TestEntity>().Returns(repository);
        _ = repository.ListAsync(Arg.Any<ISpecification<int, TestEntity>>(), Arg.Any<CancellationToken>()).Returns(expected);

        var result = await unitOfWork.ListAsync<int, TestEntity>(filter);

        Assert.That(result, Is.SameAs(expected));
        repository.Received(1).Dispose();
    }

    /// <summary>Verifies the expected behavior for the “Repository Paged List Async Wraps Expression In Paged Specification” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task RepositoryPagedListAsyncWrapsExpressionInPagedSpecification()
    {
        var repository = Substitute.For<IReadOnlyRepository<int, TestEntity>>();
        IPagedSpecification<int, TestEntity>? captured = null;
        IPagedList<TestEntity> expected = new PagedList<TestEntity>([], 0, 2, 5);
        Expression<Func<TestEntity, bool>> filter = entity => entity.Score > 10;

        _ = repository.ListPagedAsync(Arg.Do<IPagedSpecification<int, TestEntity>>(spec => captured = spec), Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await repository.ListAsync(filter, pageIndex: 2, pageSize: 5);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.SameAs(expected));
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.PageIndex, Is.EqualTo(2));
            Assert.That(captured.PageSize, Is.EqualTo(5));
            Assert.That(captured.Where, Is.Not.Null);
        });
    }

    /// <summary>Verifies the expected behavior for the “Insert And Delete Repository Extension Helpers Call Expected Repository Methods” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task InsertAndDeleteRepositoryExtensionHelpersCallExpectedRepositoryMethods()
    {
        var repository = Substitute.For<IRepository<int, TestEntity>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var entities = new[]
        {
            new TestEntity { Id = 1, Name = "Ada" },
            new TestEntity { Id = 2, Name = "Grace" },
        };
        _ = unitOfWork.GetRepository<int, TestEntity>().Returns(repository);

        var callbackEntity = default(TestEntity);
        await unitOfWork.InsertMasterDetailAsync<int, TestEntity>(entities[0], (entity, _) =>
        {
            callbackEntity = entity;
            return Task.CompletedTask;
        });
        await unitOfWork.InsertAsync<int, TestEntity>(entities);
        await unitOfWork.DeleteAsync<int, TestEntity>(entities);

        await repository.Received(1).AddAsync(entities[0], Arg.Any<CancellationToken>());
        await repository.Received(1).AddRangeAsync(entities, Arg.Any<CancellationToken>());
        await repository.Received(1).DeleteRangeAsync(entities, Arg.Any<CancellationToken>());
        Assert.That(callbackEntity, Is.SameAs(entities[0]));
    }

    /// <summary>Verifies the expected behavior for the “To Paged List Async Applies Default Ordering By Entity Id” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ToPagedListAsyncAppliesDefaultOrderingByEntityId()
    {
        await using var dbContext = CreateDbContext();
        dbContext.Entities.AddRange(
            new TestEntity { Id = 3, Name = "Three" },
            new TestEntity { Id = 1, Name = "One" },
            new TestEntity { Id = 2, Name = "Two" });
        _ = await dbContext.SaveChangesAsync();

        var result = await dbContext.Entities.ToPagedListAsync<int, TestEntity>(pageSize: 2, pageNumber: 0);

        Assert.That(result.Items.Select(entity => entity.Id), Is.EqualTo([1, 2]));
    }

    /// <summary>Verifies the expected behavior for the “To Paged List With Select Async Projects Paged Items With Index” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ToPagedListWithSelectAsyncProjectsPagedItemsWithIndex()
    {
        await using var dbContext = CreateDbContext();
        dbContext.Entities.AddRange(
            new TestEntity { Id = 10, Name = "Ten" },
            new TestEntity { Id = 20, Name = "Twenty" },
            new TestEntity { Id = 30, Name = "Thirty" });
        _ = await dbContext.SaveChangesAsync();

        var result = await dbContext.Entities
            .OrderBy(entity => entity.Id)
            .ToPagedListWithSelectAsync<int, TestEntity, string>((entity, index) => $"{index}:{entity.Name}", pageSize: 2, pageNumber: 0);

        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Is.EqualTo(["0:Ten", "1:Twenty"]));
            Assert.That(result.TotalCount, Is.EqualTo(3));
            Assert.That(result.TotalPages, Is.EqualTo(2));
        });
    }

    /// <summary>Verifies the expected behavior for the “Data Seeder Seed Data Async Swallows Seed Entities Exception” scenario.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task DataSeederSeedDataAsyncSwallowsSeedEntitiesException()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var logger = Substitute.For<ILogger<DataSeeder>>();
        var sut = new ThrowingDataSeeder(unitOfWork, logger);

        await Assert.DoesNotThrowAsync(async () => await sut.SeedDataAsync());
    }

    /// <summary>Verifies the expected behavior for the “Data Seeder Seed Entity Async Adds Entities And Saves Once” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DataSeederSeedEntityAsyncAddsEntitiesAndSavesOnce()
    {
        var repository = Substitute.For<IRepository<int, SeedEntity>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var logger = Substitute.For<ILogger<DataSeeder>>();
        _ = unitOfWork.GetRepository<int, SeedEntity>().Returns(repository);
        var sut = new TestDataSeeder(unitOfWork, logger);
        var entities = new[]
        {
            new SeedEntity { Id = 1, Name = "Ada" },
            new SeedEntity { Id = 2, Name = "Grace" },
        };

        await sut.SeedEntitiesDirectAsync(entities);

        await repository.Received(1).AddAsync(entities[0], Arg.Any<CancellationToken>());
        await repository.Received(1).AddAsync(entities[1], Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the “Data Seeder Seed Entity Async With Finder Returns Existing And Inserted Entities” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DataSeederSeedEntityAsyncWithFinderReturnsExistingAndInsertedEntities()
    {
        var repository = Substitute.For<IRepository<int, SeedEntity>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var logger = Substitute.For<ILogger<DataSeeder>>();
        _ = unitOfWork.GetRepository<int, SeedEntity>().Returns(repository);
        _ = repository.ListAsync(null, Arg.Any<CancellationToken>()).Returns(
            [new() { Id = 1, Name = "Ada" }]);
        var sut = new TestDataSeeder(unitOfWork, logger);
        var entities = new[]
        {
            new SeedEntity { Id = 1, Name = "Ada" },
            new SeedEntity { Id = 2, Name = "Grace" },
        };

        var result = await sut.SeedEntitiesDirectAsync(entities, (current, incoming) => current.Name == incoming.Name);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.Not.Null);
            var seeded = result!;
            Assert.That(seeded.Select(entity => entity.Id), Is.EqualTo([1, 2]));
            Assert.That(seeded[0].Name, Is.EqualTo("Ada"));
            Assert.That(seeded[1].Name, Is.EqualTo("Grace"));
        });
        await repository.Received(1).AddAsync(
            Arg.Is<SeedEntity>(entity => entity != null && entity.Id == 2),
            Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>Performs the create db context operation using the supplied arguments.</summary>
    /// <returns>The operation result as TestDbContext.</returns>
    private static TestDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new TestDbContext(options);
    }

    /// <summary>Defines the test db context contract and implementation members.</summary>
    /// <param name="options">The options argument.</param>
    private sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
    {
        /// <summary>Gets entities.</summary>
        public DbSet<TestEntity> Entities => Set<TestEntity>();
    }

    /// <summary>Represents a test entity with score and audit fields.</summary>
    public sealed class TestEntity : IEntity<int>
    {
        /// <summary>Gets the entity identifier.</summary>
        public int Id { get; init; }

        /// <summary>Gets the entity name.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Gets the entity score.</summary>
        public int Score { get; init; }

        /// <summary>Gets the entity creation timestamp.</summary>
        public DateTimeOffset CreatedAt { get; init; }

        /// <summary>Gets the entity's most recent update timestamp.</summary>
        public DateTimeOffset UpdatedAt { get; init; }
    }

    /// <summary>Represents an entity used to verify data-seeding behavior.</summary>
    public sealed class SeedEntity : IEntity<int>
    {
        /// <summary>Gets the entity identifier.</summary>
        public int Id { get; init; }

        /// <summary>Gets the entity name.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Gets the entity creation timestamp.</summary>
        public DateTimeOffset CreatedAt { get; init; }

        /// <summary>Gets the entity's most recent update timestamp.</summary>
        public DateTimeOffset UpdatedAt { get; init; }
    }

    /// <summary>Defines the throwing data seeder contract and implementation members.</summary>
    /// <param name="unitOfWork">The unit of work argument.</param>
    /// <param name="logger">The logger argument.</param>
    private sealed class ThrowingDataSeeder(IUnitOfWork unitOfWork, ILogger<DataSeeder> logger) : DataSeeder(unitOfWork, logger)
    {
        /// <inheritdoc />
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task SeedEntitiesAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("boom");
    }

    /// <summary>Defines the test data seeder contract and implementation members.</summary>
    /// <param name="unitOfWork">The unit of work argument.</param>
    /// <param name="logger">The logger argument.</param>
    private sealed class TestDataSeeder(IUnitOfWork unitOfWork, ILogger<DataSeeder> logger) : DataSeeder(unitOfWork, logger)
    {
        /// <inheritdoc />
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        protected override Task SeedEntitiesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <summary>Performs the seed entities direct async operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task SeedEntitiesDirectAsync(IEnumerable<SeedEntity> entities, CancellationToken cancellationToken = default) =>
            SeedEntityAsync<int, SeedEntity>(entities, cancellationToken);

        /// <summary>Performs the seed entities direct async operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        /// <param name="finder">The finder argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;IList&lt;SeedEntity&gt;&gt;.</returns>
        public Task<IList<SeedEntity>> SeedEntitiesDirectAsync(IEnumerable<SeedEntity> entities, Func<SeedEntity, SeedEntity, bool> finder, CancellationToken cancellationToken = default) =>
            SeedEntityAsync<int, SeedEntity>(entities, finder, cancellationToken);
    }
}
