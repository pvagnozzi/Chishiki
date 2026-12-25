// -----------------------------------------------------------------------------
// File:        FileSystemGrain.cs
// Author:      Piergiorgio Vagnozzi
// Description: Orleans grain implementing the per-session agent virtual file system backed by MinIO.
// Created:     2026-07-20
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text;
using Microsoft.Extensions.Logging;

namespace Chishiki.Orleans.Grains;

/// <summary>Persisted state for <see cref="FileSystemGrain"/> — maps virtual paths to file entries.</summary>
[Alias("FileSystemGrainState")]
[GenerateSerializer]
public sealed class FileSystemGrainState
{
    /// <summary>Gets or sets the map of virtual paths to their <see cref="FileEntry"/> descriptors.</summary>
    [Id(0)] public Dictionary<string, FileEntry> Files { get; set; } = [];
}

/// <summary>Orleans grain providing a scope-isolated virtual file system for a single agent session.</summary>
/// <param name="state">The durable virtual path index.</param>
/// <param name="objectStore">The actual object content backend.</param>
/// <param name="logger">File lifecycle diagnostics.</param>
public sealed partial class FileSystemGrain(
    [PersistentState("fs-index", storageName: "Default")] IPersistentState<FileSystemGrainState> state,
    IObjectStore objectStore,
    ILogger<FileSystemGrain> logger) : Grain, IFileSystemGrain
{
    #region Logging

    /// <summary>Records the structured log file written diagnostic.</summary>
    /// <param name="path">The path argument.</param>
    /// <param name="sizeBytes">The size bytes argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "File written: {Path} ({SizeBytes} bytes)")]
    private partial void LogFileWritten(string path, long sizeBytes);

    /// <summary>Records the structured log file read diagnostic.</summary>
    /// <param name="path">The path argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "File read: {Path}")]
    private partial void LogFileRead(string path);

    /// <summary>Records the structured log file deleted diagnostic.</summary>
    /// <param name="path">The path argument.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "File deleted: {Path}")]
    private partial void LogFileDeleted(string path);

    #endregion

    #region IFileSystemGrain

    /// <summary>Writes UTF-8 text content to the given virtual path, creating or overwriting the file.</summary>
    /// <param name="path">Relative virtual path within this session (e.g. <c>workspace/output.txt</c>).</param>
    /// <param name="content">UTF-8 text content to write.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    public async Task WriteFileAsync(string path, string content, CancellationToken cancellationToken = default)
    {
        _ = ObjectStoreIdentity.ValidateKey(path);
        ArgumentNullException.ThrowIfNull(content);
        var grainKey = this.GetPrimaryKeyString();
        var bytes = Encoding.UTF8.GetBytes(content);
        if (bytes.Length > 16 * 1024 * 1024)
            throw new InvalidDataException("Virtual files must not exceed 16 MiB.");
        await objectStore.WriteAsync(ObjectStoreIdentity.Scope("agent-session", grainKey), path,
            bytes, "text/plain; charset=utf-8", cancellationToken);
        var entry = new FileEntry
        {
            Path = path,
            ObjectKey = path,
            SizeBytes = Encoding.UTF8.GetByteCount(content),
            LastModified = DateTimeOffset.UtcNow,
        };
        state.State.Files[path] = entry;
        await state.WriteStateAsync(cancellationToken);
        LogFileWritten(path, entry.SizeBytes);
    }

    /// <summary>Returns the text content of the file at the given virtual path.</summary>
    /// <param name="path">Relative virtual path to read.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The UTF-8 text content of the file.</returns>
    /// <exception cref="FileNotFoundException">When no file exists at <paramref name="path"/>.</exception>
    public async Task<string> ReadFileAsync(string path, CancellationToken cancellationToken = default)
    {
        _ = ObjectStoreIdentity.ValidateKey(path);
        cancellationToken.ThrowIfCancellationRequested();
        if (!state.State.Files.TryGetValue(path, out var entry))
            throw new FileNotFoundException($"File not found in agent virtual FS: '{path}'", path);
        var bytes = await objectStore.ReadAsync(ObjectStoreIdentity.Scope("agent-session", this.GetPrimaryKeyString()),
            entry.ObjectKey, 16 * 1024 * 1024, cancellationToken);
        LogFileRead(path);
        return new UTF8Encoding(false, true).GetString(bytes);
    }

    /// <summary>Returns all file entries whose virtual path starts with the given prefix.</summary>
    /// <param name="prefix">Directory prefix to filter by, or empty to list all files.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A read-only list of matching <see cref="FileEntry"/> records.</returns>
    public Task<IReadOnlyList<FileEntry>> ListFilesAsync(string prefix = "", CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.IsNullOrEmpty(prefix))
            _ = ObjectStoreIdentity.ValidateKey(prefix.TrimEnd('/'));
        IReadOnlyList<FileEntry> result = state.State.Files.Values
            .Where(f => string.IsNullOrEmpty(prefix) || f.Path.StartsWith(prefix, StringComparison.Ordinal))
            .ToList()
            .AsReadOnly();
        return Task.FromResult(result);
    }

    /// <summary>Deletes the stored object before removing the virtual path from the durable index.</summary>
    /// <param name="path">Relative virtual path to delete.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    public async Task DeleteFileAsync(string path, CancellationToken cancellationToken = default)
    {
        _ = ObjectStoreIdentity.ValidateKey(path);
        cancellationToken.ThrowIfCancellationRequested();
        if (!state.State.Files.TryGetValue(path, out var entry))
            return;
        await objectStore.DeleteAsync(ObjectStoreIdentity.Scope("agent-session", this.GetPrimaryKeyString()),
            entry.ObjectKey, cancellationToken);
        _ = state.State.Files.Remove(path);
        await state.WriteStateAsync(cancellationToken);
        LogFileDeleted(path);
    }

    /// <summary>Returns whether a file exists at the given virtual path.</summary>
    /// <param name="path">Relative virtual path to check.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns><c>true</c> when the file exists; otherwise <c>false</c>.</returns>
    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        _ = ObjectStoreIdentity.ValidateKey(path);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(state.State.Files.ContainsKey(path));
    }

    #endregion
}
