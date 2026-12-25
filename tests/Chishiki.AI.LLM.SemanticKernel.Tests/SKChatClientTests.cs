// -----------------------------------------------------------------------------
// File:        SKChatClientTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers SK-backed chat completion success, failure, and streaming edge cases.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.AI.LLM.Abstractions;
using Chishiki.AI.LLM.SemanticKernel.Chat;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.AI.LLM.SemanticKernel.Tests;

/// <summary>Provides focused tests for <see cref="SKChatClient"/>.</summary>
public sealed class SKChatClientTests
{
    /// <summary>Stores single user hello message for this type's operations.</summary>
    private static readonly LLMChatMessage[] SingleUserHelloMessage = [LLMChatMessage.User("hello")];
    /// <summary>Stores expected stream chunks for this type's operations.</summary>
    private static readonly string[] ExpectedStreamChunks = ["Hel", "lo", string.Empty];

    /// <summary>Verifies the expected behavior for the “Complete Async Maps Content Model Finish Reason And Usage” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CompleteAsync_MapsContentModelFinishReasonAndUsage()
    {
        var completion = CreateChatMessageContent(
            content: "Hello from SK",
            modelId: "demo-model",
            metadata: new Dictionary<string, object?>
            {
                ["FinishReason"] = "stop",
                ["PromptTokenCount"] = 4,
                ["CompletionTokenCount"] = 6,
            });
        var chatService = new FakeChatCompletionService
        {
            GetContentsAsync = (_, _, _, _) => Task.FromResult<IReadOnlyList<ChatMessageContent>>([completion])
        };

        var client = new SKChatClient(chatService, NullLogger<SKChatClient>.Instance);

        var response = await client.CompleteAsync(
            [LLMChatMessage.System("rules"), LLMChatMessage.User("hello")],
            new LLMChatOptions
            {
                ModelId = "demo-model",
                Temperature = 0.2f,
                TopP = 0.8f,
                MaxTokens = 128,
                StopSequences = ["END"]
            });

        Assert.Multiple(() =>
        {
            Assert.That(response.Content, Is.EqualTo("Hello from SK"));
            Assert.That(response.ModelId, Is.EqualTo("demo-model"));
            Assert.That(response.FinishReason, Is.EqualTo("stop"));
            Assert.That(response.Usage, Is.EqualTo(new LLMTokenUsage(4, 6, 10)));
        });
    }

    /// <summary>Verifies the expected behavior for the “Complete Async With Null Content And No Usage Returns Empty Content And Null Usage” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CompleteAsync_WithNullContentAndNoUsage_ReturnsEmptyContentAndNullUsage()
    {
        var completion = CreateChatMessageContent(content: null, modelId: "demo-model");
        var chatService = new FakeChatCompletionService
        {
            GetContentsAsync = (_, _, _, _) => Task.FromResult<IReadOnlyList<ChatMessageContent>>([completion])
        };

        var client = new SKChatClient(chatService, NullLogger<SKChatClient>.Instance);

        var response = await client.CompleteAsync(SingleUserHelloMessage);

        Assert.Multiple(() =>
        {
            Assert.That(response.Content, Is.EqualTo(string.Empty));
            Assert.That(response.ModelId, Is.EqualTo("demo-model"));
            Assert.That(response.Usage, Is.Null);
        });
    }

    /// <summary>Verifies the expected behavior for the “Complete Async When Canceled Throws Operation Canceled Exception” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CompleteAsync_WhenCanceled_ThrowsOperationCanceledException()
    {
        var chatService = Substitute.For<IChatCompletionService>();
        var client = new SKChatClient(chatService, NullLogger<SKChatClient>.Instance);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            _ = await client.CompleteAsync(SingleUserHelloMessage, cancellationToken: cts.Token));

        Assert.That(exception, Is.Not.Null);
    }

    /// <summary>Verifies the expected behavior for the “Complete Streaming Async Streams All Chunks And Appends Final Chunk” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CompleteStreamingAsync_StreamsAllChunksAndAppendsFinalChunk()
    {
        var chatService = Substitute.For<IChatCompletionService>();
        _ = chatService
            .GetStreamingChatMessageContentsAsync(Arg.Any<ChatHistory>(), Arg.Any<PromptExecutionSettings?>(), Arg.Any<Kernel?>(), Arg.Any<CancellationToken>())
            .Returns(CreateStreamingSequence(
                CreateStreamingChatMessageContent("Hel", "stream-model"),
                CreateStreamingChatMessageContent("lo", "stream-model")));

        var client = new SKChatClient(chatService, NullLogger<SKChatClient>.Instance);

        var chunks = await client.CompleteStreamingAsync(SingleUserHelloMessage).ToListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(chunks.Select(c => c.Content), Is.EqualTo(ExpectedStreamChunks));
            Assert.That(chunks[^1].IsFinal, Is.True);
            Assert.That(chunks[0].ModelId, Is.EqualTo("stream-model"));
        });
    }

    /// <summary>Verifies the expected behavior for the “Complete Streaming Async When Enumeration Fails Propagates The Exception” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CompleteStreamingAsync_WhenEnumerationFails_PropagatesTheException()
    {
        var chatService = Substitute.For<IChatCompletionService>();
        _ = chatService
            .GetStreamingChatMessageContentsAsync(Arg.Any<ChatHistory>(), Arg.Any<PromptExecutionSettings?>(), Arg.Any<Kernel?>(), Arg.Any<CancellationToken>())
            .Returns(FailingStreamingSequence(new InvalidOperationException("stream failed")));

        var client = new SKChatClient(chatService, NullLogger<SKChatClient>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            _ = await client.CompleteStreamingAsync(SingleUserHelloMessage).ToListAsync());

        Assert.That(exception!.Message, Is.EqualTo("stream failed"));
    }

    /// <summary>Performs the create chat message content operation using the supplied arguments.</summary>
    /// <param name="content">The content argument.</param>
    /// <param name="modelId">The model id argument.</param>
    /// <param name="metadata">The metadata argument.</param>
    /// <returns>The operation result as ChatMessageContent.</returns>
    private static ChatMessageContent CreateChatMessageContent(string? content, string? modelId, IReadOnlyDictionary<string, object?>? metadata = null)
    {
        var message = new ChatMessageContent(AuthorRole.Assistant, content ?? string.Empty)
        {
            ModelId = modelId,
            Metadata = metadata,
        };

        if (content is null)
        {
            message.Content = null;
        }

        return message;
    }

    /// <summary>Performs the create streaming chat message content operation using the supplied arguments.</summary>
    /// <param name="content">The content argument.</param>
    /// <param name="modelId">The model id argument.</param>
    /// <returns>The operation result as StreamingChatMessageContent.</returns>
    private static StreamingChatMessageContent CreateStreamingChatMessageContent(string? content, string? modelId)
        => new(AuthorRole.Assistant, content ?? string.Empty)
        {
            ModelId = modelId,
        };

    /// <summary>Performs the create streaming sequence operation using the supplied arguments.</summary>
    /// <param name="chunks">The chunks argument.</param>
    /// <returns>The operation result as IAsyncEnumerable&lt;StreamingChatMessageContent&gt;.</returns>
    private static async IAsyncEnumerable<StreamingChatMessageContent> CreateStreamingSequence(params StreamingChatMessageContent[] chunks)
    {
        foreach (var chunk in chunks)
        {
            yield return chunk;
            await Task.Yield();
        }
    }

    /// <summary>Performs the failing streaming sequence operation using the supplied arguments.</summary>
    /// <param name="exception">The exception argument.</param>
    /// <returns>The operation result as IAsyncEnumerable&lt;StreamingChatMessageContent&gt;.</returns>
    private static async IAsyncEnumerable<StreamingChatMessageContent> FailingStreamingSequence(Exception exception)
    {
        await Task.Yield();
        await Task.FromException(exception);
        yield break;
    }

    /// <summary>Defines the fake chat completion service contract and implementation members.</summary>
    private sealed class FakeChatCompletionService : IChatCompletionService
    {
        /// <summary>Gets attributes.</summary>
        public IReadOnlyDictionary<string, object?> Attributes { get; } = new Dictionary<string, object?>();

        /// <summary>Gets or sets get contents async.</summary>
        public Func<ChatHistory, PromptExecutionSettings?, Kernel?, CancellationToken, Task<IReadOnlyList<ChatMessageContent>>>? GetContentsAsync { get; init; }

        /// <summary>Gets or sets get streaming contents async.</summary>
        public Func<ChatHistory, PromptExecutionSettings?, Kernel?, CancellationToken, IAsyncEnumerable<StreamingChatMessageContent>>? GetStreamingContentsAsync { get; init; }

        /// <summary>Performs the get chat message contents async operation using the supplied arguments.</summary>
        /// <param name="chatHistory">The chat history argument.</param>
        /// <param name="executionSettings">The execution settings argument.</param>
        /// <param name="kernel">The kernel argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as Task&lt;IReadOnlyList&lt;ChatMessageContent&gt;&gt;.</returns>
        public Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(ChatHistory chatHistory, PromptExecutionSettings? executionSettings = null, Kernel? kernel = null, CancellationToken cancellationToken = default)
            => GetContentsAsync is not null
                ? GetContentsAsync(chatHistory, executionSettings, kernel, cancellationToken)
                : Task.FromResult<IReadOnlyList<ChatMessageContent>>([]);

        /// <summary>Performs the get streaming chat message contents async operation using the supplied arguments.</summary>
        /// <param name="chatHistory">The chat history argument.</param>
        /// <param name="executionSettings">The execution settings argument.</param>
        /// <param name="kernel">The kernel argument.</param>
        /// <param name="cancellationToken">Token observed to cancel the operation.</param>
        /// <returns>The operation result as IAsyncEnumerable&lt;StreamingChatMessageContent&gt;.</returns>
        public IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(ChatHistory chatHistory, PromptExecutionSettings? executionSettings = null, Kernel? kernel = null, CancellationToken cancellationToken = default)
            => GetStreamingContentsAsync is not null
                ? GetStreamingContentsAsync(chatHistory, executionSettings, kernel, cancellationToken)
                : EmptyStreamingSequence();

        /// <summary>Performs the empty streaming sequence operation using the supplied arguments.</summary>
        /// <returns>The operation result as IAsyncEnumerable&lt;StreamingChatMessageContent&gt;.</returns>
        private static async IAsyncEnumerable<StreamingChatMessageContent> EmptyStreamingSequence()
        {
            await Task.CompletedTask;
            yield break;
        }
    }
}
