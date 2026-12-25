// -----------------------------------------------------------------------------
// File:        ServiceRegistrationTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies shared client registrations across Semantic Kernel providers.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.AI.LLM.Abstractions;
using Chishiki.AI.LLM.SemanticKernel.Chat;
using Chishiki.AI.LLM.SemanticKernel.Embedding;
using Chishiki.AI.LLM.SemanticKernel.Rag;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.VectorData;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.AI.LLM.SemanticKernel.Tests;

/// <summary>Checks registration equivalence without invoking external model APIs.</summary>
[TestFixture]
public sealed class ServiceRegistrationTests
{
    /// <summary>The shared transient service contracts.</summary>
    private static readonly Type[] ClientTypes = [typeof(SKChatClient), typeof(SKEmbeddingClient), typeof(SKRagClient),
        typeof(SKLLMClient), typeof(ILLMClient), typeof(ILLMChatClient), typeof(ILLMEmbeddingClient), typeof(ILLMRagClient)];

    /// <summary>Preserves all client contracts and lifetimes for each provider.</summary>
    [TestCase("openai")]
    [TestCase("azure-openai")]
    [TestCase("ollama")]
    public void EveryProviderRegistersSharedTransientClients(string provider)
    {
        var services = new ServiceCollection();
        switch (provider)
        {
            case "openai":
                _ = services.AddOpenAILLMClient(options => { options.ApiKey = "test-key"; options.ChatModelId = "chat"; options.EmbeddingModelId = "embedding"; });
                break;
            case "azure-openai":
                _ = services.AddAzureOpenAILLMClient(options => { options.ApiKey = "test-key"; options.Endpoint = "https://test.openai.azure.com"; options.ChatModelId = "chat"; options.EmbeddingModelId = "embedding"; });
                break;
            case "ollama":
                _ = services.AddOllamaLLMClient(options => { options.ChatModelId = "chat"; options.EmbeddingModelId = "embedding"; });
                break;
        }

        foreach (var type in ClientTypes)
        {
            var descriptors = services.Where(descriptor => descriptor.ServiceType == type).ToArray();
            Assert.That(descriptors, Has.Length.EqualTo(1), type.Name);
            Assert.That(descriptors[0].Lifetime, Is.EqualTo(ServiceLifetime.Transient), type.Name);
        }
    }

    /// <summary>Verifies chat-only consumers and the unified facade do not require a vector backend.</summary>
    [Test]
    public async Task ChatAndFacadeResolveWithoutVectorStore()
    {
        var services = new ServiceCollection();
        _ = services.AddLogging();
        _ = services.AddOllamaLLMClient(_ => { });
        await using var provider = services.BuildServiceProvider();
        Assert.That(provider.GetRequiredService<ILLMChatClient>(), Is.TypeOf<SKChatClient>());
        Assert.That(provider.GetRequiredService<ILLMClient>(), Is.TypeOf<SKLLMClient>());
    }

    /// <summary>Verifies RAG resolution uses the narrow chat adapter without a circular dependency.</summary>
    [Test]
    public async Task RagResolvesWithConfiguredVectorStoreWithoutFacadeCycle()
    {
        var services = new ServiceCollection();
        _ = services.AddLogging();
        _ = services.AddOllamaLLMClient(_ => { });
        _ = services.AddSingleton(Substitute.For<VectorStore>());
        _ = services.AddSingleton(Substitute.For<IEmbeddingGenerator<string, Embedding<float>>>());
        await using var provider = services.BuildServiceProvider();
        Assert.That(provider.GetRequiredService<ILLMRagClient>(), Is.TypeOf<SKRagClient>());
    }
}
