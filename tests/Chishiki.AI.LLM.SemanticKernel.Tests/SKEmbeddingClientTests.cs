// -----------------------------------------------------------------------------
// File:        SKEmbeddingClientTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers SK-backed embedding success, failure, and edge-case behaviors.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.AI.LLM.SemanticKernel.Embedding;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.AI.LLM.SemanticKernel.Tests;

/// <summary>Provides focused tests for <see cref="SKEmbeddingClient"/>.</summary>
public sealed class SKEmbeddingClientTests
{
    /// <summary>Stores array for this type's operations.</summary>
    private static readonly float[] array = [9f, 9f, 9f];
    /// <summary>Stores array0 for this type's operations.</summary>
    private static readonly float[] array0 = [1f, 2f, 3f];
    /// <summary>Stores array1 for this type's operations.</summary>
    private static readonly float[] array1 = [1f, 2f];
    /// <summary>Stores array2 for this type's operations.</summary>
    private static readonly float[] array2 = [3f, 4f];

    /// <summary>Verifies the expected behavior for the “Generate Embedding Async Returns The First Generated Vector” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GenerateEmbeddingAsync_ReturnsTheFirstGeneratedVector()
    {
        var generator = Substitute.For<IEmbeddingGenerator<string, Embedding<float>>>();
        _ = generator
            .GenerateAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<EmbeddingGenerationOptions?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(CreateGeneratedEmbeddings(array0.AsMemory(), array.AsMemory())));

        var client = new SKEmbeddingClient(generator, NullLogger<SKEmbeddingClient>.Instance);

        var embedding = await client.GenerateEmbeddingAsync("hello");

        Assert.That(embedding.ToArray(), Is.EqualTo([1f, 2f, 3f]));
    }

    /// <summary>Verifies the expected behavior for the “Generate Embeddings Async Returns Vectors In Input Order” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GenerateEmbeddingsAsync_ReturnsVectorsInInputOrder()
    {
        var generator = Substitute.For<IEmbeddingGenerator<string, Embedding<float>>>();
        _ = generator
            .GenerateAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<EmbeddingGenerationOptions?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(CreateGeneratedEmbeddings(array1.AsMemory(), array2.AsMemory())));

        var client = new SKEmbeddingClient(generator, NullLogger<SKEmbeddingClient>.Instance);

        var embeddings = await client.GenerateEmbeddingsAsync(["first", "second"]);

        Assert.Multiple(() =>
        {
            Assert.That(embeddings, Has.Count.EqualTo(2));
            Assert.That(embeddings[0].ToArray(), Is.EqualTo([1f, 2f]));
            Assert.That(embeddings[1].ToArray(), Is.EqualTo([3f, 4f]));
        });
    }

    /// <summary>Verifies the expected behavior for the “Generate Embeddings Async When Generator Throws Propagates The Exception” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GenerateEmbeddingsAsync_WhenGeneratorThrows_PropagatesTheException()
    {
        var generator = Substitute.For<IEmbeddingGenerator<string, Embedding<float>>>();
        _ = generator
            .GenerateAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<EmbeddingGenerationOptions?>(), Arg.Any<CancellationToken>())
            .Returns<Task<GeneratedEmbeddings<Embedding<float>>>>(_ => throw new InvalidOperationException("embedding failed"));

        var client = new SKEmbeddingClient(generator, NullLogger<SKEmbeddingClient>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            _ = await client.GenerateEmbeddingsAsync(["first"]));

        Assert.That(exception!.Message, Is.EqualTo("embedding failed"));
    }

    /// <summary>Verifies the expected behavior for the “Generate Embedding Async When Canceled Throws Operation Canceled Exception” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GenerateEmbeddingAsync_WhenCanceled_ThrowsOperationCanceledException()
    {
        var generator = Substitute.For<IEmbeddingGenerator<string, Embedding<float>>>();
        var client = new SKEmbeddingClient(generator, NullLogger<SKEmbeddingClient>.Instance);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            _ = await client.GenerateEmbeddingAsync("hello", cancellationToken: cts.Token));

        Assert.That(exception, Is.Not.Null);
    }

    /// <summary>Performs the create generated embeddings operation using the supplied arguments.</summary>
    /// <param name="vectors">The vectors argument.</param>
    /// <returns>The operation result as GeneratedEmbeddings&lt;Embedding&lt;float&gt;&gt;.</returns>
    private static GeneratedEmbeddings<Embedding<float>> CreateGeneratedEmbeddings(params ReadOnlyMemory<float>[] vectors)
        => [.. vectors.Select(vector => new Embedding<float>(vector)).ToArray()];
}
