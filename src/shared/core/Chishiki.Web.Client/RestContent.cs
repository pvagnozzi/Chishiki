// -----------------------------------------------------------------------------
// File:        RestContent.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for RestContent.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Web.Client;

/// <summary>
/// Represents the content type of a REST API request or response.
/// </summary>
public enum RestContentType
{
    /// <summary>
    /// Represents JSON content type (application/json).
    /// </summary>
    Json,

    /// <summary>
    /// Represents XML content type (application/xml).
    /// </summary>
    Xml,

    /// <summary>
    /// Represents plain text content type (text/plain).
    /// </summary>
    Text,

    /// <summary>
    /// Represents binary stream content type (application/octet-stream).
    /// </summary>
    Stream,

    /// <summary>
    /// Represents form URL-encoded content type (application/x-www-form-urlencoded).
    /// </summary>
    FormUrlEncoded,

    /// <summary>
    /// Represents multipart form data content type (multipart/form-data).
    /// </summary>
    MultipartFormData
}

/// <summary>
/// Represents the content of a REST API response.
/// </summary>
public class RestContent : Disposable
{
    /// <summary>
    /// Stream content of the response, if applicable.
    /// </summary>
    private readonly Stream? _stream;

    /// <summary>
    /// Text content of the response, if applicable.
    /// </summary>
    private readonly string? _text;

    /// <summary>
    /// Initializes a new instance of the <see cref="RestContent"/> class with the specified text content and content type.
    /// </summary>
    /// <param name="content">The text content of the response.</param>
    /// <param name="contentType">The content type of the response.</param>
    public RestContent(string content = "", RestContentType contentType = RestContentType.Json)
    {
        _text = content;
        ContentType = contentType;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RestContent"/> class with the specified stream content and content type.
    /// </summary>
    /// <param name="content">The stream content of the response.</param>
    /// <param name="contentType">The content type of the response.</param>
    public RestContent(Stream content, RestContentType contentType = RestContentType.Json)
    {
        _stream = content;
        ContentType = contentType;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RestContent"/> class with the specified byte array content and content type.
    /// </summary>
    /// <param name="content">The byte array content of the response.</param>
    /// <param name="contentType"></param>
    public RestContent(byte[] content, RestContentType contentType = RestContentType.Json)
    {
        _stream = new MemoryStream(content);
        ContentType = contentType;
    }

    /// <summary>
    /// Gets the content of the response.
    /// </summary>
    public string ContentText => _text is not null ? _text : _stream is not null ? _stream.AsString() : string.Empty;

    /// <summary>
    /// Gets the content stream of the response.
    /// </summary>  
    public Stream ContentStream => _stream is not null ? _stream : !string.IsNullOrEmpty(_text) ? _text.AsStream() : Stream.Null;

    /// <summary>
    /// Gets the content of the response as a byte array.
    /// </summary>
    public byte[] ContentBinary => _stream is not null ? _stream.ToByteArray() : !string.IsNullOrEmpty(_text) ? _text.AsBytes() : [];

    /// <summary>
    /// Gets the content type of the response.
    /// </summary>
    public RestContentType ContentType { get; }

    /// <summary>
    /// Disposes the managed resources used by the <see cref="RestContent"/> instance.
    /// </summary>
    protected override void DisposeManaged()
    {
        _stream?.Dispose();
        base.DisposeManaged();
    }
}
