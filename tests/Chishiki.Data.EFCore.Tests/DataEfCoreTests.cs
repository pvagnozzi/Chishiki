// -----------------------------------------------------------------------------
// File:        DataEfCoreTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers focused tests for the Chishiki.Data.EFCore public configuration and persistence helpers.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using Chishiki.Data.Abstractions;
using Chishiki.Data.Audit;
using Chishiki.Data.EFCore.Audit;
using Chishiki.Data.EFCore.Models;
using Chishiki.Data.Models;
using Chishiki.Data.Specifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Chishiki.Data.EFCore.Tests;

/// <summary>Provides focused tests for EF Core configuration helpers and public persistence behavior.</summary>
[TestFixture]
public sealed class DataEfCoreTests
{
    /// <summary>Verifies the expected behavior for the “Get Required Connection String Returns Configured Value” scenario.</summary>
    [Test]
    public void GetRequiredConnectionStringReturnsConfiguredValue()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Main"] = "Host=localhost;Database=test;"
            })
            .Build();

        var result = configuration.GetRequiredConnectionString("Main");

        Assert.That(result, Is.EqualTo("Host=localhost;Database=test;"));
    }

    /// <summary>Verifies the expected behavior for the “Get Required Connection String When Missing Throws Invalid Data Exception” scenario.</summary>
    [Test]
    public void GetRequiredConnectionStringWhenMissingThrowsInvalidDataException()
    {
        IConfiguration configuration = new ConfigurationBuilder().Build();

        Assert.That(() => configuration.GetRequiredConnectionString("Missing"), Throws.TypeOf<InvalidDataException>());
    }

    /// <summary>Verifies the expected behavior for the “Seed Table Async Adds Entities Only When Table Is Empty” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task SeedTableAsyncAddsEntitiesOnlyWhenTableIsEmpty()
    {
        await using var context = CreateDbContext();

        await context.SeedTableAsync(context.RepositoryEntities,
        [
            new RepositoryEntity { Id = 1, Name = "Ada" },
            new RepositoryEntity { Id = 2, Name = "Grace" }
        ]);
        await context.SeedTableAsync(context.RepositoryEntities,
        [
            new RepositoryEntity { Id = 3, Name = "Ignored" }
        ]);

        var result = await context.RepositoryEntities.OrderBy(x => x.Id).ToListAsync();

        Assert.That(result.Select(x => x.Id), Is.EqualTo([1, 2]));
    }

    /// <summary>Verifies the expected behavior for the “Get Changes Returns Inserted Entity Details” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetChangesReturnsInsertedEntityDetails()
    {
        await using var context = CreateDbContext();
        _ = context.RepositoryEntities.Add(new RepositoryEntity { Id = 1, Name = "Ada" });

        var result = context.GetChanges().Single();

        Assert.That(result.Operation, Is.EqualTo(ChangeAction.Inserted));
        Assert.That(result.EntityId, Is.EqualTo("1"));
        Assert.That(result.Properties.Any(property => property.PropertyName == nameof(RepositoryEntity.Name) && Equals(property.NewValue, "Ada")), Is.True);
    }

    /// <summary>Verifies the expected behavior for the “Get Changes Returns Updated And Deleted Entity Details” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetChangesReturnsUpdatedAndDeletedEntityDetails()
    {
        await using var context = CreateDbContext();
        _ = context.RepositoryEntities.Add(new RepositoryEntity { Id = 1, Name = "Ada" });
        _ = await context.SaveChangesAsync();

        var existing = await context.RepositoryEntities.SingleAsync();
        existing.Name = "Grace";

        var updated = context.GetChanges().Single();
        Assert.That(updated.Operation, Is.EqualTo(ChangeAction.Updated));
        Assert.That(updated.Properties.Any(property => property.PropertyName == nameof(RepositoryEntity.Name)), Is.True);

        _ = context.Remove(existing);

        var deleted = context.GetChanges().Single(change => change.Operation == ChangeAction.Deleted);
        Assert.That(deleted.EntityId, Is.EqualTo("1"));
    }

    /// <summary>Verifies the expected behavior for the “Set Guid Base Entity Configures Primary Key And Required Audit Properties” scenario.</summary>
    [Test]
    public void SetGuidBaseEntityConfiguresPrimaryKeyAndRequiredAuditProperties()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(AuditedEntity));

        Assert.That(entityType, Is.Not.Null);
        Assert.That(entityType!.FindPrimaryKey()!.Properties.Select(x => x.Name), Is.EqualTo([nameof(EFBaseEntity<>.Id)]));
        Assert.That(entityType.FindProperty(name: nameof(EFBaseEntity<>.Id))!.GetMaxLength(), Is.EqualTo(64));
        Assert.That(entityType.FindProperty(nameof(EFBaseEntity<Guid>.CreatedAt))!.IsNullable, Is.False);
        Assert.That(entityType.FindProperty(nameof(EFBaseEntity<Guid>.UpdatedAt))!.IsNullable, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Add EF Unit Of Work Factory Registers Scoped Unit Of Work That Persists Entities” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task AddEFUnitOfWorkFactoryRegistersScopedUnitOfWorkThatPersistsEntities()
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        _ = services.AddLogging();
        _ = services.AddDbContextFactory<TestDbContext>(options => options.UseInMemoryDatabase(databaseName));
        _ = services.AddEFUnitOfWorkFactory<TestDbContext>();

        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var repository = unitOfWork.GetRepository<int, RepositoryEntity>();
            await repository.AddAsync(new RepositoryEntity { Id = 10, Name = "Persisted" });
            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationScope = provider.CreateAsyncScope();
        var verificationUnitOfWork = verificationScope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var verificationRepository = verificationUnitOfWork.GetReadOnlyRepository<int, RepositoryEntity>();
        var result = await verificationRepository.GetByIdAsync(10);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("Persisted"));
    }

    /// <summary>Verifies the expected behavior for the “Add EF Repository Mapper Allows Custom Repository Resolution” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task AddEFRepositoryMapperAllowsCustomRepositoryResolution()
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        _ = services.AddLogging();
        _ = services.AddDbContextFactory<TestDbContext>(options => options.UseInMemoryDatabase(databaseName));
        _ = services.AddEFRepositoryMapper([typeof(CustomMappedRepository).Assembly]);
        _ = services.AddEFUnitOfWorkFactory<TestDbContext>();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var repository = unitOfWork.GetRepository<int, MappedEntity>();

        Assert.That(repository.GetType(), Is.EqualTo(typeof(CustomMappedRepository)));
    }

    /// <summary>Verifies the expected behavior for the “To Entity Audit And Deserialize Property Audit Round Trip Change Data” scenario.</summary>
    [Test]
    public void ToEntityAuditAndDeserializePropertyAuditRoundTripChangeData()
    {
        var change = new EntityChange(
            typeof(RepositoryEntity).FullName!,
            "15",
            ChangeAction.Updated,
            [new PropertyChange("Name", "Before", "After")]);

        var audit = change.ToEntityAudit<TestEntityAudit>(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var properties = audit.Properties.DeserializePropertyAudit();

        Assert.That(audit.EntityName, Is.EqualTo(typeof(RepositoryEntity).FullName));
        Assert.That(audit.EntityId, Is.EqualTo("15"));
        Assert.That(audit.Action, Is.EqualTo(ChangeAction.Updated));
        Assert.That(properties, Has.Length.EqualTo(1));
        Assert.That(properties[0].PropertyName, Is.EqualTo("Name"));
        Assert.That(properties[0].OldValue, Is.EqualTo("Before"));
        Assert.That(properties[0].NewValue, Is.EqualTo("After"));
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
        /// <summary>Gets repository entities.</summary>
        public DbSet<RepositoryEntity> RepositoryEntities => Set<RepositoryEntity>();

        /// <summary>Gets mapped entities.</summary>
        public DbSet<MappedEntity> MappedEntities => Set<MappedEntity>();

        /// <summary>Gets audited entities.</summary>
        public DbSet<AuditedEntity> AuditedEntities => Set<AuditedEntity>();

        /// <inheritdoc />
        /// <param name="modelBuilder">The model builder argument.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            _ = modelBuilder.Entity<RepositoryEntity>();
            _ = modelBuilder.Entity<MappedEntity>();
            _ = modelBuilder.Entity<AuditedEntity>(builder => builder.SetGuidBaseEntity());
        }
    }

    /// <summary>Defines the repository entity contract and implementation members.</summary>
    private sealed class RepositoryEntity : IEntity<int>
    {
        /// <summary>Gets or sets id.</summary>
        public int Id { get; set; }
        /// <summary>Gets or sets name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets created at.</summary>
        public DateTimeOffset CreatedAt { get; set; }
        /// <summary>Gets or sets updated at.</summary>
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>Defines the mapped entity contract and implementation members.</summary>
    private sealed class MappedEntity : IEntity<int>
    {
        /// <summary>Gets or sets id.</summary>
        public int Id { get; set; }
        /// <summary>Gets or sets name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets created at.</summary>
        public DateTimeOffset CreatedAt { get; set; }
        /// <summary>Gets or sets updated at.</summary>
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>Defines the audited entity contract and implementation members.</summary>
    private sealed class AuditedEntity : EFBaseEntity<Guid>
    {
        /// <summary>Gets or sets name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>Defines the test entity audit contract and implementation members.</summary>
    private sealed class TestEntityAudit : EntityAudit
    {
        /// <summary>Initializes a new TestEntityAudit instance with the supplied dependencies.</summary>
        public TestEntityAudit() : base(Guid.Empty, string.Empty, string.Empty, ChangeAction.Inserted, string.Empty)
        {
        }
    }

    /// <summary>Defines the custom mapped repository contract and implementation members.</summary>
    /// <param name="context">The context argument.</param>
    /// <param name="logger">The logger argument.</param>
    private sealed class CustomMappedRepository(DbContext context, Microsoft.Extensions.Logging.ILogger logger) : IRepository<int, MappedEntity>
    {
        /// <summary>Performs the as query operation using the supplied arguments.</summary>
        /// <returns>The operation result as IQueryable&lt;MappedEntity&gt;.</returns>
        public IQueryable<MappedEntity> AsQuery() => context.Set<MappedEntity>().AsQueryable();

        /// <summary>Performs the get by id async operation using the supplied arguments.</summary>
        /// <param name="key">The key argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;MappedEntity?&gt;.</returns>
        public Task<MappedEntity?> GetByIdAsync(int key, CancellationToken cancellationToken = default) => context.Set<MappedEntity>().FindAsync([key], cancellationToken).AsTask();

        /// <summary>Performs the first or default async operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;MappedEntity?&gt;.</returns>
        public Task<MappedEntity?> FirstOrDefaultAsync(ISpecification<int, MappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the single or default async operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;MappedEntity?&gt;.</returns>
        public Task<MappedEntity?> SingleOrDefaultAsync(ISpecification<int, MappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the list async operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;IList&lt;MappedEntity&gt;&gt;.</returns>
        public Task<IList<MappedEntity>> ListAsync(ISpecification<int, MappedEntity>? specification = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the list paged async operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;IPagedList&lt;MappedEntity&gt;&gt;.</returns>
        public Task<IPagedList<MappedEntity>> ListPagedAsync(IPagedSpecification<int, MappedEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the get by id operation using the supplied arguments.</summary>
        /// <param name="key">The key argument.</param>
        /// <returns>The operation result as MappedEntity?.</returns>
        public MappedEntity? GetById(int key) => context.Set<MappedEntity>().Find(key);

        /// <summary>Performs the first or default operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <returns>The operation result as MappedEntity?.</returns>
        public MappedEntity? FirstOrDefault(ISpecification<int, MappedEntity> specification) => throw new NotImplementedException();

        /// <summary>Performs the single or default operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <returns>The operation result as MappedEntity?.</returns>
        public MappedEntity? SingleOrDefault(ISpecification<int, MappedEntity> specification) => throw new NotImplementedException();

        /// <summary>Performs the list operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <returns>The operation result as IList&lt;MappedEntity&gt;.</returns>
        public IList<MappedEntity> List(ISpecification<int, MappedEntity>? specification = null) => throw new NotImplementedException();

        /// <summary>Performs the list paged operation using the supplied arguments.</summary>
        /// <param name="specification">The specification argument.</param>
        /// <returns>The operation result as IPagedList&lt;MappedEntity&gt;.</returns>
        public IPagedList<MappedEntity> ListPaged(IPagedSpecification<int, MappedEntity> specification) => throw new NotImplementedException();

        /// <summary>Performs the add async operation using the supplied arguments.</summary>
        /// <param name="entity">The entity argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task AddAsync(MappedEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the update async operation using the supplied arguments.</summary>
        /// <param name="entity">The entity argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task UpdateAsync(MappedEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the delete async operation using the supplied arguments.</summary>
        /// <param name="entity">The entity argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task DeleteAsync(MappedEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the delete by id async operation using the supplied arguments.</summary>
        /// <param name="id">The id argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the add range async operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task AddRangeAsync(IEnumerable<MappedEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the update range async operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task UpdateRangeAsync(IEnumerable<MappedEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the delete range async operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task DeleteRangeAsync(IEnumerable<MappedEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the delete range by id async operation using the supplied arguments.</summary>
        /// <param name="ids">The ids argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task.</returns>
        public Task DeleteRangeByIdAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>Performs the add operation using the supplied arguments.</summary>
        /// <param name="entity">The entity argument.</param>
        public void Add(MappedEntity entity) => throw new NotImplementedException();

        /// <summary>Performs the update operation using the supplied arguments.</summary>
        /// <param name="entity">The entity argument.</param>
        public void Update(MappedEntity entity) => throw new NotImplementedException();

        /// <summary>Performs the delete operation using the supplied arguments.</summary>
        /// <param name="entity">The entity argument.</param>
        public void Delete(MappedEntity entity) => throw new NotImplementedException();

        /// <summary>Performs the delete by id operation using the supplied arguments.</summary>
        /// <param name="id">The id argument.</param>
        public void DeleteById(int id) => throw new NotImplementedException();

        /// <summary>Performs the add range operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        public void AddRange(IEnumerable<MappedEntity> entities) => throw new NotImplementedException();

        /// <summary>Performs the update range operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        public void UpdateRange(IEnumerable<MappedEntity> entities) => throw new NotImplementedException();

        /// <summary>Performs the delete range operation using the supplied arguments.</summary>
        /// <param name="entities">The entities argument.</param>
        public void DeleteRange(IEnumerable<MappedEntity> entities) => throw new NotImplementedException();

        /// <summary>Performs the delete range by id operation using the supplied arguments.</summary>
        /// <param name="ids">The ids argument.</param>
        public void DeleteRangeById(IEnumerable<int> ids) => throw new NotImplementedException();

        /// <summary>Performs the dispose operation using the supplied arguments.</summary>
        public void Dispose() => GC.KeepAlive(logger);
    }
}
