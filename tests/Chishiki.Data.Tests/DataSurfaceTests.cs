// -----------------------------------------------------------------------------
// File:        DataSurfaceTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers focused unit tests for the Chishiki.Data shared library surface.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using System.Linq.Expressions;
using System.Reflection;
using Chishiki.Data;
using Chishiki.Data.Abstractions;
using Chishiki.Data.EFCore;
using Chishiki.Data.Models;
using Chishiki.Data.Query;
using Chishiki.Data.Specifications;
using Chishiki.Exceptions;
using CsvHelper;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Data.Tests;

/// <summary>Provides focused tests for the public Chishiki.Data surface.</summary>
[TestFixture]
public sealed partial class DataSurfaceTests
{
    /// <summary>Verifies the expected behavior for the “Import From Csv Parses Records With Default Delimiter” scenario.</summary>
    [Test]
    public void ImportFromCsvParsesRecordsWithDefaultDelimiter()
    {
        const string csv = "Id;Name\n1;Ada\n2;Grace";

        var result = csv.ImportFromCsv<CsvRow>();

        Assert.That(result.Select(x => x.Id), Is.EqualTo([1, 2]));
        Assert.That(result.Select(x => x.Name), Is.EqualTo(["Ada", "Grace"]));
    }

    /// <summary>Verifies the expected behavior for the “Import From Csv Parses Records With Custom Delimiter” scenario.</summary>
    [Test]
    public void ImportFromCsvParsesRecordsWithCustomDelimiter()
    {
        const string csv = "Id,Name\n1,Ada";

        var result = csv.ImportFromCsv<CsvRow>(",");

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Name, Is.EqualTo("Ada"));
    }

    /// <summary>Verifies the expected behavior for the “Get Filter Condition Operator Maps Known Operators” scenario.</summary>
    /// <param name="value">The query operator to map.</param>
    /// <param name="expected">The expected filter-condition operator.</param>
    [TestCase(QueryOperator.Equal, FilterConditionOperator.Equal)]
    [TestCase(QueryOperator.Contains, FilterConditionOperator.Contains)]
    [TestCase(QueryOperator.In, FilterConditionOperator.In)]
    public void GetFilterConditionOperatorMapsKnownOperators(QueryOperator value, FilterConditionOperator expected)
    {
        var result = value.GetFilterConditionOperator();

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>Verifies the expected behavior for the “Get And Cast Type For In Operator Returns Typed Array” scenario.</summary>
    [Test]
    public void GetAndCastTypeForInOperatorReturnsTypedArray()
    {
        var filter = new PropertyFilterStub("1,2,3", QueryOperator.In, QueryValueType.Integer);

        var result = filter.GetAndCastType();

        Assert.That(result, Is.TypeOf<object[]>());
        Assert.That(((object[])result!).Cast<int>(), Is.EqualTo([1, 2, 3]));
    }

    /// <summary>Verifies the expected behavior for the “Get And Cast Type For Enum Short Name Resolves Loaded Enum Type” scenario.</summary>
    [Test]
    public void GetAndCastTypeForEnumShortNameResolvesLoadedEnumType()
    {
        var filter = new PropertyFilterStub(nameof(TestStatus.Active), QueryOperator.Equal, QueryValueType.Enum, nameof(TestStatus));

        var result = filter.GetAndCastType();

        Assert.That(result, Is.EqualTo(TestStatus.Active));
    }

    /// <summary>Verifies the expected behavior for the “Get And Cast Type When Value Is Null Returns Null” scenario.</summary>
    [Test]
    public void GetAndCastTypeWhenValueIsNullReturnsNull()
    {
        var filter = new PropertyFilterStub(null, QueryOperator.Equal, QueryValueType.String);

        var result = filter.GetAndCastType();

        Assert.That(result, Is.Null);
    }

    /// <summary>Verifies the expected behavior for the “Get And Cast Type When Enum Type Is Invalid Throws Argument Exception” scenario.</summary>
    [Test]
    public void GetAndCastTypeWhenEnumTypeIsInvalidThrowsArgumentException()
    {
        var filter = new PropertyFilterStub("Active", QueryOperator.Equal, QueryValueType.Enum, "MissingEnumType");

        Assert.That(() => filter.GetAndCastType(), Throws.ArgumentException);
    }

    /// <summary>Verifies the expected behavior for the “Repository Mapper Register Stores Concrete Repository For Entity Type” scenario.</summary>
    [Test]
    public void RepositoryMapperRegisterStoresConcreteRepositoryForEntityType()
    {
        var mapper = new RepositoryMapper();

        _ = mapper.Register(typeof(TestRepository));

        Assert.That(mapper.GetRepositoryType(typeof(TestEntity)), Is.EqualTo(typeof(TestRepository)));
    }

    /// <summary>Verifies the expected behavior for the “Repository Mapper Register From Assembly Ignores Non Repository Types” scenario.</summary>
    [Test]
    public void RepositoryMapperRegisterFromAssemblyIgnoresNonRepositoryTypes()
    {
        var mapper = new RepositoryMapper();

        _ = mapper.RegisterFromAssembly(Assembly.GetExecutingAssembly());

        Assert.That(mapper.GetRepositoryType(typeof(TestEntity)), Is.EqualTo(typeof(TestRepository)));
        Assert.That(mapper.GetRepositoryType(typeof(UnmappedEntity)), Is.Null);
    }

    /// <summary>Verifies the expected behavior for the “First Or Default Async On Repository Wraps Expression In Specification” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task FirstOrDefaultAsyncOnRepositoryWrapsExpressionInSpecification()
    {
        var repository = Substitute.For<IReadOnlyRepository<int, TestEntity>>();
        var expected = new TestEntity { Id = 7, Name = "Ada" };
        ISpecification<int, TestEntity>? capturedSpecification = null;
        Expression<Func<TestEntity, bool>> filter = entity => entity.Name == "Ada";
        var cancellationToken = new CancellationTokenSource().Token;

        _ = repository.FirstOrDefaultAsync(Arg.Do<ISpecification<int, TestEntity>>(spec => capturedSpecification = spec), cancellationToken)
            .Returns(expected);

        var result = await repository.FirstOrDefaultAsync(filter, cancellationToken);

        Assert.That(result, Is.SameAs(expected));
        Assert.That(capturedSpecification, Is.Not.Null);
        Assert.That(capturedSpecification!.Where!.Compile()(expected), Is.True);
    }

    /// <summary>Verifies the expected behavior for the “First Or Default Async On Unit Of Work Uses Read Only Repository And Disposes It” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task FirstOrDefaultAsyncOnUnitOfWorkUsesReadOnlyRepositoryAndDisposesIt()
    {
        var repository = Substitute.For<IReadOnlyRepository<int, TestEntity>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var expected = new TestEntity { Id = 9, Name = "Ada" };
        Expression<Func<TestEntity, bool>> filter = entity => entity.Id == 9;

        _ = unitOfWork.GetReadOnlyRepository<int, TestEntity>().Returns(repository);
        _ = repository.FirstOrDefaultAsync(Arg.Any<ISpecification<int, TestEntity>>(), Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await unitOfWork.FirstOrDefaultAsync<int, TestEntity>(filter);

        Assert.That(result, Is.SameAs(expected));
        _ = unitOfWork.Received(1).GetReadOnlyRepository<int, TestEntity>();
        repository.Received(1).Dispose();
    }

    /// <summary>Verifies the expected behavior for the “Delete Master Detail Async When Entity Is Missing Throws Not Found Domain Exception” scenario.</summary>
    [Test]
    public void DeleteMasterDetailAsyncWhenEntityIsMissingThrowsNotFoundDomainException()
    {
        var repository = Substitute.For<IRepository<int, TestEntity>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var deleteDetailCalled = false;

        _ = unitOfWork.GetRepository<int, TestEntity>().Returns(repository);
        _ = repository.GetByIdAsync(42, Arg.Any<CancellationToken>()).Returns((TestEntity?)null);

        Assert.That(
            async () => await unitOfWork.DeleteMasterDetailAsync<int, TestEntity>(42, (_, _) =>
            {
                deleteDetailCalled = true;
                return Task.CompletedTask;
            }),
            Throws.TypeOf<NotFoundDomainException>());

        Assert.That(deleteDetailCalled, Is.False);
        _ = repository.DidNotReceive().DeleteByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Stores second for this type's operations.</summary>
    private static readonly int[] second = [3];
    /// <summary>Stores second array for this type's operations.</summary>
    private static readonly int[] secondArray = [1];
    /// <summary>Stores second array0 for this type's operations.</summary>
    private static readonly int[] secondArray0 = [2];

    /// <summary>Verifies the expected behavior for the “Update Async Partitions Inserted Updated And Deleted Entities” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task UpdateAsyncPartitionsInsertedUpdatedAndDeletedEntities()
    {
        var repository = Substitute.For<IRepository<int, TestEntity>>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var incoming = new[]
        {
            new TestEntity { Id = 1, Name = "Updated" },
            new TestEntity { Id = 3, Name = "Inserted" }
        };
        var existing = new[]
        {
            new TestEntity { Id = 1, Name = "Old" },
            new TestEntity { Id = 2, Name = "Deleted" }
        };

        _ = unitOfWork.GetRepository<int, TestEntity>().Returns(repository);

        await unitOfWork.UpdateAsync<int, TestEntity>(incoming, existing);

        await repository.Received(1).AddRangeAsync(
            Arg.Is<IEnumerable<TestEntity>>(entities => entities != null && entities.Select(x => x.Id).SequenceEqual(second)),
            Arg.Any<CancellationToken>());
        await repository.Received(1).UpdateRangeAsync(
            Arg.Is<IEnumerable<TestEntity>>(entities => entities != null && entities.Select(x => x.Id).SequenceEqual(secondArray)),
            Arg.Any<CancellationToken>());
        await repository.Received(1).DeleteRangeAsync(
            Arg.Is<IEnumerable<TestEntity>>(entities => entities != null && entities.Select(x => x.Id).SequenceEqual(secondArray0)),
            Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the “Sort Orders By Single Property Expression” scenario.</summary>
    [Test]
    public void SortOrdersBySinglePropertyExpression()
    {
        var source = new[]
        {
            new TestEntity { Id = 1, Name = "Charlie" },
            new TestEntity { Id = 2, Name = "Ada" }
        }.AsQueryable();

        var result = source.Sort([new SortExpression(nameof(TestEntity.Name))]).ToList();

        Assert.That(result.Select(x => x.Name), Is.EqualTo(["Ada", "Charlie"]));
    }

    /// <summary>Verifies the expected behavior for the “Where Applies Case Insensitive String Filter” scenario.</summary>
    [Test]
    public void WhereAppliesCaseInsensitiveStringFilter()
    {
        var source = new[]
        {
            new TestEntity { Id = 1, Name = "Ada" },
            new TestEntity { Id = 2, Name = "Grace" }
        }.AsQueryable();

        var result = source.Where(
            [new FilterConditionExpression(nameof(TestEntity.Name), FilterConditionOperator.Contains, "AD", IgnoreCasing: true)])
            .ToList();

        Assert.That(result.Select(x => x.Id), Is.EqualTo([1]));
    }

    /// <summary>Verifies the expected behavior for the “To Expression Supports Enumerable Property Chains” scenario.</summary>
    [Test]
    public void ToExpressionSupportsEnumerablePropertyChains()
    {
        var filter = new FilterConditionExpression("Children.Name", FilterConditionOperator.Contains, "needle");
        var candidate = new ParentEntity
        {
            Id = 1,
            Children =
            [
                new ChildEntity { Name = "haystack" },
                new ChildEntity { Name = "needle-value" }
            ]
        };

        var expression = filter.ToExpression<ParentEntity>().Compile();

        Assert.That(expression(candidate), Is.True);
    }

    /// <summary>Verifies the expected behavior for the “To Paged List Builds Expected Metadata” scenario.</summary>
    [Test]
    public void ToPagedListBuildsExpectedMetadata()
    {
        var source = Enumerable.Range(1, 5)
            .Select(value => new TestEntity { Id = value, Name = $"Entity {value}" })
            .AsQueryable();

        var result = source.ToPagedList<int, TestEntity>(pageSize: 2, pageNumber: 1);

        Assert.That(result.Items.Select(x => x.Id), Is.EqualTo([3, 4]));
        Assert.That(result.TotalCount, Is.EqualTo(5));
        Assert.That(result.PageIndex, Is.EqualTo(1));
        Assert.That(result.TotalPages, Is.EqualTo(3));
    }

    /// <summary>Verifies the expected behavior for the “Order Method Exists Detects Ordered Queries” scenario.</summary>
    [Test]
    public void OrderMethodExistsDetectsOrderedQueries()
    {
        var unordered = new[]
        {
            new TestEntity { Id = 1, Name = "B" },
            new TestEntity { Id = 2, Name = "A" }
        }.AsQueryable();
        var ordered = unordered.OrderBy(x => x.Name);

        Assert.That(unordered.OrderMethodExists(), Is.False);
        Assert.That(ordered.OrderMethodExists(), Is.True);
    }

    /// <summary>Verifies the expected behavior for the “Apply Specification Applies Where And Sort Expressions” scenario.</summary>
    [Test]
    public void ApplySpecificationAppliesWhereAndSortExpressions()
    {
        var source = new[]
        {
            new TestEntity { Id = 1, Name = "Charlie", Score = 10 },
            new TestEntity { Id = 2, Name = "Ada", Score = 25 },
            new TestEntity { Id = 3, Name = "Grace", Score = 25 }
        }.AsQueryable();
        var specification = new Specification<int, TestEntity>(
            where: entity => entity.Score >= 20,
            sortExpressions: [new SortExpression(nameof(TestEntity.Name))]);

        var result = source.ApplySpecification(specification).ToList();

        Assert.That(result.Select(x => x.Name), Is.EqualTo(["Ada", "Grace"]));
    }

    /// <summary>Represents a row imported by the CSV surface tests.</summary>
    [CsvRecord]
    public sealed partial class CsvRow
    {
        /// <summary>Gets or sets the record identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the record name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>Defines the property filter stub contract and implementation members.</summary>
    /// <param name="value">The value argument.</param>
    /// <param name="filterOperator">The filter operator argument.</param>
    /// <param name="valueType">The value type argument.</param>
    /// <param name="typeValueEnum">The type value enum argument.</param>
    private sealed class PropertyFilterStub(string? value, QueryOperator filterOperator, QueryValueType valueType, string? typeValueEnum = null)
        : IPropertyFilter
    {
        /// <summary>Performs the get value operation using the supplied arguments.</summary>
        /// <returns>The operation result as string?.</returns>
        public string? GetValue() => value;

        /// <summary>Gets filter operator.</summary>
        public QueryOperator FilterOperator { get; } = filterOperator;

        /// <summary>Gets value type.</summary>
        public QueryValueType ValueType { get; } = valueType;

        /// <summary>Gets type value enum.</summary>
        public string? TypeValueEnum { get; } = typeValueEnum;
    }

    /// <summary>Represents an entity used by data surface tests.</summary>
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

    /// <summary>Represents an entity without a registered repository mapping.</summary>
    public sealed class UnmappedEntity : IEntity<int>
    {
        /// <summary>Gets the entity identifier.</summary>
        public int Id { get; init; }

        /// <summary>Gets the entity creation timestamp.</summary>
        public DateTimeOffset CreatedAt { get; init; }

        /// <summary>Gets the entity's most recent update timestamp.</summary>
        public DateTimeOffset UpdatedAt { get; init; }
    }

    /// <summary>Represents a parent entity with child records for query tests.</summary>
    public sealed class ParentEntity : IEntity<int>
    {
        /// <summary>Gets the entity identifier.</summary>
        public int Id { get; init; }

        /// <summary>Gets the child records associated with the entity.</summary>
        public List<ChildEntity> Children { get; init; } = [];

        /// <summary>Gets the entity creation timestamp.</summary>
        public DateTimeOffset CreatedAt { get; init; }

        /// <summary>Gets the entity's most recent update timestamp.</summary>
        public DateTimeOffset UpdatedAt { get; init; }
    }

    /// <summary>Represents a child record with a searchable name.</summary>
    public sealed class ChildEntity
    {
        /// <summary>Gets the child record name.</summary>
        public string Name { get; init; } = string.Empty;
    }

    /// <summary>Defines the test status contract and implementation members.</summary>
    private enum TestStatus
    {
        /// <summary>Represents the inactive value.</summary>
        Inactive,
        /// <summary>Represents the active value.</summary>
        Active
    }

    /// <summary>Provides an unimplemented repository surface for repository mapping tests.</summary>
    public sealed class TestRepository : IRepository<int, TestEntity>
    {
        /// <inheritdoc />
        public IQueryable<TestEntity> AsQuery() => throw new NotImplementedException();

        /// <inheritdoc />
        public Task<TestEntity?> GetByIdAsync(int key, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task<TestEntity?> FirstOrDefaultAsync(ISpecification<int, TestEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task<TestEntity?> SingleOrDefaultAsync(ISpecification<int, TestEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task<IList<TestEntity>> ListAsync(ISpecification<int, TestEntity>? specification = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task<IPagedList<TestEntity>> ListPagedAsync(IPagedSpecification<int, TestEntity> specification, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public TestEntity? GetById(int key) => throw new NotImplementedException();

        /// <inheritdoc />
        public TestEntity? FirstOrDefault(ISpecification<int, TestEntity> specification) => throw new NotImplementedException();

        /// <inheritdoc />
        public TestEntity? SingleOrDefault(ISpecification<int, TestEntity> specification) => throw new NotImplementedException();

        /// <inheritdoc />
        public IList<TestEntity> List(ISpecification<int, TestEntity>? specification = null) => throw new NotImplementedException();

        /// <inheritdoc />
        public IPagedList<TestEntity> ListPaged(IPagedSpecification<int, TestEntity> specification) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task AddAsync(TestEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task UpdateAsync(TestEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task DeleteAsync(TestEntity entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task AddRangeAsync(IEnumerable<TestEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task UpdateRangeAsync(IEnumerable<TestEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task DeleteRangeAsync(IEnumerable<TestEntity> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public Task DeleteRangeByIdAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <inheritdoc />
        public void Add(TestEntity entity) => throw new NotImplementedException();

        /// <inheritdoc />
        public void Update(TestEntity entity) => throw new NotImplementedException();

        /// <inheritdoc />
        public void Delete(TestEntity entity) => throw new NotImplementedException();

        /// <inheritdoc />
        public void DeleteById(int id) => throw new NotImplementedException();

        /// <inheritdoc />
        public void AddRange(IEnumerable<TestEntity> entities) => throw new NotImplementedException();

        /// <inheritdoc />
        public void UpdateRange(IEnumerable<TestEntity> entities) => throw new NotImplementedException();

        /// <inheritdoc />
        public void DeleteRange(IEnumerable<TestEntity> entities) => throw new NotImplementedException();

        /// <inheritdoc />
        public void DeleteRangeById(IEnumerable<int> ids) => throw new NotImplementedException();

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
