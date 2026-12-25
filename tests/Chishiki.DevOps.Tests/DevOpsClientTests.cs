// -----------------------------------------------------------------------------
// File:        DevOpsClientTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exercises DevOps authentication, CRUD, pagination and transport boundaries.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Chishiki.DevOps.AzureDevOps;
using Chishiki.DevOps.GitHub;
using NUnit.Framework;

namespace Chishiki.DevOps.Tests;

/// <summary>Validates real request construction through isolated HTTP handlers, without live credentials.</summary>
public sealed class DevOpsClientTests
{
    /// <summary>Creates a disposable JSON response.</summary>
    /// <param name="body">The response JSON.</param>
    /// <param name="status">The response status.</param>
    /// <returns>An owned HTTP response.</returns>
    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    /// <summary>Creates bounded test options.</summary>
    /// <param name="root">The test API root.</param>
    /// <returns>Immutable test configuration.</returns>
    private static DevOpsClientOptions Options(string root = "https://api.github.com/") =>
        new() { BaseUri = new Uri(root), Credential = DevOpsCredential.Bearer("test-only-token") };

    /// <summary>Verifies the GitHub typed operation and retention of unknown fields.</summary>
    [Test]
    public async Task GitHubRepositoryPreservesFieldsAndAuthentication()
    {
        using var github = new GitHubClient(Options(), new Handler((request, _) =>
        {
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/repos/team/repo"));
            Assert.That(request.Headers.Authorization!.ToString(), Is.EqualTo("Bearer test-only-token"));
            Assert.That(request.Headers.GetValues("X-GitHub-Api-Version").Single(), Is.EqualTo("2022-11-28"));
            Assert.That(request.Headers.UserAgent.ToString(), Does.Contain("Chishiki-DevOps"));
            return Task.FromResult(Json("{\"id\":12,\"full_name\":\"team/repo\",\"topics\":[\"embedded\"]}"));
        }));
        var response = await github.GetRepositoryAsync("team", "repo");
        Assert.That(response.Value!.Id, Is.EqualTo(12));
        Assert.That(response.Value.FullName, Is.EqualTo("team/repo"));
        Assert.That(response.Value.AdditionalFields["topics"][0].GetString(), Is.EqualTo("embedded"));
    }

    /// <summary>Verifies arbitrary CRUD methods and schema-independent JSON request bodies.</summary>
    /// <param name="verb">The HTTP method.</param>
    [TestCase("GET"), TestCase("POST"), TestCase("PUT"), TestCase("PATCH"), TestCase("DELETE")]
    public async Task GenericResourceSupportsEveryCrudMethod(string verb)
    {
        using var client = new DevOpsHttpClient(Options(), new Handler(async (request, token) =>
        {
            Assert.That(request.Method.Method, Is.EqualTo(verb));
            Assert.That(await request.Content!.ReadAsStringAsync(token), Does.Contain("new-name"));
            return Json("{\"custom_field\":true}");
        }));
        var result = await client.Resource("custom/endpoint").SendAsync<JsonElement>(new HttpMethod(verb), new { name = "new-name" });
        Assert.That(result.Value.GetProperty("custom_field").GetBoolean(), Is.True);
    }

    /// <summary>Rejects root escapes and encoded traversal before the network boundary.</summary>
    /// <param name="path">The untrusted path.</param>
    [TestCase("https://evil.example/token"), TestCase("//evil.example/token"), TestCase("/absolute")]
    [TestCase("../token"), TestCase("safe/%2e%2e/token"), TestCase("safe/%252e%252e/token")]
    [TestCase("safe\\token"), TestCase("safe#fragment"), TestCase("safe/%5ctoken")]
    public async Task UnsafePathsNeverSendCredentials(string path)
    {
        var calls = 0;
        using var client = new DevOpsHttpClient(Options(), new Handler((_, _) => { calls++; return Task.FromResult(Json("{}")); }));
        _ = await Assert.ThrowsAsync<ArgumentException>(async () => await client.SendAsync<JsonElement>(HttpMethod.Get, path));
        Assert.That(calls, Is.Zero);
    }

    /// <summary>Rejects insecure roots.</summary>
    /// <param name="root">The invalid API root.</param>
    [TestCase("http://api.github.com/"), TestCase("https://user:secret@api.github.com/")]
    [TestCase("https://api.github.com/?secret=value"), TestCase("https://api.github.com/#fragment")]
    public void InvalidRootsFail(string root) => Assert.Throws<ArgumentException>(() => new DevOpsHttpClient(Options(root)));

    /// <summary>Does not permit request-level replacement of the credential boundary.</summary>
    /// <param name="header">The forbidden header.</param>
    [TestCase("Authorization"), TestCase("Host"), TestCase("Cookie")]
    public async Task ForbiddenHeadersFail(string header)
    {
        using var client = new DevOpsHttpClient(Options(), new Handler((_, _) => Task.FromResult(Json("{}"))));
        _ = await Assert.ThrowsAsync<ArgumentException>(async () => await client.SendAsync<JsonElement>(HttpMethod.Get, "repos",
            headers: new Dictionary<string, string> { [header] = "override" }));
    }

    /// <summary>Follows multiple GitHub Link pages and retains envelope schemas.</summary>
    [Test]
    public async Task GitHubPaginationFollowsNextLink()
    {
        var calls = 0;
        using var client = new GitHubClient(Options(), new Handler((request, _) =>
        {
            calls++;
            var response = Json("{\"workflow_runs\":[{\"id\":" + calls + "}]}");
            if (calls == 1)
            {
                Assert.That(request.RequestUri!.Query, Does.Contain("per_page=100"));
                response.Headers.Add("Link", "<https://api.github.com/repos/o/r/actions/runs?page=2>; rel=\"next\"");
            }
            return Task.FromResult(response);
        }));
        var values = new List<long>();
        await foreach (var run in client.EnumerateWorkflowRunsAsync("o", "r"))
            values.Add(run.Id);
        Assert.That(values, Is.EqualTo(new long[] { 1, 2 }));
    }

    /// <summary>Rejects foreign continuation destinations before sending a second request.</summary>
    [Test]
    public async Task GitHubPaginationRejectsForeignHost()
    {
        var calls = 0;
        using var client = new GitHubClient(Options(), new Handler((_, _) =>
        {
            calls++;
            var response = Json("[]");
            response.Headers.Add("Link", "<https://evil.example/token>; rel=\"next\"");
            return Task.FromResult(response);
        }));
        _ = await Assert.ThrowsAsync<InvalidDataException>(async () => { await foreach (var _ in client.EnumerateAsync<JsonElement>("repos")) { } });
        Assert.That(calls, Is.EqualTo(1));
    }

    /// <summary>Bounds repeated page loops.</summary>
    [Test]
    public async Task GitHubRepeatedPagesFail()
    {
        using var client = new GitHubClient(Options() with { MaximumPages = 2 }, new Handler((_, _) =>
        {
            var response = Json("[]");
            response.Headers.Add("Link", "<https://api.github.com/repos?page=1>; rel=\"next\"");
            return Task.FromResult(response);
        }));
        _ = await Assert.ThrowsAsync<InvalidDataException>(async () => { await foreach (var _ in client.EnumerateAsync<JsonElement>("repos")) { } });
    }

    /// <summary>Verifies PAT authentication, explicit API versions and escaped continuation tokens.</summary>
    [Test]
    public async Task AzurePaginationRetainsQueryAndEscapesContinuation()
    {
        var calls = 0;
        using var client = new AzureDevOpsClient(Options("https://dev.azure.com/org/") with { Credential = DevOpsCredential.PersonalAccessToken("pat") },
            new Handler((request, _) =>
            {
                calls++;
                Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo(Convert.ToBase64String(Encoding.UTF8.GetBytes(":pat"))));
                Assert.That(request.RequestUri!.Query, Does.Contain("api-version=7.1-preview.2"));
                if (calls == 2)
                    Assert.That(request.RequestUri.Query, Does.Contain("continuationToken=a%2Bb%26c"));
                var response = Json("{\"value\":[{\"id\":\"p" + calls + "\"}]}");
                if (calls == 1)
                    response.Headers.Add("x-ms-continuationtoken", "a+b&c");
                return Task.FromResult(response);
            }));
        var ids = new List<string?>();
        await foreach (var project in client.EnumerateProjectsAsync(new Dictionary<string, string> { ["api-version"] = "7.1-preview.2" }))
            ids.Add(project.Id.GetString());
        Assert.That(ids.Count, Is.EqualTo(2));
        Assert.That(ids[0], Is.EqualTo("p1"));
        Assert.That(ids[1], Is.EqualTo("p2"));
    }

    /// <summary>Follows OData next links without adding REST version parameters.</summary>
    [Test]
    public async Task AzureODataPaginationWorks()
    {
        var calls = 0;
        using var client = new AzureDevOpsClient(Options("https://analytics.dev.azure.com/org/"), new Handler((request, _) =>
        {
            calls++;
            Assert.That(request.RequestUri!.Query, Does.Not.Contain("api-version"));
            Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/org/project/_odata/v4.0-preview/WorkItems"));
            return Task.FromResult(Json(calls == 1
                ? "{\"value\":[1],\"@odata.nextLink\":\"?$skiptoken=abc\"}"
                : "{\"value\":[2]}"));
        }), apiVersion: null);
        var values = new List<int>();
        await foreach (var item in client.EnumerateAsync<int>("project/_odata/v4.0-preview/WorkItems"))
            values.Add(item);
        Assert.That(values.Count, Is.EqualTo(2));
        Assert.That(values[0], Is.EqualTo(1));
        Assert.That(values[1], Is.EqualTo(2));
    }

    /// <summary>Produces the Azure work-item JSON Patch media type and escaped work-item type.</summary>
    [Test]
    public async Task AzureWorkItemUsesJsonPatch()
    {
        using var client = new AzureDevOpsClient(Options("https://dev.azure.com/org/"), new Handler(async (request, token) =>
        {
            Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("application/json-patch+json"));
            Assert.That(request.RequestUri!.AbsolutePath, Does.Contain("workitems/$User%20Story"));
            Assert.That(await request.Content.ReadAsStringAsync(token), Does.Contain("System.Title"));
            return Json("{\"id\":1,\"fields\":{\"System.Title\":\"Title\"}}");
        }));
        var result = await client.CreateWorkItemAsync("project", "User Story", [new { op = "add", path = "/fields/System.Title", value = "Title" }]);
        Assert.That(result.Value!.Id.GetInt32(), Is.EqualTo(1));
    }

    /// <summary>Selects the documented cloud service host explicitly.</summary>
    /// <param name="service">The service.</param>
    /// <param name="host">The expected host.</param>
    [TestCase(AzureDevOpsService.Core, "dev.azure.com"), TestCase(AzureDevOpsService.Release, "vsrm.dev.azure.com")]
    [TestCase(AzureDevOpsService.Graph, "vssps.dev.azure.com"), TestCase(AzureDevOpsService.Entitlements, "vsaex.dev.azure.com")]
    [TestCase(AzureDevOpsService.Feeds, "feeds.dev.azure.com"), TestCase(AzureDevOpsService.Packages, "pkgs.dev.azure.com")]
    [TestCase(AzureDevOpsService.Analytics, "analytics.dev.azure.com"), TestCase(AzureDevOpsService.Profiles, "app.vssps.visualstudio.com")]
    public void CloudServiceRootsAreExplicit(AzureDevOpsService service, string host)
    {
        using var client = AzureDevOpsClient.Create("org", DevOpsCredential.Anonymous, service);
        Assert.That(client.BaseUri.Host, Is.EqualTo(host));
    }

    /// <summary>Retains GraphQL errors even when HTTP succeeded.</summary>
    [Test]
    public async Task GraphQLRetainsPartialDataAndErrors()
    {
        using var github = new GitHubClient(Options("https://enterprise.example/api/v3/"));
        using var graphql = github.CreateGraphQLClient(new Handler(async (request, token) =>
        {
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/api/graphql"));
            Assert.That(await request.Content!.ReadAsStringAsync(token), Does.Contain("variables"));
            return Json("{\"data\":{\"viewer\":null},\"errors\":[{\"message\":\"denied\"}],\"extensions\":{\"cost\":1}}");
        }));
        var result = await graphql.ExecuteAsync<JsonElement>("query Test { viewer { login } }", new { id = 1 }, "Test");
        Assert.That(result.Value!.Errors!.Value[0].GetProperty("message").GetString(), Is.EqualTo("denied"));
    }

    /// <summary>Preserves status and retry metadata without leaking an error body or replaying writes.</summary>
    [Test]
    public async Task RateLimitDoesNotReplayWritesOrExposeSecrets()
    {
        var calls = 0;
        using var client = new DevOpsHttpClient(Options(), new Handler((_, _) =>
        {
            calls++;
            var response = Json("{\"secret\":\"private-server-content\"}", HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(2));
            response.Headers.Add("X-GitHub-Request-Id", "correlation");
            return Task.FromResult(response);
        }));
        var exception = await Assert.ThrowsAsync<DevOpsApiException>(async () => await client.SendAsync<JsonElement>(HttpMethod.Post, "issues", new { title = "test" }));
        Assert.That(exception!.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(exception.RetryAfter, Is.EqualTo(TimeSpan.FromSeconds(2)));
        Assert.That(exception.RequestId, Is.EqualTo("correlation"));
        Assert.That(exception.ToString(), Does.Not.Contain("private-server-content"));
        Assert.That(calls, Is.EqualTo(1));
    }

    /// <summary>Bounds actual bytes and serialized JSON requests.</summary>
    [Test]
    public async Task RequestAndResponseLimitsAreEnforced()
    {
        var calls = 0;
        using var client = new DevOpsHttpClient(Options() with { MaximumRequestBytes = 4, MaximumResponseBytes = 4 },
            new Handler((_, _) => { calls++; return Task.FromResult(Json("12345")); }));
        _ = await Assert.ThrowsAsync<InvalidDataException>(async () => await client.SendAsync<JsonElement>(HttpMethod.Post, "items", new { title = "too large" }));
        Assert.That(calls, Is.Zero);
        _ = await Assert.ThrowsAsync<InvalidDataException>(async () => await client.DownloadAsync("items"));
        Assert.That(calls, Is.EqualTo(1));
    }

    /// <summary>Observes cancellation before token acquisition or transport.</summary>
    [Test]
    public async Task PreCancellationNeverSends()
    {
        using var client = new DevOpsHttpClient(Options(), new Handler((_, _) => throw new AssertionException("Transport must not run.")));
        using var source = new CancellationTokenSource();
        source.Cancel();
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () => await client.SendAsync<JsonElement>(HttpMethod.Get, "items", cancellationToken: source.Token));
    }

    /// <summary>Renews credentials independently for each request and handles empty successful responses.</summary>
    [Test]
    public async Task RenewableCredentialsAndEmptyResponsesWork()
    {
        var count = 0;
        var credential = new DevOpsCredential(_ => ValueTask.FromResult<AuthenticationHeaderValue?>(new("Bearer", (++count).ToString(CultureInfo.InvariantCulture))));
        using var client = new DevOpsHttpClient(Options() with { Credential = credential }, new Handler((request, _) =>
        {
            Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo(count.ToString(CultureInfo.InvariantCulture)));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }));
        _ = await client.SendAsync<JsonElement>(HttpMethod.Delete, "items/1");
        var response = await client.SendAsync<JsonElement>(HttpMethod.Delete, "items/2");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(response.Value.ValueKind, Is.EqualTo(JsonValueKind.Undefined));
        Assert.That(count, Is.EqualTo(2));
    }

    /// <summary>Obtains signed download locations without automatically forwarding credentials to another host.</summary>
    [Test]
    public async Task SignedDownloadRedirectRequiresExplicitSecondClient()
    {
        var calls = 0;
        using var client = new DevOpsHttpClient(Options(), new Handler((_, _) =>
        {
            calls++;
            var response = new HttpResponseMessage(HttpStatusCode.Found);
            response.Headers.Location = new Uri("https://storage.example/file.zip?signature=test");
            return Task.FromResult(response);
        }));
        var result = await client.GetDownloadLocationAsync("artifacts/1/zip");
        Assert.That(result.Value!.Host, Is.EqualTo("storage.example"));
        Assert.That(calls, Is.EqualTo(1));
        _ = await Assert.ThrowsAsync<DevOpsApiException>(async () => await client.DownloadAsync("artifacts/1/zip"));
    }

    /// <summary>Bounds response bodies even when the server supplies no Content-Length.</summary>
    [Test]
    public async Task UnknownResponseLengthStillEnforcesActualByteLimit()
    {
        using var client = new DevOpsHttpClient(Options() with { MaximumResponseBytes = 4 }, new Handler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new TestContent(false) })));
        _ = await Assert.ThrowsAsync<InvalidDataException>(async () => await client.DownloadAsync("items"));
    }

    /// <summary>Applies the request deadline to response-body consumption, not just headers.</summary>
    [Test]
    public async Task DeadlineIncludesResponseBody()
    {
        using var client = new DevOpsHttpClient(Options() with { Timeout = TimeSpan.FromMilliseconds(40) }, new Handler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new TestContent(true) })));
        _ = await Assert.ThrowsAsync<TaskCanceledException>(async () => await client.DownloadAsync("items"));
    }

    /// <summary>Supplies an unknown-length body or a cancellation-aware stalled body.</summary>
    /// <param name="delay">Whether to delay body availability.</param>
    private sealed class TestContent(bool delay) : HttpContent
    {
        /// <summary>Reports an unknown content length.</summary>
        /// <inheritdoc />
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
        /// <summary>Provides content serialization when requested by the framework.</summary>
        /// <inheritdoc />
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync("12345"u8.ToArray()).AsTask();
        /// <summary>Provides a stream while honoring the transport's body-consumption deadline.</summary>
        /// <inheritdoc />
        protected override async Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken)
        {
            if (delay)
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new MemoryStream("12345"u8.ToArray(), writable: false);
        }
    }

    /// <summary>Implements a deterministic isolated owned HTTP transport.</summary>
    /// <param name="send">Request callback.</param>
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        /// <summary>Delegates each HTTP request to the test callback.</summary>
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
