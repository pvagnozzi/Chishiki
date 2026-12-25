// -----------------------------------------------------------------------------
// File:        AgentOrchestratorTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies model dispatch and plugin capability error handling.
// Created:     2026-11-23
// Modified:    2026-11-23
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Abstractions.Interfaces;
using Chishiki.Agent.Abstractions.Models;
using Chishiki.Agent.Core.Services;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Agent.Core.Tests;

/// <summary>Tests the agent orchestrator's provider and plugin dispatch behavior.</summary>
[TestFixture]
public sealed class AgentOrchestratorTests
{
    /// <summary>Ensures a logical model alias is replaced by the provider-specific model identifier.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CompleteAsync_AliasResolved_PassesProviderSpecificModel()
    {
        var provider = Substitute.For<IProvider>();
        var router = Substitute.For<IModelRouter>();
        var request = new CompletionRequest("default", []);
        var expectedResponse = new CompletionResponse(
            "response-id",
            "llama3.2",
            "local",
            new ChatMessage(ChatRole.Assistant, "response"),
            1,
            1,
            2,
            "stop",
            null,
            10);
        _ = router.ResolveAsync("default", Arg.Any<CancellationToken>())
            .Returns((provider, "llama3.2"));
        _ = provider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(expectedResponse);
        var orchestrator = new AgentOrchestrator(router, [provider], []);

        var response = await orchestrator.CompleteAsync(request);

        Assert.That(response, Is.SameAs(expectedResponse));
        _ = await provider.Received(1).CompleteAsync(
            Arg.Is<CompletionRequest>(completion => completion.Model == "llama3.2"),
            Arg.Any<CancellationToken>());
    }

    /// <summary>Ensures an unknown plugin capability returns an explicit failure result.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ExecuteCapabilityAsync_CapabilityMissing_ReturnsFailureResult()
    {
        var orchestrator = new AgentOrchestrator(
            Substitute.For<IModelRouter>(),
            [],
            []);

        var result = await orchestrator.ExecuteCapabilityAsync(
            "missing-plugin",
            new CapabilityRequest("missing-capability", []));

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error, Does.Contain("was not found"));
    }
}
