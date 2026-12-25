// -----------------------------------------------------------------------------
// File:        DataEfCoreInfrastructureTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers EF Core repository internals, base-entity helpers, and design-time factory behavior.
// Created:     2026-06-10
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Data.Abstractions;
using Chishiki.Data.EFCore.Models;
using Chishiki.Data.Models;
using Chishiki.Data.Specifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Data.EFCore.Tests;

/// <summary>Provides focused tests for EF Core infrastructure internals and public model helpers.</summary>
[TestFixture]
public sealed class DataEfCoreInfrastructureTests
{
    /// <summary>Verifies that internal ef core repository supports async crud operations.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task InternalEfCoreRepositorySupportsAsyncCrudOperations()
    {
        await using var context = CreateDbContext();
        var repository = CreateMutableRepository(context);

        await repository.AddAsync(new RepositoryEntity { Id = 1, Name = "Ada" });
        await repository.AddRangeAsync([new RepositoryEntity { Id = 2, Name = "Grace" }]);
        _ = await context.SaveChangesAsync();

        var first = await repository.GetByIdAsync(1);
        Assert.That(first, Is.Not.Null);

        context.ChangeTracker.Clear();
        await repository.UpdateAsync(new RepositoryEntity { Id = 1, Name = "Updated Ada" });
        await repository.DeleteByIdAsync(2);
        _ = await context.SaveChangesAsync();

        var remaining = await repository.ListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(first!.Name, Is.EqualTo("Ada"));
            Assert.That(remaining.Select(entity => entity.Id), Is.EqualTo([1]));
            Assert.That(remaining[0].Name, Is.EqualTo("Updated Ada"));
        });
    }

    /// <summary>Verifies that internal ef core repository supports sync crud and delete range by id operations.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task InternalEfCoreRepositorySupportsSyncCrudAndDeleteRangeByIdOperations()
    {
        await using var context = CreateDbContext();
        var repository = CreateMutableRepository(context);

        repository.Add(new RepositoryEntity { Id = 10, Name = "One" });
        repository.AddRange(
        [
            new RepositoryEntity { Id = 11, Name = "Two" },
            new RepositoryEntity { Id = 12, Name = "Three" }
        ]);
        _ = await context.SaveChangesAsync();

        context.ChangeTracker.Clear();
        repository.Update(new RepositoryEntity { Id = 10, Name = "Updated" });
        repository.DeleteRangeById([11, 12]);
        _ = await context.SaveChangesAsync();

        var entity = repository.GetById(10);
        var items = repository.List();

        Assert.Multiple(() =>
        {
            Assert.That(entity, Is.Not.Null);
            Assert.That(entity!.Name, Is.EqualTo("Updated"));
            Assert.That(items.Select(item => item.Id), Is.EqualTo([10]));
        });
    }

    /// <summary>Verifies that internal ef core read only repository applies specifications and paging.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task InternalEfCoreReadOnlyRepositoryAppliesSpecificationsAndPaging()
    {
        await using var context = CreateDbContext();
        context.RepositoryEntities.AddRange(
            new RepositoryEntity { Id = 1, Name = "Charlie" },
            new RepositoryEntity { Id = 2, Name = "Ada" },
            new RepositoryEntity { Id = 3, Name = "Grace" });
        _ = await context.SaveChangesAsync();

        var repository = CreateReadOnlyRepository(context);
        var specification = new Specification<int, RepositoryEntity>(
            entity => entity.Id >= 2,
            sortExpressions: [new SortExpression(nameof(RepositoryEntity.Name))]);
        var pagedSpecification = new PagedSpecification<int, RepositoryEntity>(
            entity => entity.Id >= 1,
            sortExpressions: [new SortExpression(nameof(RepositoryEntity.Name))],
            pageIndex: 0,
            pageSize: 2);

        var first = await repository.FirstOrDefaultAsync(specification);
        var single = repository.SingleOrDefault(new Specification<int, RepositoryEntity>(entity => entity.Id == 2));
        var list = repository.List(specification);
        var paged = await repository.ListPagedAsync(pagedSpecification);
        repository.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null);
            Assert.That(first!.Name, Is.EqualTo("Ada"));
            Assert.That(single, Is.Not.Null);
            Assert.That(single!.Id, Is.EqualTo(2));
            Assert.That(list.Select(entity => entity.Name), Is.EqualTo(["Ada", "Grace"]));
            Assert.That(paged.Items.Select(entity => entity.Name), Is.EqualTo(["Ada", "Charlie"]));
        });
    }

    /// <summary>Verifies that internal ef core repository factory returns mapped repository or falls back when activation fails.</summary>
    [Test]
    public void InternalEfCoreRepositoryFactoryReturnsMappedRepositoryOrFallsBackWhenActivationFails()
    {
        using var context = CreateDbContext();
        var loggerFactory = CreateLoggerFactory();

        var successfulMapper = new RepositoryMapper();
        _ = successfulMapper.Register(typeof(FactoryMappedRepository));
        var successfulFactory = CreateRepositoryFactory(successfulMapper, loggerFactory, context);
        var successfulRepository = successfulFactory.CreateRepository<int, FactoryMappedEntity>();

        var failingMapper = new RepositoryMapper();
        _ = failingMapper.Register(typeof(BadFactoryMappedRepository));
        var failingFactory = CreateRepositoryFactory(failingMapper, loggerFactory, context);
        var fallbackRepository = failingFactory.CreateRepository<int, BadFactoryMappedEntity>();

        Assert.Multiple(() =>
        {
            Assert.That(successfulRepository.GetType(), Is.EqualTo(typeof(FactoryMappedRepository)));
            Assert.That(fallbackRepository.GetType().Name, Is.EqualTo("EFCoreRepository`2"));
        });
    }

    /// <summary>Verifies that internal ef core unit of work creates repositories and persists changes.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task InternalEfCoreUnitOfWorkCreatesRepositoriesAndPersistsChanges()
    {
        await using var context = CreateDbContext();
        var loggerFactory = CreateLoggerFactory();
        var repositoryMapper = new RepositoryMapper();
        var unitOfWork = CreateUnitOfWork(context, repositoryMapper, loggerFactory);

        var repository = unitOfWork.GetRepository<int, RepositoryEntity>();
        await repository.AddAsync(new RepositoryEntity { Id = 21, Name = "Persisted" });
        await unitOfWork.SaveChangesAsync();

        var verification = unitOfWork.GetReadOnlyRepository<int, RepositoryEntity>();
        var entity = await verification.GetByIdAsync(21);
        unitOfWork.Dispose();

        Assert.That(entity, Is.Not.Null);
        Assert.That(entity!.Name, Is.EqualTo("Persisted"));
    }

    /// <summary>Verifies that ef base entity helpers configure model and set fluent values.</summary>
    [Test]
    public void EfBaseEntityHelpersConfigureModelAndSetFluentValues()
    {
        var modelBuilder = new ModelBuilder();
        _ = modelBuilder.Configure<Guid, AuditedEntity>("audited_entities", builder => builder.Property(entity => entity.Name).HasMaxLength(32));
        var entityType = modelBuilder.Model.FindEntityType(typeof(AuditedEntity));

        var createdOn = DateTimeOffset.Parse("2026-06-10T12:00:00+00:00", System.Globalization.CultureInfo.InvariantCulture);
        var updatedOn = createdOn.AddMinutes(5);
        var entity = new AuditedEntity()
            .WithId(Guid.Parse("11111111-1111-1111-1111-111111111111"))
            .WithCreatedAt(createdOn)
            .WithUpdatedAt(updatedOn);

        var sameId = new AuditedEntity().WithId(entity.Id);
        var guidEntity = new EFGuidEntity();
        var stringEntity = new EFStringEntity();

        Assert.Multiple(() =>
        {
            Assert.That(entityType, Is.Not.Null);
            Assert.That(entityType!.GetTableName(), Is.EqualTo("audited_entities"));
            Assert.That(entityType!.FindProperty(nameof(AuditedEntity.Name))!.GetMaxLength(), Is.EqualTo(32));
            Assert.That(entity.CreatedAt, Is.EqualTo(createdOn));
            Assert.That(entity.UpdatedAt, Is.EqualTo(updatedOn));
            Assert.That(entity.Equals(sameId), Is.True);
            Assert.That(entity.GetHashCode(), Is.EqualTo(entity.Id.GetHashCode()));
            Assert.That(guidEntity.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(stringEntity.Id, Is.Not.Null.And.Not.Empty);
            Assert.That(stringEntity.Id.Length, Is.GreaterThan(0));
        });
    }

    /// <summary>Verifies that design time db context factory uses default or explicit connection string.</summary>
    [Test]
    public void DesignTimeDbContextFactoryUsesDefaultOrExplicitConnectionString()
    {
        var factoryWithDefault = new TestDesignTimeDbContextFactory(string.Empty, "DefaultConnection");
        var defaultContext = factoryWithDefault.CreateDbContext([]);

        var factoryWithExplicit = new TestDesignTimeDbContextFactory("ExplicitConnection", "DefaultConnection");
        var explicitContext = factoryWithExplicit.CreateDbContext([]);

        Assert.Multiple(() =>
        {
            Assert.That(factoryWithDefault.UsedConnectionString, Is.EqualTo("DefaultConnection"));
            Assert.That(factoryWithExplicit.UsedConnectionString, Is.EqualTo("ExplicitConnection"));
            Assert.That(defaultContext, Is.Not.Null);
            Assert.That(explicitContext, Is.Not.Null);
        });
    }

    /// <summary>Creates db context.</summary>
    /// <returns>The result of the operation.</returns>
    private static TestDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestDbContext(options);
    }

    /// <summary>Creates logger factory.</summary>
    /// <returns>The result of the operation.</returns>
    private static ILoggerFactory CreateLoggerFactory()
    {
        var loggerFactory = Substitute.For<ILoggerFactory>();
        _ = loggerFactory.CreateLogger(Arg.Any<string>()).Returns(NullLogger.Instance);
        return loggerFactory;
    }

    /// <summary>Creates read only repository.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The result of the operation.</returns>
    private static IReadOnlyRepository<int, RepositoryEntity> CreateReadOnlyRepository(TestDbContext context)
    {
        var type = typeof(ConfigurationExtensions).Assembly
            .GetType("Chishiki.Data.EFCore.EFCoreReadOnlyRepository`2", throwOnError: true)!
            .MakeGenericType(typeof(int), typeof(RepositoryEntity));

        return (IReadOnlyRepository<int, RepositoryEntity>)Activator.CreateInstance(type, context, NullLogger.Instance)!;
    }

    /// <summary>Creates mutable repository.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The result of the operation.</returns>
    private static IRepository<int, RepositoryEntity> CreateMutableRepository(TestDbContext context)
    {
        var type = typeof(ConfigurationExtensions).Assembly
            .GetType("Chishiki.Data.EFCore.EFCoreRepository`2", throwOnError: true)!
            .MakeGenericType(typeof(int), typeof(RepositoryEntity));

        return (IRepository<int, RepositoryEntity>)Activator.CreateInstance(type, context, NullLogger.Instance)!;
    }

    /// <summary>Creates repository factory.</summary>
    /// <param name="repositoryMapper">The repository mapper.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="context">The context.</param>
    /// <returns>The result of the operation.</returns>
    private static IRepositoryFactory CreateRepositoryFactory(IRepositoryMapper repositoryMapper, ILoggerFactory loggerFactory, DbContext context)
    {
        var type = typeof(ConfigurationExtensions).Assembly
            .GetType("Chishiki.Data.EFCore.EfCoreRepositoryFactory", throwOnError: true)!;

        return (IRepositoryFactory)Activator.CreateInstance(type, repositoryMapper, loggerFactory, context)!;
    }

    /// <summary>Creates unit of work.</summary>
    /// <param name="context">The context.</param>
    /// <param name="repositoryMapper">The repository mapper.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <returns>The result of the operation.</returns>
    private static IUnitOfWork CreateUnitOfWork(DbContext context, IRepositoryMapper repositoryMapper, ILoggerFactory loggerFactory)
    {
        var type = typeof(ConfigurationExtensions).Assembly
            .GetType("Chishiki.Data.EFCore.EFCoreUnitOfWork", throwOnError: true)!;

        return (IUnitOfWork)Activator.CreateInstance(type, context, repositoryMapper, loggerFactory)!;
    }

    /// <summary>Provides test support for test db context.</summary>
    private sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
    {
        /// <summary>Sets .</summary>
        /// <returns>The result of the operation.</returns>
        public DbSet<RepositoryEntity> RepositoryEntities => Set<RepositoryEntity>();
        /// <summary>Sets .</summary>
        /// <returns>The result of the operation.</returns>
        public DbSet<FactoryMappedEntity> FactoryMappedEntities => Set<FactoryMappedEntity>();
        /// <summary>Sets .</summary>
        /// <returns>The result of the operation.</returns>
        public DbSet<BadFactoryMappedEntity> BadFactoryMappedEntities => Set<BadFactoryMappedEntity>();
        /// <summary>Sets .</summary>
        /// <returns>The result of the operation.</returns>
        public DbSet<AuditedEntity> AuditedEntities => Set<AuditedEntity>();

        /// <summary>Performs on model creating.</summary>
        /// <param name="modelBuilder">The model builder.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            _ = modelBuilder.Entity<RepositoryEntity>();
            _ = modelBuilder.Entity<FactoryMappedEntity>();
            _ = modelBuilder.Entity<BadFactoryMappedEntity>();
            _ = modelBuilder.Entity<AuditedEntity>(builder => builder.SetGuidBaseEntity());
        }
    }

    /// <summary>Provides test support for repository entity.</summary>
    public sealed class RepositoryEntity : IEntity<int>
    {
        /// <summary>Gets or sets the id.</summary>
        public int Id { get; set; }
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets the created at.</summary>
        public DateTimeOffset CreatedAt { get; set; }
        /// <summary>Gets or sets the updated at.</summary>
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>Provides test support for factory mapped entity.</summary>
    public sealed class FactoryMappedEntity : IEntity<int>
    {
        /// <summary>Gets or sets the id.</summary>
        public int Id { get; set; }
        /// <summary>Gets or sets the created at.</summary>
        public DateTimeOffset CreatedAt { get; set; }
        /// <summary>Gets or sets the updated at.</summary>
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>Provides test support for bad factory mapped entity.</summary>
    public sealed class BadFactoryMappedEntity : IEntity<int>
    {
        /// <summary>Gets or sets the id.</summary>
        public int Id { get; set; }
        /// <summary>Gets or sets the created at.</summary>
        public DateTimeOffset CreatedAt { get; set; }
        /// <summary>Gets or sets the updated at.</summary>
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>Provides test support for factory mapped repository.</summary>
    private sealed class FactoryMappedRepository(DbContext context, ILogger logger) : IRepository<int, FactoryMappedEntity>
    {
        /// <summary>Performs as query.</summary>
        /// <returns>The result of the operation.</returns>
        public IQueryable<FactoryMappedEntity> AsQuery() => context.Set<FactoryMappedEntity>().AsQueryable();
        /// <summary>Gets by id async.</summary>
        /// <param name="key">The key.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<FactoryMappedEntity?> GetByIdAsync(int key, CancellationToken cancellationToken = default) => context.Set<FactoryMappedEntity>().FindAsync([key], cancellationToken).AsTask();
        /// <summary>Performs first or default async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<FactoryMappedEntity?> FirstOrDefaultAsync(ISpecification<int, FactoryMappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs single or default async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<FactoryMappedEntity?> SingleOrDefaultAsync(ISpecification<int, FactoryMappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs list async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<IList<FactoryMappedEntity>> ListAsync(ISpecification<int, FactoryMappedEntity>? specification = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs list paged async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<IPagedList<FactoryMappedEntity>> ListPagedAsync(IPagedSpecification<int, FactoryMappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Gets by id.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The result of the operation.</returns>
        public FactoryMappedEntity? GetById(int key) => context.Set<FactoryMappedEntity>().Find(key);
        /// <summary>Performs first or default.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public FactoryMappedEntity? FirstOrDefault(ISpecification<int, FactoryMappedEntity> specification) => throw new NotImplementedException();
        /// <summary>Performs single or default.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public FactoryMappedEntity? SingleOrDefault(ISpecification<int, FactoryMappedEntity> specification) => throw new NotImplementedException();
        /// <summary>Performs list.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public IList<FactoryMappedEntity> List(ISpecification<int, FactoryMappedEntity>? specification = null) => throw new NotImplementedException();
        /// <summary>Performs list paged.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public IPagedList<FactoryMappedEntity> ListPaged(IPagedSpecification<int, FactoryMappedEntity> specification) => throw new NotImplementedException();
        /// <summary>Performs add async.</summary>
        /// <param name="entity">The entity.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task AddAsync(FactoryMappedEntity entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs update async.</summary>
        /// <param name="entity">The entity.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task UpdateAsync(FactoryMappedEntity entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs delete async.</summary>
        /// <param name="entity">The entity.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteAsync(FactoryMappedEntity entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs delete by id async.</summary>
        /// <param name="id">The id.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs add range async.</summary>
        /// <param name="entities">The entities.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task AddRangeAsync(IEnumerable<FactoryMappedEntity> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs update range async.</summary>
        /// <param name="entities">The entities.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task UpdateRangeAsync(IEnumerable<FactoryMappedEntity> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs delete range async.</summary>
        /// <param name="entities">The entities.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteRangeAsync(IEnumerable<FactoryMappedEntity> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs delete range by id async.</summary>
        /// <param name="ids">The ids.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteRangeByIdAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>Performs add.</summary>
        /// <param name="entity">The entity.</param>
        public void Add(FactoryMappedEntity entity) { }
        /// <summary>Performs update.</summary>
        /// <param name="entity">The entity.</param>
        public void Update(FactoryMappedEntity entity) { }
        /// <summary>Performs delete.</summary>
        /// <param name="entity">The entity.</param>
        public void Delete(FactoryMappedEntity entity) { }
        /// <summary>Performs delete by id.</summary>
        /// <param name="id">The id.</param>
        public void DeleteById(int id) { }
        /// <summary>Performs add range.</summary>
        /// <param name="entities">The entities.</param>
        public void AddRange(IEnumerable<FactoryMappedEntity> entities) { }
        /// <summary>Performs update range.</summary>
        /// <param name="entities">The entities.</param>
        public void UpdateRange(IEnumerable<FactoryMappedEntity> entities) { }
        /// <summary>Performs delete range.</summary>
        /// <param name="entities">The entities.</param>
        public void DeleteRange(IEnumerable<FactoryMappedEntity> entities) { }
        /// <summary>Performs delete range by id.</summary>
        /// <param name="ids">The ids.</param>
        public void DeleteRangeById(IEnumerable<int> ids) { }
        /// <summary>Disposes .</summary>
        public void Dispose() => GC.KeepAlive(logger);
    }

    /// <summary>Provides test support for bad factory mapped repository.</summary>
    private sealed class BadFactoryMappedRepository : IRepository<int, BadFactoryMappedEntity>
    {
        /// <summary>Performs as query.</summary>
        /// <returns>The result of the operation.</returns>
        public IQueryable<BadFactoryMappedEntity> AsQuery() => throw new NotImplementedException();
        /// <summary>Gets by id async.</summary>
        /// <param name="key">The key.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<BadFactoryMappedEntity?> GetByIdAsync(int key, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs first or default async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<BadFactoryMappedEntity?> FirstOrDefaultAsync(ISpecification<int, BadFactoryMappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs single or default async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<BadFactoryMappedEntity?> SingleOrDefaultAsync(ISpecification<int, BadFactoryMappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs list async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<IList<BadFactoryMappedEntity>> ListAsync(ISpecification<int, BadFactoryMappedEntity>? specification = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs list paged async.</summary>
        /// <param name="specification">The specification.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation result.</returns>
        public Task<IPagedList<BadFactoryMappedEntity>> ListPagedAsync(IPagedSpecification<int, BadFactoryMappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Gets by id.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The result of the operation.</returns>
        public BadFactoryMappedEntity? GetById(int key) => throw new NotImplementedException();
        /// <summary>Performs first or default.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public BadFactoryMappedEntity? FirstOrDefault(ISpecification<int, BadFactoryMappedEntity> specification) => throw new NotImplementedException();
        /// <summary>Performs single or default.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public BadFactoryMappedEntity? SingleOrDefault(ISpecification<int, BadFactoryMappedEntity> specification) => throw new NotImplementedException();
        /// <summary>Performs list.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public IList<BadFactoryMappedEntity> List(ISpecification<int, BadFactoryMappedEntity>? specification = null) => throw new NotImplementedException();
        /// <summary>Performs list paged.</summary>
        /// <param name="specification">The specification.</param>
        /// <returns>The result of the operation.</returns>
        public IPagedList<BadFactoryMappedEntity> ListPaged(IPagedSpecification<int, BadFactoryMappedEntity> specification) => throw new NotImplementedException();
        /// <summary>Performs add async.</summary>
        /// <param name="entity">The entity.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task AddAsync(BadFactoryMappedEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs update async.</summary>
        /// <param name="entity">The entity.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task UpdateAsync(BadFactoryMappedEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs delete async.</summary>
        /// <param name="entity">The entity.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteAsync(BadFactoryMappedEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs delete by id async.</summary>
        /// <param name="id">The id.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs add range async.</summary>
        /// <param name="entities">The entities.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task AddRangeAsync(IEnumerable<BadFactoryMappedEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs update range async.</summary>
        /// <param name="entities">The entities.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task UpdateRangeAsync(IEnumerable<BadFactoryMappedEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs delete range async.</summary>
        /// <param name="entities">The entities.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteRangeAsync(IEnumerable<BadFactoryMappedEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs delete range by id async.</summary>
        /// <param name="ids">The ids.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task DeleteRangeByIdAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        /// <summary>Performs add.</summary>
        /// <param name="entity">The entity.</param>
        public void Add(BadFactoryMappedEntity entity) => throw new NotImplementedException();
        /// <summary>Performs update.</summary>
        /// <param name="entity">The entity.</param>
        public void Update(BadFactoryMappedEntity entity) => throw new NotImplementedException();
        /// <summary>Performs delete.</summary>
        /// <param name="entity">The entity.</param>
        public void Delete(BadFactoryMappedEntity entity) => throw new NotImplementedException();
        /// <summary>Performs delete by id.</summary>
        /// <param name="id">The id.</param>
        public void DeleteById(int id) => throw new NotImplementedException();
        /// <summary>Performs add range.</summary>
        /// <param name="entities">The entities.</param>
        public void AddRange(IEnumerable<BadFactoryMappedEntity> entities) => throw new NotImplementedException();
        /// <summary>Performs update range.</summary>
        /// <param name="entities">The entities.</param>
        public void UpdateRange(IEnumerable<BadFactoryMappedEntity> entities) => throw new NotImplementedException();
        /// <summary>Performs delete range.</summary>
        /// <param name="entities">The entities.</param>
        public void DeleteRange(IEnumerable<BadFactoryMappedEntity> entities) => throw new NotImplementedException();
        /// <summary>Performs delete range by id.</summary>
        /// <param name="ids">The ids.</param>
        public void DeleteRangeById(IEnumerable<int> ids) => throw new NotImplementedException();
        /// <summary>Disposes .</summary>
        public void Dispose() { }
    }

    /// <summary>Provides test support for audited entity.</summary>
    private sealed class AuditedEntity : EFBaseEntity<Guid>
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>Provides test support for test design time db context factory.</summary>
    private sealed class TestDesignTimeDbContextFactory(string connectionString, string defaultConnectionString)
        : DesignTimeDbContextFactory<TestDbContext>(connectionString, defaultConnectionString)
    {
        /// <summary>Gets or sets the used connection string.</summary>
        public string? UsedConnectionString { get; private set; }

        /// <summary>Builds db context options builder.</summary>
        /// <param name="builder">The builder.</param>
        /// <param name="connectionString">The connection string.</param>
        /// <returns>The result of the operation.</returns>
        protected override DbContextOptionsBuilder<TestDbContext> BuildDbContextOptionsBuilder(DbContextOptionsBuilder<TestDbContext> builder, string connectionString)
        {
            UsedConnectionString = connectionString;
            return builder.UseInMemoryDatabase(Guid.NewGuid().ToString());
        }

        /// <summary>Creates db context.</summary>
        /// <param name="options">The options.</param>
        /// <returns>The result of the operation.</returns>
        protected override TestDbContext CreateDbContext(DbContextOptions<TestDbContext> options) => new(options);
    }
}
