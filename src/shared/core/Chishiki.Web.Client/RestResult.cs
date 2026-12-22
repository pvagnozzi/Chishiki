// -----------------------------------------------------------------------------
// File:        RestResult.cs
// Author:      Piergiorgio Vagnozzi
// Description: Represents the result of a REST API call, including the response content, HTTP status code, and an optional message.
// Created:     2024-07-08
// Modified:    2026-09-02
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;

namespace Chishiki.Web.Client;

/// <summary>
/// Represents the result of a REST API call, including the response content, HTTP status code, and an optional message.
/// </summary>
public record RestResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RestResult"/> record.
    /// </summary>
    public RestResult()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RestResult"/> record with the specified content, status code, and message.
    /// </summary>
    /// <param name="content">The content of the response.</param>
    /// <param name="statusCode">The HTTP status code of the response.</param>
    /// <param name="message">An optional message associated with the response.</param>
    public RestResult(RestContent content, HttpStatusCode statusCode = HttpStatusCode.OK, string message = "")
    {
        Content = content;
        StatusCode = statusCode;
        Message = message;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RestResult"/> record with the specified text content, status code, and message.
    /// </summary>
    /// <param name="content">The text content of the response.</param>
    /// <param name="statusCode">The HTTP status code of the response.</param>
    /// <param name="message">An optional message associated with the response.</param>
    public RestResult(string content, HttpStatusCode statusCode = HttpStatusCode.OK, string message = "")
        : this(new RestContent(content), statusCode, message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RestResult"/> record with the specified status code and message.
    /// </summary>
    /// <param name="statusCode">The HTTP status code of the response.</param>
    /// <param name="message">An optional message associated with the response.</param>
    public RestResult(HttpStatusCode statusCode, string message = "")
        : this(new RestContent(), statusCode, message)
    {
    }

    /// <summary>
    /// Gets the HTTP status code of the response.
    /// </summary>
    public HttpStatusCode StatusCode { get; init; } = HttpStatusCode.OK;

    /// <summary>
    /// Gets the message associated with the response.
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Gets the content of the response.
    /// </summary>
    public RestContent Content { get; init; } = new();
}
