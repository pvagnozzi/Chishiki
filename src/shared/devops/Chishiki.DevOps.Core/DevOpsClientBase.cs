// -----------------------------------------------------------------------------
// File:        DevOpsClientBase.cs
// Author:      Piergiorgio Vagnozzi
// Description: Bounded authenticated HTTP transport shared by DevOps provider clients.
// Created:     2026-12-13
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Collections.ObjectModel;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Chishiki.DevOps;

/// <summary>Owns a redirect-disabled HTTP transport and exposes all provider REST operations.</summary>
/// <remarks>Custom handlers must not follow redirects. Share long-lived client instances, not one instance per call.</remarks>
public abstract partial class DevOpsClientBase : Disposable
{
    /// <summary>The owned transport.</summary>
    private readonly HttpClient client;
    /// <summary>The optional structured diagnostics sink.</summary>
    private readonly ILogger logger;
    /// <summary>Gets immutable transport settings.</summary>
    protected DevOpsClientOptions Options { get; }
    /// <summary>Gets the normalized trusted API root.</summary>
    public Uri BaseUri { get; }
    /// <summary>Gets web-compatible JSON serialization settings.</summary>
    protected static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web);
    /// <summary>Gets provider-specific default headers.</summary>
    protected virtual IReadOnlyDictionary<string, string> DefaultHeaders => new Dictionary<string, string>();
    /// <summary>Gets provider-specific query defaults, applied only when not explicitly supplied.</summary>
    protected virtual IReadOnlyDictionary<string, string> DefaultQuery => new Dictionary<string, string>();

    /// <summary>Creates an owned client for an explicitly trusted HTTPS root.</summary>
    /// <param name="options">Immutable credentials and request limits.</param>
    /// <param name="handler">Owned handler; null creates a standard sockets handler.</param>
    /// <param name="logger">Optional logger; URLs, bodies and credentials are never logged.</param>
    protected DevOpsClientBase(DevOpsClientOptions options, HttpMessageHandler? handler = null, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.Credential);
        ArgumentNullException.ThrowIfNull(options.BaseUri);
        if (!options.BaseUri.IsAbsoluteUri || options.BaseUri.Scheme != Uri.UriSchemeHttps ||
            options.BaseUri.UserInfo.Length != 0 || options.BaseUri.Query.Length != 0 || options.BaseUri.Fragment.Length != 0)
        {
            throw new ArgumentException("The API root must be an absolute HTTPS URI without credentials, query or fragment.", nameof(options));
        }

        if (options.Timeout <= TimeSpan.Zero || options.Timeout.TotalMilliseconds > uint.MaxValue - 1 ||
            options.MaximumResponseBytes <= 0 || options.MaximumRequestBytes <= 0 || options.MaximumPages <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Request limits must be positive and supported by the timer.");
        }

        Options = options;
        BaseUri = new Uri(options.BaseUri.AbsoluteUri.TrimEnd('/') + "/");
        handler ??= new SocketsHttpHandler
        {
            UseCookies = false,
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(10)
        };
        handler.DisableAutomaticRedirects();
        client = new HttpClient(handler, disposeHandler: true) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
        this.logger = logger ?? NullLogger.Instance;
    }

    /// <summary>Sends any REST operation with an optional JSON body.</summary>
    /// <typeparam name="T">The JSON response type; use JsonElement for unrestricted schemas.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="relativePath">Path relative to the configured API root; absolute URLs are forbidden.</param>
    /// <param name="body">Optional JSON body.</param>
    /// <param name="query">Optional query values, URI-encoded independently.</param>
    /// <param name="headers">Optional request headers, such as If-Match or Accept; authentication cannot be overridden.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Deserialized value, status and response headers.</returns>
    public Task<DevOpsResponse<T>> SendAsync<T>(HttpMethod method, string relativePath, object? body = null,
        IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default) => SendJsonAsync<T>(method, relativePath, body, "application/json", query, headers, cancellationToken);

    /// <summary>Sends bounded JSON using a vendor-specific representation, including JSON Patch.</summary>
    /// <typeparam name="T">The response schema.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="relativePath">The trusted relative API path.</param>
    /// <param name="body">The JSON request body.</param>
    /// <param name="mediaType">The JSON media type.</param>
    /// <param name="query">Optional query values.</param>
    /// <param name="headers">Optional safe request headers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The response and HTTP metadata.</returns>
    public Task<DevOpsResponse<T>> SendJsonAsync<T>(HttpMethod method, string relativePath, object? body, string mediaType,
        IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var contentType = MediaTypeHeaderValue.Parse(mediaType);
        HttpContent? content = null;
        if (body is not null)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(body, body.GetType(), JsonOptions);
            if (bytes.Length > Options.MaximumRequestBytes)
                throw new InvalidDataException("The JSON request exceeds the configured byte limit.");
            content = new ByteArrayContent(bytes);
            content.Headers.ContentType = contentType;
        }
        return SendContentAsync<T>(method, relativePath, content, query, headers, cancellationToken);
    }

    /// <summary>Sends bounded binary content without requiring callers to manage HttpContent lifetime.</summary>
    /// <typeparam name="T">The JSON response schema.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="relativePath">The selected API path.</param>
    /// <param name="bytes">The request bytes.</param>
    /// <param name="mediaType">The content media type.</param>
    /// <param name="query">Optional query values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The response and HTTP metadata.</returns>
    public Task<DevOpsResponse<T>> SendBytesAsync<T>(HttpMethod method, string relativePath, ReadOnlyMemory<byte> bytes,
        string mediaType = "application/octet-stream", IReadOnlyDictionary<string, string>? query = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (bytes.Length > Options.MaximumRequestBytes)
            throw new InvalidDataException("The binary request exceeds the configured byte limit.");
        var contentType = MediaTypeHeaderValue.Parse(mediaType);
        var content = new ByteArrayContent(bytes.ToArray());
        content.Headers.ContentType = contentType;
        return SendContentAsync<T>(method, relativePath, content, query, cancellationToken: cancellationToken);
    }

    /// <summary>Sends arbitrary content, including JSON Patch, binary and multipart bodies.</summary>
    /// <remarks>Takes ownership of content even on failure. Callers bound custom upload streams and select the content type.</remarks>
    /// <typeparam name="T">The JSON response type.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="relativePath">A root-relative API path.</param>
    /// <param name="content">Owned request content, or null.</param>
    /// <param name="query">Optional query values.</param>
    /// <param name="headers">Optional non-authentication headers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Deserialized response and metadata.</returns>
    public async Task<DevOpsResponse<T>> SendContentAsync<T>(HttpMethod method, string relativePath, HttpContent? content = null,
        IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        using (content)
        using (var timeout = CreateTimeout(cancellationToken))
        using (var request = CreateRequest(method, relativePath, content, query, headers))
        {
            request.Headers.Authorization = await Options.Credential.GetAuthorizationAsync(timeout.Token).ConfigureAwait(false);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            EnsureSuccess(response);
            var bytes = await ReadBodyAsync(response, timeout.Token).ConfigureAwait(false);
            var value = bytes.Length == 0 ? default : JsonSerializer.Deserialize<T>(bytes, JsonOptions);
            return new DevOpsResponse<T>(value, response.StatusCode, SnapshotHeaders(response));
        }
    }

    /// <summary>Downloads binary content without JSON conversion or automatic redirect following.</summary>
    /// <param name="relativePath">Root-relative path.</param>
    /// <param name="query">Optional query values.</param>
    /// <param name="headers">Optional headers, including Accept or Range.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Bounded bytes with status and response headers.</returns>
    public async Task<DevOpsResponse<byte[]>> DownloadAsync(string relativePath, IReadOnlyDictionary<string, string>? query = null,
        IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default)
    {
        using var timeout = CreateTimeout(cancellationToken);
        using var request = CreateRequest(HttpMethod.Get, relativePath, null, query, headers);
        request.Headers.Authorization = await Options.Credential.GetAuthorizationAsync(timeout.Token).ConfigureAwait(false);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
        EnsureSuccess(response);
        return new(await ReadBodyAsync(response, timeout.Token).ConfigureAwait(false), response.StatusCode, SnapshotHeaders(response));
    }

    /// <summary>Obtains an API-issued download location without forwarding credentials or following it.</summary>
    /// <param name="relativePath">The artifact, archive, log or asset endpoint.</param>
    /// <param name="query">Optional query values.</param>
    /// <param name="headers">Optional safe request headers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A validated HTTPS location and response metadata; the application must authorize the destination before downloading.</returns>
    public async Task<DevOpsResponse<Uri>> GetDownloadLocationAsync(string relativePath, IReadOnlyDictionary<string, string>? query = null,
        IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default)
    {
        using var timeout = CreateTimeout(cancellationToken);
        using var request = CreateRequest(HttpMethod.Get, relativePath, null, query, headers);
        request.Headers.Authorization = await Options.Credential.GetAuthorizationAsync(timeout.Token).ConfigureAwait(false);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
        if (response.StatusCode is not (System.Net.HttpStatusCode.MovedPermanently or System.Net.HttpStatusCode.Found or
            System.Net.HttpStatusCode.SeeOther or System.Net.HttpStatusCode.TemporaryRedirect or System.Net.HttpStatusCode.PermanentRedirect))
        {
            EnsureSuccess(response);
            throw new InvalidDataException("The download endpoint did not return a redirect location.");
        }
        var location = response.Headers.Location ?? throw new InvalidDataException("The download redirect has no Location header.");
        var absolute = new Uri(request.RequestUri!, location);
        return absolute.Scheme != Uri.UriSchemeHttps || absolute.UserInfo.Length != 0 || absolute.Fragment.Length != 0
            ? throw new InvalidDataException("The download location is not a safe HTTPS URI.")
            : new(absolute, response.StatusCode, SnapshotHeaders(response));
    }

    /// <summary>Creates an unrestricted resource facade for CRUD and custom subresources.</summary>
    /// <param name="relativePath">The resource path.</param>
    /// <returns>A facade sharing this client's lifetime and transport.</returns>
    public DevOpsResourceClient Resource(string relativePath)
    {
        _ = BuildUri(relativePath, null);
        return new DevOpsResourceClient(this, relativePath);
    }

    /// <summary>Validates a continuation URL before credentials can be forwarded.</summary>
    /// <param name="uri">The continuation URL.</param>
    /// <returns>A root-relative path and query.</returns>
    protected string RelativeContinuation(Uri uri)
    {
        if (!uri.IsAbsoluteUri || uri.Scheme != BaseUri.Scheme || uri.IdnHost != BaseUri.IdnHost || uri.Port != BaseUri.Port ||
            uri.UserInfo.Length != 0 || uri.Fragment.Length != 0 || !uri.AbsolutePath.StartsWith(BaseUri.AbsolutePath, StringComparison.Ordinal))
        {
            throw new InvalidDataException("The continuation URL is outside the configured API root.");
        }

        var relative = uri.AbsolutePath[BaseUri.AbsolutePath.Length..] + uri.Query;
        _ = BuildUri(relative, null);
        return relative;
    }

    /// <summary>Escapes one required identifier without allowing path traversal.</summary>
    /// <param name="value">A resource identifier or name.</param>
    /// <returns>The escaped path segment.</returns>
    public static string Segment(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return value is "." or ".." || value.Any(char.IsControl) || value.Contains('/') || value.Contains('\\')
            ? throw new ArgumentException("Identifiers cannot contain separators, controls or traversal segments.", nameof(value))
            : Uri.EscapeDataString(value);
    }

    /// <summary>Builds a validated URI and safely merges query defaults.</summary>
    /// <param name="path">Root-relative path, optionally containing a query.</param>
    /// <param name="query">Additional query values.</param>
    /// <returns>The trusted absolute URI.</returns>
    private Uri BuildUri(string path, IReadOnlyDictionary<string, string>? query)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length != 0 && string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("The API path cannot consist of whitespace.", nameof(path));
        if (Uri.TryCreate(path, UriKind.Absolute, out _) || path.StartsWith('/') || path.Contains('#') || path.Contains('\\') || path.Any(char.IsControl))
            throw new ArgumentException("Only relative API paths without fragments or controls are accepted.", nameof(path));
        var parts = path.Split('?', 2);
        var decoded = Uri.UnescapeDataString(parts[0]);
        if (decoded.Contains('\\') || decoded.Split('/').Any(s => s is "." or "..") || decoded.Any(char.IsControl) ||
            Uri.UnescapeDataString(decoded) != decoded)
        {
            throw new ArgumentException("Encoded traversal and double-encoded paths are forbidden.", nameof(path));
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (parts.Length == 2)
        {
            foreach (var pair in parts[1].Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var item = pair.Split('=', 2);
                values[Uri.UnescapeDataString(item[0])] = item.Length == 2 ? Uri.UnescapeDataString(item[1]) : "";
            }
        }

        if (query is not null)
        {
            foreach (var pair in query)
                values[pair.Key] = pair.Value;
        }
        foreach (var pair in DefaultQuery)
        {
            _ = values.TryAdd(pair.Key, pair.Value);
        }
        var suffix = values.Count == 0 ? "" : "?" + string.Join('&', values.Select(p => Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)));
        var uri = new Uri(BaseUri, parts[0] + suffix);
        return !uri.AbsolutePath.StartsWith(BaseUri.AbsolutePath, StringComparison.Ordinal) || uri.IdnHost != BaseUri.IdnHost || uri.Port != BaseUri.Port
            ? throw new ArgumentException("The path escapes the configured API root.", nameof(path))
            : uri;
    }

    /// <summary>Creates a request without logging its sensitive values.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The validated API path.</param>
    /// <param name="content">Owned request content.</param>
    /// <param name="query">Optional query values.</param>
    /// <param name="headers">Optional safe request headers.</param>
    /// <returns>The disposable request.</returns>
    private HttpRequestMessage CreateRequest(HttpMethod method, string path, HttpContent? content,
        IReadOnlyDictionary<string, string>? query, IReadOnlyDictionary<string, string>? headers)
    {
        ArgumentNullException.ThrowIfNull(method);
        var request = new HttpRequestMessage(method, BuildUri(path, query)) { Content = content };
        try
        {
            request.Headers.UserAgent.ParseAdd("Chishiki-DevOps/1.0");
            request.Headers.Accept.ParseAdd("application/json");
            foreach (var pair in DefaultHeaders)
            {
                _ = request.Headers.Remove(pair.Key);
                request.Headers.Add(pair.Key, pair.Value);
            }
            if (headers is not null)
            {
                foreach (var pair in headers)
                {
                    if (pair.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase) || pair.Key.Equals("Host", StringComparison.OrdinalIgnoreCase) ||
                        pair.Key.Equals("Cookie", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ArgumentException("Authentication, host and cookie overrides are forbidden.", nameof(headers));
                    }

                    _ = request.Headers.Remove(pair.Key);
                    request.Headers.Add(pair.Key, pair.Value);
                }
            }
            return request;
        }
        catch { request.Dispose(); throw; }
    }

    /// <summary>Creates a whole-request cancellation deadline.</summary>
    /// <param name="cancellationToken">The caller cancellation token.</param>
    /// <returns>A linked cancellation source owned by the operation.</returns>
    private CancellationTokenSource CreateTimeout(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        source.CancelAfter(Options.Timeout);
        return source;
    }

    /// <summary>Reads actual bytes with a strict limit even when length headers are absent or false.</summary>
    /// <param name="response">The HTTP response.</param>
    /// <param name="cancellationToken">The whole-request cancellation token.</param>
    /// <returns>The bounded response bytes.</returns>
    private async Task<byte[]> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        return await HttpResponseParser.ReadBytesAsync(response, Options.MaximumResponseBytes, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Records status and rejects failures, including redirects, without replaying writes.</summary>
    /// <param name="response">The response whose status must be checked.</param>
    private void EnsureSuccess(HttpResponseMessage response)
    {
        RequestCompleted(logger, GetType().Name, (int)response.StatusCode);
        if (response.IsSuccessStatusCode)
            return;
        RequestRejected(logger, GetType().Name, (int)response.StatusCode);
        var retry = response.Headers.RetryAfter;
        var delay = retry?.Delta ?? (retry?.Date is { } date ? date - DateTimeOffset.UtcNow : (TimeSpan?)null);
        var id = response.Headers.TryGetValues("X-GitHub-Request-Id", out var github) ? github.FirstOrDefault() :
            response.Headers.TryGetValues("X-VSS-E2EID", out var azure) ? azure.FirstOrDefault() : null;
        throw new DevOpsApiException(response.StatusCode, id, delay < TimeSpan.Zero ? TimeSpan.Zero : delay);
    }

    /// <summary>Copies headers out of the disposable response.</summary>
    /// <param name="response">The HTTP response.</param>
    /// <returns>Case-insensitive copied response headers.</returns>
    private static ReadOnlyDictionary<string, string[]> SnapshotHeaders(HttpResponseMessage response) =>
        new(response.Headers.Concat(response.Content.Headers)
            .ToDictionary(p => p.Key, p => p.Value.ToArray(), StringComparer.OrdinalIgnoreCase));

    /// <summary>Records only the provider and HTTP status.</summary>
    /// <param name="logger">The diagnostics sink.</param>
    /// <param name="provider">The provider class name.</param>
    /// <param name="statusCode">The numeric HTTP status.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "DevOps client {Provider} received HTTP {StatusCode}.")]
    private static partial void RequestCompleted(ILogger logger, string provider, int statusCode);

    /// <summary>Records an HTTP failure without including sensitive server content.</summary>
    /// <param name="logger">The diagnostics sink.</param>
    /// <param name="provider">The provider class name.</param>
    /// <param name="statusCode">The numeric HTTP status.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "DevOps client {Provider} rejected HTTP {StatusCode}.")]
    private static partial void RequestRejected(ILogger logger, string provider, int statusCode);

    /// <summary>Disposes the client and its owned handler; resource facades must not outlive it.</summary>
    protected override void DisposeManaged() => client.Dispose();
}

/// <summary>A reusable resource facade supporting every HTTP method and arbitrary JSON schemas.</summary>
/// <param name="client">The owner client.</param>
/// <param name="path">The root-relative resource path.</param>
public sealed class DevOpsResourceClient(DevOpsClientBase client, string path)
{
    /// <summary>Gets the resource's API path.</summary>
    public string Path { get; } = path;

    /// <summary>Executes CRUD or an API-specific operation on this resource.</summary>
    /// <typeparam name="T">The response schema.</typeparam>
    /// <param name="method">GET, POST, PUT, PATCH, DELETE or another supported method.</param>
    /// <param name="body">Optional JSON body.</param>
    /// <param name="query">Optional query values.</param>
    /// <param name="headers">Optional safe request headers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Response value and metadata.</returns>
    public Task<DevOpsResponse<T>> SendAsync<T>(HttpMethod method, object? body = null,
        IReadOnlyDictionary<string, string>? query = null, IReadOnlyDictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default) => client.SendAsync<T>(method, Path, body, query, headers, cancellationToken);
}
