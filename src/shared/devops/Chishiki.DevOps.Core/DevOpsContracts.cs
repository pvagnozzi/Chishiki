// -----------------------------------------------------------------------------
// File:        DevOpsContracts.cs
// Author:      Piergiorgio Vagnozzi
// Description: Authentication, transport configuration and responses for DevOps APIs.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace Chishiki.DevOps;

/// <summary>Supplies authentication per request, allowing application-managed token renewal.</summary>
public interface IDevOpsCredential
{
    /// <summary>Obtains authentication without exposing secrets in diagnostic output.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An authorization header, or null for anonymous access.</returns>
    ValueTask<AuthenticationHeaderValue?> GetAuthorizationAsync(CancellationToken cancellationToken = default);
}

/// <summary>Provides anonymous access, bearer tokens, PATs or renewable credentials.</summary>
public sealed class DevOpsCredential : IDevOpsCredential
{
    /// <summary>The application-owned asynchronous token provider.</summary>
    private readonly Func<CancellationToken, ValueTask<AuthenticationHeaderValue?>> provider;

    /// <summary>Creates renewable credentials; the application manages token lifetime and scopes.</summary>
    /// <param name="provider">Called independently for each HTTP request.</param>
    public DevOpsCredential(Func<CancellationToken, ValueTask<AuthenticationHeaderValue?>> provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        this.provider = provider;
    }

    /// <summary>Gets credentials for public endpoints.</summary>
    public static DevOpsCredential Anonymous { get; } = new(_ => ValueTask.FromResult<AuthenticationHeaderValue?>(null));

    /// <summary>Creates bearer authentication for GitHub or Microsoft Entra access tokens.</summary>
    /// <param name="token">A nonempty access token; obtain it from a secret provider.</param>
    /// <returns>Bearer credentials.</returns>
    public static DevOpsCredential Bearer(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        var header = new AuthenticationHeaderValue("Bearer", token);
        return new(_ => ValueTask.FromResult<AuthenticationHeaderValue?>(header));
    }

    /// <summary>Creates Azure DevOps personal-access-token Basic authentication.</summary>
    /// <param name="token">A nonempty PAT; obtain it from a secret provider.</param>
    /// <returns>Basic credentials with an empty username.</returns>
    public static DevOpsCredential PersonalAccessToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        var header = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + token)));
        return new(_ => ValueTask.FromResult<AuthenticationHeaderValue?>(header));
    }

    /// <inheritdoc />
    public ValueTask<AuthenticationHeaderValue?> GetAuthorizationAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return provider(cancellationToken);
    }
}

/// <summary>Configures bounded requests to one explicitly trusted HTTPS API root.</summary>
public sealed record DevOpsClientOptions
{
    /// <summary>Gets the HTTPS API root, including an organization or Enterprise prefix when required.</summary>
    public required Uri BaseUri { get; init; }

    /// <summary>Gets the request-scoped credential provider.</summary>
    public IDevOpsCredential Credential { get; init; } = DevOpsCredential.Anonymous;

    /// <summary>Gets the whole-request timeout, including response-body consumption.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(100);

    /// <summary>Gets the maximum buffered JSON or binary response size in bytes.</summary>
    public int MaximumResponseBytes { get; init; } = 16 * 1024 * 1024;

    /// <summary>Gets the maximum serialized JSON request size in bytes.</summary>
    public int MaximumRequestBytes { get; init; } = 16 * 1024 * 1024;

    /// <summary>Gets the maximum number of pages permitted by asynchronous enumeration.</summary>
    public int MaximumPages { get; init; } = 10000;
}

/// <summary>Retains status and response headers without retaining an HTTP response lifetime.</summary>
/// <typeparam name="T">The deserialized JSON type.</typeparam>
/// <param name="Value">The JSON value; absent for an empty successful response.</param>
/// <param name="StatusCode">The HTTP status.</param>
/// <param name="Headers">Response headers, including ETag, rate limits and continuation tokens.</param>
public sealed record DevOpsResponse<T>(T? Value, HttpStatusCode StatusCode, IReadOnlyDictionary<string, string[]> Headers)
{
    /// <summary>Gets the first value of a response header.</summary>
    /// <param name="name">Case-insensitive header name.</param>
    /// <returns>The first value, or null.</returns>
    public string? Header(string name) => Headers.TryGetValue(name, out var values) ? values.FirstOrDefault() : null;
}

/// <summary>Reports a non-success HTTP status without including credentials, URLs or server bodies.</summary>
public sealed class DevOpsApiException : HttpRequestException
{
    /// <summary>Creates a safe HTTP failure description.</summary>
    /// <param name="statusCode">The response status.</param>
    /// <param name="requestId">The server correlation identifier, when present.</param>
    /// <param name="retryAfter">The server retry guidance, when present.</param>
    public DevOpsApiException(HttpStatusCode statusCode, string? requestId, TimeSpan? retryAfter)
        : base($"The DevOps API returned HTTP {(int)statusCode}.", null, statusCode)
    {
        RequestId = requestId;
        RetryAfter = retryAfter;
    }

    /// <summary>Gets the server correlation identifier.</summary>
    public string? RequestId { get; }

    /// <summary>Gets retry guidance; writes are never automatically replayed.</summary>
    public TimeSpan? RetryAfter { get; }
}
