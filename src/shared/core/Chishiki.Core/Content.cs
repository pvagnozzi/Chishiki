// -----------------------------------------------------------------------------
// File:        Content.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for Content.
// Created:     2026-09-27
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text;

namespace Chishiki;

/// <summary>Represents disposable content backed by a stream.</summary>
/// <param name="stream">The stream containing the content.</param>
public class Content(Stream stream) : Disposable
{
    /// <summary>
    /// Gets the stream content of the <see cref="Content"/> instance.
    /// </summary>
    public Stream Stream { get; } = stream;

    /// <summary>
    /// Initializes a new instance of the <see cref="Content"/> class with the specified text content.
    /// </summary>
    /// <param name="text">The text content to initialize the <see cref="Content"/> instance with.</param>
    /// <param name="encoding">The encoding to use when converting the text to a byte array. Defaults to <see cref="Encoding.UTF8"/> if not provided.</param>
    public Content(string text, Encoding? encoding = null) : this((encoding ?? Encoding.UTF8).GetBytes(text))
    {
    }

    /// <summary>
    /// Gets the length of the stream content in bytes.
    /// </summary>
    /// <param name="bytes">The byte array to initialize the <see cref="Content"/> instance with.</param>
    public Content(byte[] bytes) : this(new MemoryStream(bytes))
    {
    }

    /// <summary>
    /// Gets the byte array representation of the stream content. If the stream is null, it returns an empty byte array.
    /// </summary>
    /// <returns>The byte array representation of the stream content.</returns>
    public byte[] ToByteArray() => Stream?.ToByteArray() ?? [];

    /// <summary>
    /// Gets the text representation of the stream content using the specified encoding. If the stream is null, it returns an empty string.
    /// </summary>
    /// <param name="encoding">The encoding to use for converting the stream to a string. Defaults to UTF-8 if not specified.</param>
    /// <returns>The text representation of the stream content.</returns>
    public string ToString(Encoding? encoding = null) => Stream?.AsString(encoding) ?? string.Empty;

    /// <summary>
    /// Gets the text representation of the stream content using UTF-8 encoding. If the stream is null, it returns an empty string.
    /// </summary>
    /// <returns>The text representation of the stream content.</returns>
    public override string ToString() => ToString(Encoding.UTF8);

    /// <summary>
    /// Disposes the managed resources used by the <see cref="Content"/> class.
    /// </summary>
    protected override void DisposeManaged()
    {
        Stream?.Dispose();
        base.DisposeManaged();
    }
}
