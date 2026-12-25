// -----------------------------------------------------------------------------
// File:        ModelRouterTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies configured model routing and fallback behavior.
// Created:     2026-11-23
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Abstractions.Exceptions;
using Chishiki.Agent.Abstractions.Interfaces;
using Chishiki.Agent.Abstractions.Models;
using Chishiki.Agent.Core.Routing;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Agent.Core.Tests;

/// <summary>Tests the configured model alias router.</summary>
[TestFixture]
public sealed class ModelRouterTests
{
    /// <summary>Ensures a configured alias resolves to its provider-specific model.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ResolveAsync_ConfiguredAlias_ReturnsProviderAndModel()
    {
        var provider = CreateProvider("local", isAvailable: true);
        var router = new ModelRouter(
            [provider],
            new Dictionary<string, RouteConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["default"] = new("local", "llama3.2"),
            });

        var (Provider, Model) = await router.ResolveAsync("DEFAULT");

        Assert.That(Provider, Is.SameAs(provider));
        Assert.That(Model, Is.EqualTo("llama3.2"));
    }

    /// <summary>Ensures an unavailable route follows its configured fallback alias.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ResolveAsync_PrimaryProviderUnavailable_UsesFallbackRoute()
    {
        var primary = CreateProvider("primary", isAvailable: false);
        var fallback = CreateProvider("fallback", isAvailable: true);
        var router = new ModelRouter(
            [primary, fallback],
            new Dictionary<string, RouteConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["primary-model"] = new("primary", "large-model", Fallback: "fallback-model"),
                ["fallback-model"] = new("fallback", "small-model"),
            });

        var (Provider, Model) = await router.ResolveAsync("primary-model");

        Assert.That(Provider, Is.SameAs(fallback));
        Assert.That(Model, Is.EqualTo("small-model"));
    }

    /// <summary>Ensures a fallback cycle fails with a model-not-found error instead of looping.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ResolveAsync_FallbackCycle_ThrowsModelNotFoundException()
    {
        var unavailable = CreateProvider("offline", isAvailable: false);
        var router = new ModelRouter(
            [unavailable],
            new Dictionary<string, RouteConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["first"] = new("offline", "model-a", Fallback: "second"),
                ["second"] = new("offline", "model-b", Fallback: "first"),
            });

        _ = await Assert.ThrowsAsync<ModelNotFoundException>(() => router.ResolveAsync("first"));
    }

    /// <summary>Ensures aliases without a configured route fail explicitly.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ResolveAsync_UnknownAlias_ThrowsModelNotFoundException()
    {
        var router = new ModelRouter(
            [CreateProvider("local", isAvailable: true)],
            new Dictionary<string, RouteConfig>());

        _ = await Assert.ThrowsAsync<ModelNotFoundException>(() => router.ResolveAsync("unknown"));
    }

    /// <summary>Creates a substitute provider with the requested identifier and availability state.</summary>
    /// <param name="providerId">The provider identifier.</param>
    /// <param name="isAvailable">Whether the provider should be available.</param>
    /// <returns>A provider substitute for routing tests.</returns>
    private static IProvider CreateProvider(string providerId, bool isAvailable)
    {
        var provider = Substitute.For<IProvider>();
        _ = provider.Id.Returns(providerId);
        _ = provider.IsAvailable.Returns(isAvailable);
        return provider;
    }
}
