// -----------------------------------------------------------------------------
// File:        UiModels.cs
// Author:      Piergiorgio Vagnozzi
// Description: UI-layer models for conversations and messages.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Agent.UI.Shared.Models;

/// <summary>Represents a single conversation thread in the UI.</summary>
public sealed class Conversation
{
    /// <summary>Unique identifier.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>Display title (first user message or auto-generated).</summary>
    public string Title { get; set; } = "New conversation";

    /// <summary>Ordered messages in this conversation.</summary>
    public List<UiMessage> Messages { get; } = [];

    /// <summary>Creation timestamp.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Last update timestamp.</summary>
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>A single message as rendered in the chat UI.</summary>
public sealed class UiMessage
{
    /// <summary>Unique message identifier.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>Message role: user, assistant, or system.</summary>
    public UiRole Role { get; init; }

    /// <summary>Text content of the message. May include Markdown.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Whether the message content is still streaming.</summary>
    public bool IsStreaming { get; set; }

    /// <summary>Timestamp when the message was created.</summary>
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Error text if this message represents an error state.</summary>
    public string? Error { get; set; }
}

/// <summary>UI-level message role.</summary>
public enum UiRole
{
    /// <summary>Message from the human user.</summary>
    User,
    /// <summary>Message from the AI assistant.</summary>
    Assistant,
    /// <summary>System message (not shown in UI but sent to the model).</summary>
    System,
}

/// <summary>Global application state for the chat UI.</summary>
public sealed class ChatAppState
{
    /// <summary>All conversations, most-recent first.</summary>
    public List<Conversation> Conversations { get; } = [];

    /// <summary>The currently active conversation, or <c>null</c> when the welcome screen is shown.</summary>
    public Conversation? ActiveConversation { get; set; }

    /// <summary>The model to use for completions.</summary>
    public string SelectedModel { get; set; } = string.Empty;

    /// <summary>Available model identifiers fetched from the API.</summary>
    public List<string> AvailableModels { get; set; } = [];

    /// <summary>Whether a streaming request is in progress.</summary>
    public bool IsStreaming { get; set; }

    /// <summary>Whether the sidebar is collapsed (mobile view).</summary>
    public bool SidebarCollapsed { get; set; }

    /// <summary>Raised when any part of the state changes so components can re-render.</summary>
    public event Action? OnChange;

    /// <summary>Notifies listeners of a state change.</summary>
    public void NotifyStateChanged() => OnChange?.Invoke();
}
