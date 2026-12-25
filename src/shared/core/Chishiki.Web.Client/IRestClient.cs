// -----------------------------------------------------------------------------
// File:        IRestClient.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for IRestClient.
// Created:     2026-06-11
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Web.Client;

/// <summary>
/// Represents a client for making REST API calls. This interface defines methods for sending HTTP requests and receiving responses from RESTful services.
/// </summary>
public interface IRestClient : IDisposable
{
    /// <summary>
    /// Sends an asynchronous GET request to the specified URL and returns the result as a <see cref="RestResult"/> object.
    /// </summary>
    /// <param name="url">The URL to send the GET request to.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="RestResult"/>.</returns>
    Task<RestResult> GetAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends an asynchronous POST request to the specified URL with the provided content and returns the result as a <see cref="RestResult"/> object.
    /// </summary>
    /// <param name="url">The URL to send the POST request to.</param>
    /// <param name="content">The content to include in the POST request.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="RestResult"/>.</returns>
    Task<RestResult> PostAsync(string url, RestContent content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends an asynchronous PUT request to the specified URL with the provided content and returns the result as a <see cref="RestResult"/> object.
    /// </summary>
    /// <param name="url">The URL to send the PUT request to.</param>
    /// <param name="content">The content to include in the PUT request.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="RestResult"/>.</returns>
    Task<RestResult> PutAsync(string url, RestContent content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends an asynchronous DELETE request to the specified URL and returns the result as a <see cref="RestResult"/> object.
    /// </summary>
    /// <param name="url">The URL to send the DELETE request to.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="RestResult"/>.</returns>
    Task<RestResult> DeleteAsync(string url, CancellationToken cancellationToken = default);
}
