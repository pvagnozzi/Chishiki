// -----------------------------------------------------------------------------
// File:        IObjectStore.cs
// Author:      Piergiorgio Vagnozzi
// Description: Defines bounded, scope-isolated object storage for ingestion and Orleans.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki;

/// <summary>Provides durable binary storage isolated by an application-authorized scope.</summary>
/// <remarks>The application must authorize scope selection. Object keys are relative to that scope, never arbitrary URLs.</remarks>
public interface IObjectStore
{
    /// <summary>Reads an object without exceeding the configured byte limit.</summary>
    /// <param name="scope">The authorized tenant, corpus or session scope.</param>
    /// <param name="key">The relative object key.</param>
    /// <param name="maximumBytes">The positive read limit.</param>
    /// <param name="cancellationToken">Token observed during network reads.</param>
    /// <returns>The actual object bytes.</returns>
    Task<byte[]> ReadAsync(string scope, string key, int maximumBytes, CancellationToken cancellationToken = default);

    /// <summary>Durably creates or replaces an object.</summary>
    /// <param name="scope">The authorized scope.</param>
    /// <param name="key">The relative object key.</param>
    /// <param name="content">The object bytes.</param>
    /// <param name="contentType">The media type stored with the object.</param>
    /// <param name="cancellationToken">Token observed during upload.</param>
    /// <returns>A task completing after storage acknowledges the write.</returns>
    Task WriteAsync(string scope, string key, ReadOnlyMemory<byte> content, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Deletes an object idempotently.</summary>
    /// <param name="scope">The authorized scope.</param>
    /// <param name="key">The relative object key.</param>
    /// <param name="cancellationToken">Token observed during deletion.</param>
    /// <returns>A task completing after storage acknowledges deletion.</returns>
    Task DeleteAsync(string scope, string key, CancellationToken cancellationToken = default);

    /// <summary>Creates a time-limited signed download URL.</summary>
    /// <param name="scope">The authorized scope.</param>
    /// <param name="key">The relative object key.</param>
    /// <param name="lifetime">The positive validity period, at most seven days.</param>
    /// <param name="cancellationToken">Token observed before signing.</param>
    /// <returns>The signed object URL.</returns>
    Task<string> GetDownloadUrlAsync(string scope, string key, TimeSpan lifetime, CancellationToken cancellationToken = default);
}

/// <summary>Constructs unambiguous storage scopes and validates relative keys.</summary>
public static class ObjectStoreIdentity
{
    /// <summary>Creates an unambiguous scope from individually escaped identity components.</summary>
    /// <param name="components">Nonempty tenant, corpus or session identity components.</param>
    /// <returns>The composite scope identifier.</returns>
    public static string Scope(params string[] components)
    {
        ArgumentNullException.ThrowIfNull(components);
        if (components.Length == 0)
            throw new ArgumentException("At least one scope component is required.", nameof(components));
        foreach (var component in components)
            ArgumentException.ThrowIfNullOrWhiteSpace(component);
        return string.Join('/', components.Select(Uri.EscapeDataString));
    }

    /// <summary>Rejects absolute paths, traversal, empty segments and ambiguous separators.</summary>
    /// <param name="key">The relative storage key.</param>
    /// <returns>The validated key, unchanged.</returns>
    public static string ValidateKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return key.Length > 768 || key.Contains('\\') || key.Any(char.IsControl) ||
            key.Split('/').Any(segment => segment is "" or "." or "..")
            ? throw new ArgumentException("Object keys must be bounded relative paths without traversal.", nameof(key))
            : key;
    }
}
