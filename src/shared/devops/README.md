# Shared DevOps clients

Reusable .NET 11 libraries for **API-driven GitHub and Azure DevOps administration without a browser UI**.

## Structure and coverage contract

| Library | Responsibility |
| --- | --- |
| `Chishiki.DevOps.Core` | `DevOpsClientBase`, credential providers, resource facades, JSON/binary/multipart transport, status/error metadata and strict request boundaries. `DevOpsHttpClient` supports custom service roots and anonymous signed downloads. |
| `Chishiki.DevOps.GitHub` | GitHub REST and GraphQL, repository/organization/user resource facades, selected typed operations and Link pagination. Supports public GitHub and explicitly configured Enterprise roots. |
| `Chishiki.DevOps.AzureDevOps` | Azure DevOps REST, organization/project/team facades, selected typed operations, continuation/OData pagination and explicitly selected separately hosted services. Supports Services and HTTPS Server collection roots. |

**Coverage is not restricted to the convenience methods.** Every documented HTTP endpoint can be addressed with inherited `SendAsync<T>`, `SendContentAsync<T>`, `DownloadAsync` or `Resource(...).SendAsync<T>`. Use `JsonElement`, your own DTO, or the supplied models. Common models preserve undeclared fields through `JsonExtensionData`. This includes newly introduced endpoints and preview APIs without requiring an SDK release.

Named management APIs now cover work tracking and sprint planning, source control, collaboration, automation, security and administrative collections as described below. They construct the documented routes and HTTP representations rather than requiring callers to write REST paths. Request objects and `JsonElement` responses retain custom/provider fields; work items and JSON Patch have dedicated models. This is not a generated, individually typed wrapper for every endpoint in the two constantly evolving API catalogs. Advanced endpoints still have the generic transport fallback. Features not exposed by public APIs, local Git clone/checkout/working-tree operations, CLI-only functions and a browser UI are outside the contract.

## Named work and administration APIs

| Entry point | Implemented management |
| --- | --- |
| `azure.WorkItems` | Get/create/update/delete, 200-item batches, WIQL and saved-query execution, query folders/CRUD, revisions/updates, comments CRUD, field/type/relation metadata, recycle-bin restore/destruction, relation add/remove, binary attachment upload/download, work-item iteration assignment. Updates can prepend a `/rev` test for optimistic concurrency. Comments select `7.1-preview.4` unless overridden. |
| `azure.Sprints` | Project iteration classification create/get/update/delete/children, team iteration list/get/assignment/removal, iteration work items, member capacity, team days off, team settings/area values, backlogs/reordering, boards/columns/rows/card settings/options. Project definitions and team assignments are intentionally separate operations. |
| Azure named collections | Projects, teams, repositories, pull requests, build definitions/builds, pipelines/runs, release definitions/releases, test plans/suites/runs, wikis, service connections, variable groups, environments, pools/queues, policies, hooks, feeds, graph users/groups, entitlements, security namespaces, processes and areas. |
| Azure named actions | Git refs/commits/pushes/items/branches/tags; pull-request threads/reviewers/statuses; build cancellation/timeline/logs/artifacts; pipeline preview/run; release approval/environment updates; wiki pages with safe `If-Match`; ACL/ACE permissions and graph memberships. |
| `github.Issues` | Get/create/update, paginated issue lists, close/reopen, comments CRUD, labels/assignees, locking, timeline and sub-issues. GitHub has no issue DELETE lifecycle: use close or a documented supported GraphQL operation instead. |
| `graphql.Projects` | Organization/user project discovery, project creation/update/delete, item/draft creation and draft conversion, item removal/archive/reorder, fields CRUD, value update/clear, repository/team links, paginated project fields/items/field values and existing iteration assignment. Creation selections retain returned node IDs. All operations retain GraphQL errors alongside partial data. |
| GitHub named collections | Labels, milestones, pull requests, releases, deployments, environments, repository/organization hooks, teams, workflow runs, artifacts, check runs, commit statuses, repository/organization rulesets/variables and gists. Check-run listing uses its separate commit-scoped endpoint. |
| GitHub named actions | File content/upsert/delete, refs/branches/tags and Git blob/tree/commit creation; PR reviews/reviewer requests/merge/branch update; workflow cancel/rerun/jobs/enable/disable; Actions public keys/encrypted secrets; security alerts/SARIF; deployment statuses and organization/team membership/repository access. |

`DevOpsCollectionClient` is the reusable, capability-aware base collection facade: list/get/create/update/delete plus nested resources. It uses the documented PUT/PATCH method, exposes `SupportsCreate`, `SupportsUpdate`, `SupportsDelete`, and rejects unsupported lifecycle methods before I/O. It does not invent DELETE for read-only resources. PUT requests may require a full resource, and some PUT APIs (for example GitHub environments) support create-or-update by resource name.

Collections/actions share the owning client's lifetime and credentials. Azure release, graph, entitlements and feed operations require their respective explicitly selected service roots; they never infer a new host from a response or forward tokens cross-host. API scopes, permissions, server versions and feature plans remain required.

### Work items and sprint planning without web navigation

```csharp
var item = await azure.WorkItems.GetAsync("Firmware", 123, cancellationToken: cancellationToken);
await azure.WorkItems.UpdateAsync("Firmware", 123,
    [new AzureDevOpsPatchOperation("add", "/fields/System.Title", "Verify ESP-IDF driver")],
    expectedRevision: item.Value!.Rev, cancellationToken: cancellationToken);

var sprint = await azure.Sprints.CreateAsync("Firmware", new
{
    name = "Sprint 1",
    attributes = new { startDate = "2026-12-14", finishDate = "2026-12-25" }
}, cancellationToken: cancellationToken);
var iterationId = sprint.Value.GetProperty("identifier").GetString()!;
await azure.Sprints.AssignAsync("Firmware", "Firmware Team", iterationId,
    cancellationToken: cancellationToken);
await azure.WorkItems.AssignToSprintAsync("Firmware", 123, @"Firmware\Sprint 1",
    cancellationToken: cancellationToken);
```

Sprint deletion may require `$reclassifyId`; explicitly choose the replacement classification rather than silently moving work items. Attachment upload and linking are separate operations; use `AttachedFile` relations with the returned attachment URL. Relation indices refer to the latest expanded work item: use revision tests to avoid deleting the wrong link after concurrent edits.

### GitHub ProjectsV2 iterations

```csharp
using var graphql = github.CreateGraphQLClient();
var projects = await graphql.Projects.GetOrganizationProjectsAsync("my-org",
    cancellationToken: cancellationToken);
// Obtain project/item/field/iteration IDs from API responses, not browser URLs.
var details = await graphql.Projects.GetAsync(projectNodeId, cancellationToken: cancellationToken);
var assignment = await graphql.Projects.AssignIterationAsync(projectNodeId, itemNodeId,
    iterationFieldNodeId, iterationId, cancellationToken);
// Inspect assignment.Value.Errors even when HTTP status is 200.
```

GitHub has no Azure-style sprint service. Iterations are ProjectsV2 field configuration, and item assignment uses `updateProjectV2ItemFieldValue`. Read methods expose current/completed iteration definitions and cursors. Field mutation inputs must follow the live public schema: do not invent iteration-date/configuration write fields when the provider does not expose them. GraphQL item/field/value/project pages contain up to 100 nodes and return `pageInfo`; pass `endCursor` until `hasNextPage` is false. REST list pages accept documented `$top`/`$skip` or other query options; generic provider enumerators remain available for automatic continuation/Link paging. Encrypted GitHub secrets must be sealed with the returned public key by an appropriate cryptographic implementation before calling `UpsertActionsSecretAsync`.

## GitHub areas

All paths below are relative to `https://api.github.com/` (or the Enterprise `/api/v3/` root).

| Area | Representative REST resources |
| --- | --- |
| Repositories and Git | `repos/{owner}/{repo}`, `git/blobs`, `git/trees`, `git/commits`, `git/refs`, `contents`, `branches`, branch protection, rulesets, tags, collaborators, forks, deployments, environments, releases and release assets |
| Issues and pull requests | `issues`, `pulls`, comments, reviews, review requests, merge, labels, milestones, assignees, issue dependencies and sub-issues where available |
| Actions and automation | `actions/workflows`, runs, jobs, artifacts, caches, runners, runner groups, secrets, variables, permissions, OIDC configuration and deployment protection rules |
| Security | Code scanning, secret scanning, Dependabot alerts/secrets, advisories, dependency graph/SBOM and security configurations; availability depends on plan, scopes and server version |
| Organizations and enterprise | `orgs/{org}`, `enterprises/{enterprise}`, members, teams, invitations, repositories, policies, billing and audit logs where exposed |
| Users and apps | `user`, `users/{login}`, keys, emails, followers, notifications, `app`, `app/installations`, `installation`, OAuth authorizations and token management |
| Other | Search, gists, checks, statuses, activity, webhooks, packages, projects supported by the chosen API version, Codespaces, Copilot and other published resources |
| GraphQL | Arbitrary queries and mutations, including ProjectsV2 and resources whose full functionality is available through GraphQL |

### GitHub usage

```csharp
using Chishiki.DevOps;
using Chishiki.DevOps.GitHub;
using System.Text.Json;

var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN")
    ?? throw new InvalidOperationException("GITHUB_TOKEN is required.");
using var github = GitHubClient.Create(DevOpsCredential.Bearer(token));

var repository = await github.GetRepositoryAsync("my-org", "firmware", cancellationToken);
var issue = await github.CreateIssueAsync("my-org", "firmware",
    new { title = "Verify MCU documentation", body = "Track the ingestion verification." }, cancellationToken);

// Any method, request schema, response schema or new endpoint remains available.
await github.Repository("my-org", "firmware", "issues/42")
    .SendAsync<JsonElement>(HttpMethod.Patch, new { state = "closed" }, cancellationToken: cancellationToken);

await github.DispatchWorkflowAsync("my-org", "firmware", "ci.yml", "main",
    new { board = "esp32" }, cancellationToken);
await foreach (var run in github.EnumerateWorkflowRunsAsync("my-org", "firmware",
    cancellationToken: cancellationToken))
{
    // Inspect run.Status, run.Conclusion and run.AdditionalFields.
}

// Named list envelopes are explicit; root arrays use itemsProperty: null.
await foreach (var item in github.EnumerateAsync<JsonElement>("search/repositories",
    new Dictionary<string, string> { ["q"] = "org:my-org" }, "items", cancellationToken))
{
    // Search APIs may impose their own maximum accessible result count.
}

using var graphql = github.CreateGraphQLClient();
var graph = await graphql.ExecuteAsync<JsonElement>(
    "query { viewer { login } }", cancellationToken: cancellationToken);
// Inspect graph.Value.Errors: HTTP 200 does not imply GraphQL success.
```

GitHub REST defaults to `X-GitHub-Api-Version: 2022-11-28` and `Accept: application/vnd.github+json`; configure the version/header for newer APIs or Enterprise compatibility. Arbitrary GraphQL variables and operation names are supported. Cursor pagination is driven by your GraphQL selection set and variables; REST Link enumeration does not infer GraphQL cursors.

For Enterprise, construct `GitHubClient` with `BaseUri = new Uri("https://github.example/api/v3/")`. `CreateGraphQLClient()` calculates the corresponding `/api/graphql` endpoint. For nonstandard proxy prefixes configure a `GitHubGraphQLClient` explicitly at the root containing `graphql`.

Release-asset uploads use the separate trusted `https://uploads.github.com/` root. Create a separately owned GitHub client for that root and use `SendContentAsync<JsonElement>` with `ByteArrayContent`, `StreamContent` or `MultipartFormDataContent`, the documented path/query and content type. Never send a PAT to an arbitrary API-returned host.

Secrets APIs require vendor-specific encryption (for example GitHub public-key sealed-box encrypted values). The transport accepts the complete encrypted request; plaintext encryption/key management is deliberately not replaced with fake or insecure encoding. Applications supply an appropriate cryptography implementation and never log secrets.

## Azure DevOps areas

Paths are relative to the **selected service root**, normally `https://dev.azure.com/{organization}/`.

| Area | Representative resources |
| --- | --- |
| Core and teams | `_apis/projects`, teams, processes, operations and resource areas |
| Git and TFVC | `{project}/_apis/git` repositories, refs, items, commits, pushes, pull requests, policies; `{project}/_apis/tfvc` changesets/items and other published TFVC APIs |
| Boards and work tracking | `{project}/_apis/wit` work items, WIQL, queries, revisions, relations, classification nodes, processes; team-scoped `work` iterations, backlogs, boards and capacity |
| Build and pipelines | `{project}/_apis/build`, `pipelines`, YAML runs, definitions, logs, artifacts, approvals, checks, environments, task/agent pools and deployment groups |
| Release | Classic release definitions, releases, deployments, approvals and gates on the Release root |
| Tests | Test plans/suites/cases, runs, results, attachments, configurations, test management and other published `test`/`testplan` resources |
| Artifacts | Feeds, views, upstream sources, permissions, package metadata and content on the Feeds/Packages roots |
| Access and administration | Graph users/groups/memberships, identities, descriptors, entitlements, licensing, security namespaces, ACLs, policies, audit and permissions |
| Integration and collaboration | Service connections (`serviceendpoint`), service hooks (`hooks`), distributed tasks, variable groups, secure files, wiki, dashboards, extensions and notifications |
| Analytics | Project/organization OData, including `$filter`, `$select`, `$expand`, `$orderby` and `@odata.nextLink` |
| Other | Any published REST area through `Organization`, `Project`, `Team`, `Resource` or direct `SendAsync` |

`AzureDevOpsClient.Create` selects these roots explicitly:

| Service | Host |
| --- | --- |
| Core | `dev.azure.com` |
| Release | `vsrm.dev.azure.com` |
| Graph / identities | `vssps.dev.azure.com` |
| Entitlements | `vsaex.dev.azure.com` |
| Feeds | `feeds.dev.azure.com` |
| Package content | `pkgs.dev.azure.com` |
| Analytics | `analytics.dev.azure.com` |
| Profiles / accounts | `app.vssps.visualstudio.com` (no organization prefix) |

Other published service roots, including extension management and organization auditing, are configured explicitly with `DevOpsClientOptions.BaseUri`. Resource-area discovery can be queried with REST, but discovered hosts never automatically receive credentials. Service hosting and supported versions vary across Server releases.

### Azure DevOps usage

```csharp
using Chishiki.DevOps;
using Chishiki.DevOps.AzureDevOps;
using System.Text.Json;

var pat = Environment.GetEnvironmentVariable("AZURE_DEVOPS_PAT")
    ?? throw new InvalidOperationException("AZURE_DEVOPS_PAT is required.");
var credential = DevOpsCredential.PersonalAccessToken(pat);
using var azure = AzureDevOpsClient.Create("my-org", credential);

await foreach (var project in azure.EnumerateProjectsAsync(cancellationToken: cancellationToken))
{
    // The identifier can be a string/GUID/integer depending on the endpoint.
}

await azure.QueueBuildAsync("firmware", new { definition = new { id = 12 }, sourceBranch = "refs/heads/main" }, cancellationToken);
await azure.RunPipelineAsync("firmware", "12", new { templateParameters = new { board = "esp32" } }, cancellationToken);
await azure.CreateWorkItemAsync("firmware", "Bug",
    [new { op = "add", path = "/fields/System.Title", value = "Review ingestion" }],
    cancellationToken: cancellationToken);

// Generic area/resource operations retain every request field.
await azure.Project("firmware", "git", "repositories")
    .SendAsync<JsonElement>(HttpMethod.Get, cancellationToken: cancellationToken);
await azure.Team("firmware", "platform", "work", "teamsettings/iterations")
    .SendAsync<JsonElement>(HttpMethod.Get, cancellationToken: cancellationToken);

using var releases = AzureDevOpsClient.Create("my-org", credential, AzureDevOpsService.Release);
await releases.Project("firmware", "release", "definitions")
    .SendAsync<JsonElement>(HttpMethod.Get, cancellationToken: cancellationToken);

using var graph = AzureDevOpsClient.Create("my-org", credential, AzureDevOpsService.Graph);
await foreach (var user in graph.EnumerateAsync<JsonElement>("_apis/graph/users", cancellationToken: cancellationToken)) { }

using var analytics = AzureDevOpsClient.Create("my-org", credential, AzureDevOpsService.Analytics);
await foreach (var row in analytics.EnumerateAsync<JsonElement>("firmware/_odata/v4.0-preview/WorkItems",
    new Dictionary<string, string> { ["$select"] = "WorkItemId,Title", ["$filter"] = "WorkItemType eq 'Bug'" },
    cancellationToken: cancellationToken)) { }
```

REST defaults to `api-version=7.1`; Graph/entitlement/profile factories use `7.1-preview.1`; Analytics has no REST version parameter. **Each endpoint's documented version takes precedence**: supply a version in the query or construct a client with the needed default. A version embedded in the path query also overrides the default.

Azure continuation tokens are preserved and escaped, not interpreted as offsets. Configure `continuationParameter` for endpoints with a different parameter name. Endpoints using `$skip`/`$top`, page numbers or operation-specific pagination without a continuation header/next link must be paged explicitly through `SendAsync`; enumeration does not invent a pagination contract.

For Server, configure a trusted HTTPS collection URI, for example `https://server.example/tfs/DefaultCollection/`, and the supported API version. Custom `HttpClientHandler` credentials can implement integrated authentication; handlers remain application-configured and must not follow redirects.

## Authentication and dependency injection

- GitHub: public anonymous reads, PATs, OAuth tokens, GitHub App JWTs or installation tokens through bearer credentials.
- Azure DevOps: PAT Basic authentication or Microsoft Entra access tokens through bearer credentials.
- `new DevOpsCredential(async cancellationToken => ...)` integrates an application-owned token provider such as MSAL/Azure Identity or a GitHub installation-token cache. It is called **for every request**, including continuation pages. The application controls renewal, scopes, app registration, consent and secure secret storage.
- Tokens must have vendor-required repository/organization/project permissions; client code cannot bypass scopes, licenses, rate limits or administrative restrictions. Noninteractive app/service-principal credentials avoid browser login, but issuance/consent still happens outside these libraries.

```csharp
services.AddGitHubClient(new DevOpsClientOptions
{
    BaseUri = new Uri("https://api.github.com/"),
    Credential = githubCredential
});
services.AddAzureDevOpsClient(new DevOpsClientOptions
{
    BaseUri = new Uri("https://dev.azure.com/my-org/"),
    Credential = azureCredential
});
// GraphQL has an independently configured service registration.
services.AddGitHubGraphQLClient(new DevOpsClientOptions
{
    BaseUri = new Uri("https://api.github.com/"),
    Credential = githubCredential
});
```

The DI container owns singleton client disposal. For multiple organizations or separately hosted services use separately owned instances or application-specific keyed registrations. A custom handler factory must return a **new** owned pipeline; never share one disposable handler between clients. Standard redirects are disabled, default cookies are disabled, standard TLS verification is retained and pooled connections rotate every ten minutes.

## Transport and operational guarantees

- Async operations support cancellation. The default 100-second deadline includes credential acquisition, headers and body consumption.
- JSON requests and buffered responses default to 16 MiB; response limits check **actual bytes**, not just `Content-Length`. Binary downloads are bounded buffers, not unbounded large-artifact streaming. Raise limits deliberately or use an application-managed large-file download pipeline.
- Custom `HttpContent` supports multipart/binary/JSON Patch. The method **takes ownership of content even on failure**; callers enforce custom upload-stream size limits. JSON serialization is buffered; the request-size check occurs after serialization.
- Response metadata includes ETag, correlation/rate-limit headers, status and continuation headers. Use request headers for `If-Match`, `If-None-Match`, `Range` and representations. HTTP non-success, including 304, produces `DevOpsApiException` with status/retry guidance; handle 304 explicitly when using conditional reads.
- No automatic retry/replay, especially for writes. After a timeout a mutation may already have succeeded; reconcile with the server before retrying. For 429/503 use `RetryAfter` and bounded application retry policies.
- Authentication/Host/Cookie overrides, fragments, absolute resource URLs and path traversal are rejected. Identifiers use `Segment`; query values are URI-escaped separately. Double-encoded resource paths are deliberately rejected.
- Pagination bounds default to 10,000 pages. Repeated pages and foreign/root-escaping continuation URLs fail rather than silently returning partial success. GraphQL partial errors remain visible in their envelope.
- API-issued artifact/archive/log redirects use `GetDownloadLocationAsync`, which returns a safe HTTPS location **without visiting it**. The application authorizes that destination and creates an **anonymous** `DevOpsHttpClient` at its trusted storage root. Never forward API authorization to a signed storage URL. Signed URLs themselves are secrets and must not be logged.
- Source-generated logs contain only provider class and HTTP status. Exceptions do not include response bodies, URLs, JSON requests or tokens. Custom handlers/loggers/credential providers must preserve that policy.
- No production credentials, live organization mutation tests, secret encryption implementation, distributed token cache or background polling daemon are bundled. Asynchronous build/release/workflow creation acknowledges server acceptance; callers poll status with GET as required.

## Verification

```powershell
dotnet test .\tests\Chishiki.DevOps.Tests\Chishiki.DevOps.Tests.csproj
dotnet build .\Chishiki.slnx
dotnet test .\Chishiki.slnx
```

Verified locally on 2026-12-13 after the management extension: full non-incremental solution build **0 errors / 0 warnings**; **120 DevOps tests passed** and **828 default solution tests passed**, with no failures. The declaration audit found **0 missing XML comments and 0 header problems** across **608 source/test C# files and 5,666 declarations**. Platform-conditional/hardware and opt-in infrastructure tests are not certified by this default suite.

The DevOps tests exercise HTTP methods/routes, JSON Patch media type and revision tests, work-item/custom-field retention, service batch limits, iteration classification escaping, team assignments/capacity/boards, comments preview version, attachment byte limits, issue collaboration, collection capabilities, source-control/automation actions, GraphQL variables/returned IDs/iteration fields/cursors, and the existing transport security/cancellation/pagination cases. These are isolated handler-based tests, **not live authenticated integration tests**. No private organization, repository, work item, sprint, deployment or permission was modified for verification. Real end-to-end lifecycle certification still requires a disposable authorized tenant/repository, suitable token scopes, the selected service hosts and the deployed server/API schema.

The isolated transport tests cover CRUD schemas, PAT/bearer renewal, GitHub/Enterprise GraphQL, both pagination protocols, unknown-field retention, JSON Patch, service roots, cancellation/body deadlines, actual byte limits, safe error/retry metadata, signed redirects and credential-leak boundaries. They do **not** certify every live vendor endpoint or plan-specific permission combination.

Official references:
- https://docs.github.com/en/rest
- https://docs.github.com/en/rest/using-the-rest-api/using-pagination-in-the-rest-api
- https://docs.github.com/en/graphql
- https://learn.microsoft.com/en-us/rest/api/azure/devops/?view=azure-devops-rest-7.1
- https://learn.microsoft.com/en-us/azure/devops/integrate/get-started/authentication/authentication-guidance
