// -----------------------------------------------------------------------------
// File:        MapsterMapperTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers focused mapper behavior tests for the Chishiki.Mapping project.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;
using InnerMapper = MapsterMapper.IMapper;

namespace Chishiki.Mapping.Tests;

/// <summary>Provides focused tests for <see cref="Chishiki.Mapping.MapsterMapper"/>.</summary>
[TestFixture]
public sealed class MapsterMapperTests
{
    /// <summary>Verifies the expected behavior for the “Map To New Destination Uses Inner Mapper And Returns Mapped Instance” scenario.</summary>
    [Test]
    public void MapToNewDestinationUsesInnerMapperAndReturnsMappedInstance()
    {
        var innerMapper = Substitute.For<InnerMapper>();
        var source = new SourceModel { Name = "Ada" };
        var expected = new DestinationModel { Name = "Ada" };
        innerMapper.Map<SourceModel, DestinationModel>(source).Returns(expected);
        var sut = new Chishiki.Mapping.MapsterMapper(innerMapper, NullLogger<Chishiki.Mapping.MapsterMapper>.Instance);

        var result = sut.MapTo<DestinationModel, SourceModel>(source);

        Assert.That(result, Is.SameAs(expected));
        _ = innerMapper.Received(1).Map<SourceModel, DestinationModel>(source);
    }

    /// <summary>Verifies the expected behavior for the “Map To Existing Destination Uses Inner Mapper And Returns Updated Instance” scenario.</summary>
    [Test]
    public void MapToExistingDestinationUsesInnerMapperAndReturnsUpdatedInstance()
    {
        var innerMapper = Substitute.For<InnerMapper>();
        var source = new SourceModel { Name = "Grace" };
        var destination = new DestinationModel { Name = "Old" };
        innerMapper.Map(source, destination).Returns(destination);
        var sut = new Chishiki.Mapping.MapsterMapper(innerMapper, NullLogger<Chishiki.Mapping.MapsterMapper>.Instance);

        var result = sut.MapTo<DestinationModel, SourceModel>(source, destination);

        Assert.That(result, Is.SameAs(destination));
        _ = innerMapper.Received(1).Map(source, destination);
    }

    /// <summary>Verifies the expected behavior for the “Map To When Inner Mapper Throws Rethrows Exception” scenario.</summary>
    [Test]
    public void MapToWhenInnerMapperThrowsRethrowsException()
    {
        var innerMapper = Substitute.For<InnerMapper>();
        var source = new SourceModel { Name = "Ada" };
        innerMapper.Map<SourceModel, DestinationModel>(source).Returns(_ => throw new InvalidOperationException("boom"));
        var sut = new Chishiki.Mapping.MapsterMapper(innerMapper, NullLogger<Chishiki.Mapping.MapsterMapper>.Instance);

        Assert.That(
            () => sut.MapTo<DestinationModel, SourceModel>(source),
            Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo("boom"));
    }

    /// <summary>Defines the source model contract and implementation members.</summary>
    private sealed class SourceModel
    {
        /// <summary>Gets or sets name.</summary>
        public string Name { get; init; } = string.Empty;
    }

    /// <summary>Defines the destination model contract and implementation members.</summary>
    private sealed class DestinationModel
    {
        /// <summary>Gets or sets name.</summary>
        public string Name { get; init; } = string.Empty;
    }
}
