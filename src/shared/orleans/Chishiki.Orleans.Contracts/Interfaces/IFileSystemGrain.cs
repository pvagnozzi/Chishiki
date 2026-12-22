// -----------------------------------------------------------------------------
// File:        IFileSystemGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain interface for the per-session agent virtual file system.
// Created:     2026-07-20
// Modified:    2026-07-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Orleans.Contracts.Models;

namespace Chishiki.Orleans.Contracts.Interfaces;

/// <summary>
/// Provides a sandboxed virtual file system for an agent session. All paths are
/// scoped to <c>/agent-session/{sessionId}/</c> and backed by MinIO.
/// </summary>
/// <remarks>Keyed by session identifier (string GUID).</remarks>
[Alias("IFileSystemGrain")]
public interface IFileSystemGrain : IGrainWithStringKey
{
    /// <summary>Writes content to the given virtual path, creating or overwriting the file.</summary>
    /// <param name="path">Relative virtual path (e.g. <c>workspace/output.txt</c>).</param>
    /// <param name="content">UTF-8 text content to write.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("WriteFile")]
    Task WriteFileAsync(string path, string content, CancellationToken cancellationToken = default);

    /// <summary>Reads the text content of the file at the given virtual path.</summary>
    /// <param name="path">Relative virtual path.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The UTF-8 text content.</returns>
    /// <exception cref="FileNotFoundException">When the path does not exist.</exception>
    [Alias("ReadFile")]
    Task<string> ReadFileAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Returns all file entries under the given virtual directory prefix.</summary>
    /// <param name="prefix">Directory prefix (e.g. <c>workspace/</c>), or empty for the root.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("ListFiles")]
    Task<IReadOnlyList<FileEntry>> ListFilesAsync(string prefix = "", CancellationToken cancellationToken = default);

    /// <summary>Deletes the file at the given virtual path.</summary>
    /// <param name="path">Relative virtual path to delete.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("DeleteFile")]
    Task DeleteFileAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Returns whether a file exists at the given virtual path.</summary>
    /// <param name="path">Relative virtual path to check.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    [Alias("Exists")]
    Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default);
}
