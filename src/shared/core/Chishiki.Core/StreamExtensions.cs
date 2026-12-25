// -----------------------------------------------------------------------------
// File:        StreamExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Extension methods for streams and byte arrays providing string/byte encoding conversions.
// Created:     2024-04-15
// Modified:    2026-05-04
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using System.Text;

namespace Chishiki;

/// <summary>Extension methods for streams and byte arrays providing string/byte encoding conversions.</summary>
public static class StreamExtensions
{
    /// <summary>Converts a byte array to a string using the specified encoding.</summary>
    /// <param name="data">The byte array to convert.</param>
    /// <param name="encoding">The encoding to use for conversion. Defaults to the system default encoding if not specified.</param>
    /// <returns>A string representation of the byte array.</returns>
    public static string AsString(this byte[] data, Encoding? encoding = null) =>
        new((encoding ?? Encoding.UTF8).GetChars(data));

    /// <summary>
    /// Gets a stream from a string using the specified encoding. If no encoding is provided, UTF-8 is used by default.
    /// </summary>
    /// <param name="data">The string to convert to a stream.</param>
    /// <param name="encoding">The encoding to use for conversion. Defaults to UTF-8 if not specified.</param>
    /// <returns>A memory stream containing the encoded bytes of the string.</returns>
    public static Stream AsStream(this string data, Encoding? encoding = null) =>
        new MemoryStream((encoding ?? Encoding.UTF8).GetBytes(data));

    /// <summary>Converts a string to a byte array using the specified encoding.</summary>
    /// <param name="data">The string to convert.</param>
    /// <param name="encoding">The encoding to use for conversion. Defaults to the system default encoding if not specified.</param>
    /// <returns>A byte array representation of the string.</returns>
    public static byte[] AsBytes(this string data, Encoding? encoding = null) =>
        (encoding ?? Encoding.UTF8).GetBytes(data);

    /// <summary>Converts a memory stream to a string using the specified encoding.</summary>
    /// <param name="stream">The memory stream to convert.</param>
    /// <param name="encoding">The encoding to use for conversion. Defaults to the system default encoding if not specified.</param>
    /// <returns>A string representation of the memory stream contents.</returns>
    public static string AsString(this MemoryStream stream, Encoding? encoding = null) =>
        stream.ToArray().AsString(encoding);

    /// <summary>Converts a stream to a string using the specified encoding.</summary>
    /// <param name="stream">The memory stream to convert.</param>
    /// <param name="encoding">The encoding to use for conversion. Defaults to the system default encoding if not specified.</param>
    /// <returns>A string representation of the memory stream contents.</returns>
    public static string AsString(this Stream stream, Encoding? encoding = null)
    {
        if (stream is MemoryStream memoryStream)
        {
            return memoryStream.AsString(encoding);
        }

        using var reader = new StreamReader(stream, encoding ?? Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// Gets the content of a stream as a byte array. If the stream is a MemoryStream, it returns the underlying byte array directly; otherwise, it copies the stream to a new MemoryStream and returns its byte array.
    /// </summary>
    /// <param name="stream">The stream to convert to a byte array.</param>
    /// <returns>A byte array representation of the stream's content.</returns>
    public static byte[] ToByteArray(this Stream stream)
    {
        if (stream is MemoryStream memoryStream)
        {
            return memoryStream.ToArray();
        }
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
}
