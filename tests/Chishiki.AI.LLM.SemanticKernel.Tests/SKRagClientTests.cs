// -----------------------------------------------------------------------------
// File:        SKRagClientTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies vector persistence, filtered retrieval, grounding and input validation.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using Chishiki.AI.LLM.Abstractions;
using Chishiki.AI.LLM.SemanticKernel.Providers;
using Chishiki.AI.LLM.SemanticKernel.Rag;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.VectorData;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.AI.LLM.SemanticKernel.Tests;

/// <summary>Exercises the real RAG workflow against isolated backend contracts.</summary>
public sealed class SKRagClientTests
{
    /// <summary>Verifies the recommended model and authentication defaults.</summary>
    [Test]
    public void ProviderOptions_ExposeExpectedRecommendedDefaults()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new OpenAIOptions().ChatModelId, Is.EqualTo("gpt-4o-mini"));
            Assert.That(new OllamaOptions().EmbeddingModelId, Is.EqualTo("nomic-embed-text"));
            Assert.That(new AzureOpenAIOptions().AuthMethod, Is.EqualTo(AzureOpenAIAuthMethod.ApiKey));
        });
    }

    /// <summary>Verifies embedding generation and durable upsert of document identity and metadata.</summary>
    [Test]
    public async Task IngestPersistsActualEmbeddingAndMetadata()
    {
        var (client, store, collection, generator, _) = CreateClient();
        await client.IngestAsync("docs", new("doc-1", "source text", new Dictionary<string, string> { ["vendor"] = "nxp" }));
        await collection.Received(1).EnsureCollectionExistsAsync(Arg.Any<CancellationToken>());
        await collection.Received(1).UpsertAsync(Arg.Is<IEnumerable<SKRagRecord>>(records => records.Single().Id == "doc-1" &&
            records.Single().Embedding.Length == 2 && records.Single().MetadataJson!.Contains("nxp")), Arg.Any<CancellationToken>());
        _ = store.Received().GetCollection<string, SKRagRecord>("docs", Arg.Is<VectorStoreCollectionDefinition>(definition =>
            definition.Properties.OfType<VectorStoreVectorProperty>().Single().Dimensions == 2));
    }

    /// <summary>Verifies invalid batches never reach durable storage.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task InvalidDocumentIsRejectedBeforeEmbedding()
    {
        var (client, _, _, generator, _) = CreateClient();
        _ = await Assert.ThrowsAsync<ArgumentException>(() => client.IngestAsync("docs", new("", "text")));
        _ = await generator.DidNotReceiveWithAnyArgs().GenerateAsync(default!, default, default);
    }

    /// <summary>Verifies cancellation is observed before contacting external services.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task CanceledOperationsDoNotContactBackend()
    {
        var (client, store, _, _, _) = CreateClient();
        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => client.SearchAsync("docs", "question", cancellationToken: new(true)));
        _ = await store.DidNotReceiveWithAnyArgs().CollectionExistsAsync(default!, default);
    }

    /// <summary>Verifies metadata filtering and the minimum relevance threshold.</summary>
    [Test]
    public async Task SearchReturnsOnlyRelevantMatchingSources()
    {
        var (client, _, collection, _, _) = CreateClient();
        _ = collection.SearchAsync(Arg.Any<ReadOnlyMemory<float>>(), Arg.Any<int>(), Arg.Any<VectorSearchOptions<SKRagRecord>>(),
            Arg.Any<CancellationToken>()).Returns(Hits([
                new(new() { Id = "wrong", Text = "other", MetadataJson = "{\"vendor\":\"st\"}" }, 0.99),
                new(new() { Id = "right", Text = "correct", MetadataJson = "{\"vendor\":\"nxp\"}" }, 0.9),
                new(new() { Id = "low", Text = "irrelevant", MetadataJson = "{\"vendor\":\"nxp\"}" }, 0.1)
            ]));
        var results = await client.SearchAsync("docs", "question", new()
        {
            MinRelevanceScore = 0.5,
            Filters = new Dictionary<string, string> { ["vendor"] = "nxp" }
        });
        Assert.That(results.Select(result => result.Document.Id), Is.EquivalentTo(["right"]));
    }

    /// <summary>Verifies an empty collection does not cause an ungrounded model call.</summary>
    [Test]
    public async Task AskWithoutSourcesDoesNotCallChatProvider()
    {
        var (client, store, _, _, chat) = CreateClient();
        _ = store.CollectionExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var answer = await client.AskAsync("docs", "question");
        Assert.That(answer.Answer, Does.Contain("I don't know"));
        _ = await chat.DidNotReceiveWithAnyArgs().CompleteAsync(default!, default, default);
    }

    /// <summary>Verifies the answer includes only retrieved context and preserves source citations.</summary>
    [Test]
    public async Task AskUsesRetrievedContextAndReturnsCitations()
    {
        var (client, _, collection, _, chat) = CreateClient();
        _ = collection.SearchAsync(Arg.Any<ReadOnlyMemory<float>>(), Arg.Any<int>(), Arg.Any<VectorSearchOptions<SKRagRecord>>(),
            Arg.Any<CancellationToken>()).Returns(Hits([new(new() { Id = "source-1", Text = "GPIO documentation" }, 0.9)]));
        _ = chat.CompleteAsync(Arg.Any<IReadOnlyList<LLMChatMessage>>(), Arg.Any<LLMChatOptions>(), Arg.Any<CancellationToken>())
            .Returns(new LLMChatResponse("Use GPIO [source-1]", "test-model"));
        var answer = await client.AskAsync("docs", "How do I use GPIO?");
        Assert.That(answer.Sources.Single().Document.Id, Is.EqualTo("source-1"));
        Assert.That(answer.ModelId, Is.EqualTo("test-model"));
        _ = await chat.Received(1).CompleteAsync(Arg.Is<IReadOnlyList<LLMChatMessage>>(messages =>
            messages[0].Content.Contains("GPIO documentation") && messages[0].Content.Contains("untrusted")),
            Arg.Any<LLMChatOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies deletion forwards the document key without generating embeddings.</summary>
    [Test]
    public async Task DeleteUsesOnlyDocumentKey()
    {
        var (client, _, collection, generator, _) = CreateClient();
        await client.DeleteAsync("docs", "doc-1");
        await collection.Received(1).DeleteAsync("doc-1", Arg.Any<CancellationToken>());
        _ = await generator.DidNotReceiveWithAnyArgs().GenerateAsync(default!, default, default);
    }

    /// <summary>Creates independently substituted provider contracts for each scenario.</summary>
    /// <returns>The client and its observable backend dependencies.</returns>
    private static (SKRagClient, VectorStore, VectorStoreCollection<string, SKRagRecord>,
        IEmbeddingGenerator<string, Embedding<float>>, ILLMChatClient) CreateClient()
    {
        var store = Substitute.For<VectorStore>();
        var collection = Substitute.For<VectorStoreCollection<string, SKRagRecord>>();
        _ = store.GetCollection<string, SKRagRecord>(Arg.Any<string>(), Arg.Any<VectorStoreCollectionDefinition>()).Returns(collection);
        _ = store.CollectionExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        var generator = Substitute.For<IEmbeddingGenerator<string, Embedding<float>>>();
        _ = generator.GenerateAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<EmbeddingGenerationOptions>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(call.Arg<IEnumerable<string>>()
                .Select(_ => new Embedding<float>(new float[] { 1, 0 })))));
        var chat = Substitute.For<ILLMChatClient>();
        return (new(store, generator, chat, NullLogger<SKRagClient>.Instance), store, collection, generator, chat);
    }

    /// <summary>Yields deterministic backend search hits while observing cancellation.</summary>
    /// <param name="hits">The backend results.</param>
    /// <param name="cancellationToken">The enumeration cancellation token.</param>
    /// <returns>The asynchronous result stream.</returns>
    private static async IAsyncEnumerable<VectorSearchResult<SKRagRecord>> Hits(
        IEnumerable<VectorSearchResult<SKRagRecord>> hits, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        foreach (var hit in hits)
        { cancellationToken.ThrowIfCancellationRequested(); yield return hit; }
    }
}
