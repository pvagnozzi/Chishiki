// -----------------------------------------------------------------------------
// File:        SemanticKernelServiceRegistration.cs
// Author:      Piergiorgio Vagnozzi
// Description: Shares provider-independent Semantic Kernel client registrations.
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
using Microsoft.Extensions.DependencyInjection;

namespace Chishiki.AI.LLM.SemanticKernel;

/// <summary>Registers shared clients while preserving provider-specific configuration and lifetimes.</summary>
internal static class SemanticKernelServiceRegistration
{
    /// <summary>Registers transient chat, embedding and RAG clients for one provider.</summary>
    /// <param name="services">The target service collection.</param>
    /// <param name="defaultModelId">The provider's default chat model.</param>
    /// <param name="providerName">The stable provider identifier.</param>
    internal static void RegisterCoreServices(IServiceCollection services, string defaultModelId, string providerName)
    {
        _ = services.AddTransient<SKChatClient>();
        _ = services.AddTransient<SKEmbeddingClient>();
        _ = services.AddTransient<SKRagClient>();

        _ = services.AddTransient(sp => new SKLLMClient(
            sp.GetRequiredService<SKChatClient>(),
            sp.GetRequiredService<SKEmbeddingClient>(),
            () => sp.GetRequiredService<SKRagClient>(),
            defaultModelId,
            providerName,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<SKLLMClient>>()));

        _ = services.AddTransient<ILLMClient>(sp => sp.GetRequiredService<SKLLMClient>());
        // Keep narrow interfaces independent: RAG may use chat without recursively resolving the facade.
        _ = services.AddTransient<ILLMChatClient>(sp => sp.GetRequiredService<SKChatClient>());
        _ = services.AddTransient<ILLMEmbeddingClient>(sp => sp.GetRequiredService<SKEmbeddingClient>());
        _ = services.AddTransient<ILLMRagClient>(sp => sp.GetRequiredService<SKRagClient>());
    }
}
