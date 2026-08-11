// -----------------------------------------------------------------------------
// File:        ChatService.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orchestrates conversation state and streaming chat completions.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.UI.Shared.Models;

namespace Chishiki.Agent.UI.Shared.Services;

/// <summary>
/// Manages conversation state and delegates streaming completions to <see cref="AgentApiClient"/>.
/// </summary>
public sealed class ChatService(AgentApiClient api, ChatAppState state)
{
    #region Conversations

    /// <summary>Creates a new conversation and sets it as active.</summary>
    public Conversation NewConversation()
    {
        var conv = new Conversation();
        state.Conversations.Insert(0, conv);
        state.ActiveConversation = conv;
        state.NotifyStateChanged();
        return conv;
    }

    /// <summary>Activates an existing conversation.</summary>
    public void SelectConversation(Conversation conversation)
    {
        state.ActiveConversation = conversation;
        state.NotifyStateChanged();
    }

    /// <summary>Deletes a conversation and selects the next available one.</summary>
    public void DeleteConversation(Conversation conversation)
    {
        state.Conversations.Remove(conversation);
        if (state.ActiveConversation == conversation)
        {
            state.ActiveConversation = state.Conversations.FirstOrDefault();
        }
        state.NotifyStateChanged();
    }

    #endregion

    #region Sending Messages

    /// <summary>
    /// Sends a user message and streams the assistant response into a new <see cref="UiMessage"/>.
    /// </summary>
    /// <param name="userText">The text the user typed.</param>
    /// <param name="onChunk">Callback invoked with the full assistant content after each streamed token.</param>
    /// <param name="cancellationToken">Token to cancel the streaming request.</param>
    public async Task SendAsync(
        string userText,
        Func<Task> onChunk,
        CancellationToken cancellationToken = default)
    {
        if (state.IsStreaming || string.IsNullOrWhiteSpace(userText)) return;

        // Ensure an active conversation exists.
        if (state.ActiveConversation is null)
        {
            NewConversation();
        }

        var conv = state.ActiveConversation!;

        // Add the user message.
        var userMsg = new UiMessage
        {
            Role = UiRole.User,
            Content = userText.Trim(),
        };
        conv.Messages.Add(userMsg);

        // Auto-title from the first message.
        if (conv.Messages.Count == 1)
        {
            conv.Title = TruncateTitle(userText);
        }

        conv.UpdatedAt = DateTimeOffset.UtcNow;
        state.IsStreaming = true;
        await onChunk();

        // Create the assistant placeholder.
        var assistantMsg = new UiMessage
        {
            Role = UiRole.Assistant,
            IsStreaming = true,
        };
        conv.Messages.Add(assistantMsg);

        try
        {
            await foreach (var token in api.StreamCompletionAsync(state.SelectedModel, conv.Messages, cancellationToken))
            {
                assistantMsg.Content += token;
                await onChunk();
            }
        }
        catch (OperationCanceledException)
        {
            // User cancelled — keep whatever was received.
        }
        catch (Exception ex)
        {
            assistantMsg.Error = $"Error: {ex.Message}";
        }
        finally
        {
            assistantMsg.IsStreaming = false;
            state.IsStreaming = false;
            conv.UpdatedAt = DateTimeOffset.UtcNow;
            await onChunk();
        }
    }

    #endregion

    #region Initialisation

    /// <summary>Loads available models on startup.</summary>
    public async Task InitialiseAsync(CancellationToken cancellationToken = default)
    {
        var models = await api.GetModelsAsync(cancellationToken);
        state.AvailableModels = [.. models];
        state.SelectedModel = models.FirstOrDefault() ?? "gpt-4o-mini";
        state.NotifyStateChanged();
    }

    #endregion

    #region Helpers

    private static string TruncateTitle(string text)
    {
        var cleaned = text.Trim();
        return cleaned.Length <= 50 ? cleaned : cleaned[..47] + "…";
    }

    #endregion
}
