// -----------------------------------------------------------------------------
// File:        OpenAILLMServiceCollectionExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: IServiceCollection extension methods for registering OpenAI-backed LLM services via Semantic Kernel.
// Created:     2026-05-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.AI.LLM.Abstractions;
using Chishiki.AI.LLM.SemanticKernel.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;

namespace Chishiki.AI.LLM.SemanticKernel;

/// <summary>Provides <see cref="IServiceCollection"/> extension methods for registering OpenAI-backed LLM services.</summary>
public static class OpenAILLMServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ILLMClient"/>, <see cref="ILLMChatClient"/>, <see cref="ILLMEmbeddingClient"/>, and <see cref="ILLMRagClient"/> backed by the OpenAI API via Semantic Kernel connectors. .</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="configure">Action to configure <see cref="OpenAIOptions"/>.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddOpenAILLMClient(
        this IServiceCollection services,
        Action<OpenAIOptions>? configure = null)
    {
        var options = new OpenAIOptions();
        configure?.Invoke(options);
        _ = services.AddSingleton(options);

        var kernelBuilder = services.AddKernel();
        _ = kernelBuilder.AddOpenAIChatCompletion(options.ChatModelId, options.ApiKey, options.OrganizationId);
        _ = kernelBuilder.AddOpenAIEmbeddingGenerator(options.EmbeddingModelId, options.ApiKey, options.OrganizationId);

        SemanticKernelServiceRegistration.RegisterCoreServices(services, options.ChatModelId, "openai");
        return services;
    }

}
