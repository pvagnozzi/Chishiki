// -----------------------------------------------------------------------------
// File:        ManagementOperationTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exercises source-control, automation, issue collaboration and service-specific lifecycle routes.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Text.Json;
using Chishiki.DevOps.AzureDevOps;
using Chishiki.DevOps.GitHub;
using NUnit.Framework;

namespace Chishiki.DevOps.Tests;

/// <summary>Validates named management actions independently of network credentials.</summary>
public sealed class ManagementOperationTests
{
    /// <summary>Validates GitHub issue collaboration and automation actions.</summary>
    /// <param name="operation">Operation selector.</param>
    /// <param name="verb">Expected method.</param>
    /// <param name="path">Expected path below the repository root.</param>
    [TestCase("Comments", "GET", "issues/12/comments")]
    [TestCase("AddComment", "POST", "issues/12/comments")]
    [TestCase("UpdateComment", "PATCH", "issues/comments/20")]
    [TestCase("DeleteComment", "DELETE", "issues/comments/20")]
    [TestCase("Labels", "POST", "issues/12/labels")]
    [TestCase("ReplaceLabels", "PUT", "issues/12/labels")]
    [TestCase("RemoveLabel", "DELETE", "issues/12/labels/bug")]
    [TestCase("Assign", "POST", "issues/12/assignees")]
    [TestCase("Unassign", "DELETE", "issues/12/assignees")]
    [TestCase("Lock", "PUT", "issues/12/lock")]
    [TestCase("Unlock", "DELETE", "issues/12/lock")]
    [TestCase("SubIssues", "GET", "issues/12/sub_issues")]
    [TestCase("AddSubIssue", "POST", "issues/12/sub_issues")]
    [TestCase("RemoveSubIssue", "DELETE", "issues/12/sub_issue")]
    [TestCase("Close", "PATCH", "issues/12")]
    [TestCase("UpsertFile", "PUT", "contents/src/main.cs")]
    [TestCase("Merge", "PUT", "pulls/12/merge")]
    [TestCase("CancelRun", "POST", "actions/runs/12/cancel")]
    [TestCase("Rerun", "POST", "actions/runs/12/rerun")]
    [TestCase("Secret", "PUT", "actions/secrets/TOKEN")]
    [TestCase("Alert", "PATCH", "dependabot/alerts/12")]
    [TestCase("Checks", "GET", "commits/main/check-runs")]
    public async Task GitHubOperationsUseDocumentedRoutes(string operation, string verb, string path)
    {
        using var client = new GitHubClient(new DevOpsClientOptions { BaseUri = new Uri("https://api.github.com/") }, new Handler(async (request, token) =>
        {
            Assert.That(request.Method.Method, Is.EqualTo(verb));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/repos/owner/repo/" + path));
            if (operation == "Close")
            {
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("state").GetString(), Is.EqualTo("closed"));
            }
            if (operation == "Secret")
                Assert.That(await request.Content!.ReadAsStringAsync(token), Does.Contain("encrypted_value").And.Not.Contain("plaintext"));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"id\":12}") };
        }));
        Task call = operation switch
        {
            "Comments" => client.Issues.GetCommentsAsync("owner", "repo", 12),
            "AddComment" => client.Issues.AddCommentAsync("owner", "repo", 12, new { body = "Review" }),
            "UpdateComment" => client.Issues.UpdateCommentAsync("owner", "repo", 20, new { body = "Changed" }),
            "DeleteComment" => client.Issues.DeleteCommentAsync("owner", "repo", 20),
            "Labels" => client.Issues.AddLabelsAsync("owner", "repo", 12, ["bug"]),
            "ReplaceLabels" => client.Issues.ReplaceLabelsAsync("owner", "repo", 12, ["bug"]),
            "RemoveLabel" => client.Issues.RemoveLabelAsync("owner", "repo", 12, "bug"),
            "Assign" => client.Issues.AddAssigneesAsync("owner", "repo", 12, ["developer"]),
            "Unassign" => client.Issues.RemoveAssigneesAsync("owner", "repo", 12, ["developer"]),
            "Lock" => client.Issues.LockAsync("owner", "repo", 12, "resolved"),
            "Unlock" => client.Issues.UnlockAsync("owner", "repo", 12),
            "SubIssues" => client.Issues.GetSubIssuesAsync("owner", "repo", 12),
            "AddSubIssue" => client.Issues.AddSubIssueAsync("owner", "repo", 12, 30),
            "RemoveSubIssue" => client.Issues.RemoveSubIssueAsync("owner", "repo", 12, 30),
            "Close" => client.Issues.SetStateAsync("owner", "repo", 12, true),
            "UpsertFile" => client.UpsertFileAsync("owner", "repo", "src/main.cs", new { message = "Update", content = "dGVzdA==", sha = "existing" }),
            "Merge" => client.MergePullRequestAsync("owner", "repo", "12", new { merge_method = "squash" }),
            "CancelRun" => client.CancelWorkflowRunAsync("owner", "repo", "12"),
            "Rerun" => client.RerunWorkflowAsync("owner", "repo", "12"),
            "Secret" => client.UpsertActionsSecretAsync("owner", "repo", "TOKEN", new { encrypted_value = "sealed-box", key_id = "key" }),
            "Alert" => client.UpdateDependabotAlertAsync("owner", "repo", "12", new { state = "dismissed", dismissed_reason = "tolerable_risk" }),
            "Checks" => client.CheckRuns("owner", "repo", "main").ListAsync(),
            _ => throw new AssertionException("Unknown operation.")
        };
        await call;
    }

    /// <summary>Validates Azure repository and externally hosted service operations.</summary>
    /// <param name="operation">Operation selector.</param>
    /// <param name="verb">Expected method.</param>
    /// <param name="path">Expected path.</param>
    [TestCase("Refs", "POST", "proj/_apis/git/repositories/repo/refs")]
    [TestCase("Push", "POST", "proj/_apis/git/repositories/repo/pushes")]
    [TestCase("Reviewer", "PUT", "proj/_apis/git/repositories/repo/pullrequests/12/reviewers/user")]
    [TestCase("Thread", "POST", "proj/_apis/git/repositories/repo/pullrequests/12/threads")]
    [TestCase("Cancel", "PATCH", "proj/_apis/build/builds/12")]
    [TestCase("Run", "POST", "proj/_apis/pipelines/12/runs")]
    [TestCase("Release", "PUT", "proj/_apis/release/releases/12")]
    [TestCase("Wiki", "PUT", "proj/_apis/wiki/wikis/wiki/pages")]
    [TestCase("Permissions", "POST", "_apis/accesscontrolentries/security")]
    [TestCase("Member", "PUT", "_apis/graph/memberships/user/group")]
    [TestCase("Feed", "PATCH", "_apis/packaging/feeds/feed")]
    public async Task AzureManagementOperationsUseDocumentedRoutes(string operation, string verb, string path)
    {
        using var client = new AzureDevOpsClient(new DevOpsClientOptions { BaseUri = new Uri("https://example.org/org/") }, new Handler((request, _) =>
        {
            Assert.That(request.Method.Method, Is.EqualTo(verb));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/org/" + path));
            if (operation == "Wiki")
                Assert.That(request.Headers.IfMatch.ToString(), Is.EqualTo("\"revision\""));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") });
        }));
        Task call = operation switch
        {
            "Refs" => client.UpdateRefsAsync("proj", "repo", Array.Empty<object>()),
            "Push" => client.PushAsync("proj", "repo", new { refUpdates = Array.Empty<object>(), commits = Array.Empty<object>() }),
            "Reviewer" => client.UpdatePullRequestReviewerAsync("proj", "repo", "12", "user", new { vote = 10 }),
            "Thread" => client.CreatePullRequestThreadAsync("proj", "repo", "12", new { comments = Array.Empty<object>() }),
            "Cancel" => client.CancelBuildAsync("proj", "12"),
            "Run" => client.RunManagedPipelineAsync("proj", "12", new { templateParameters = new { mode = "debug" } }),
            "Release" => client.Releases("proj").UpdateAsync("12", new { name = "Release" }),
            "Wiki" => client.UpsertWikiPageAsync("proj", "wiki", new { content = "# Documentation" }, new Dictionary<string, string> { ["path"] = "/Home" }, new Dictionary<string, string> { ["If-Match"] = "\"revision\"" }),
            "Permissions" => client.SetPermissionsAsync("security", new { token = "scope", accessControlEntries = Array.Empty<object>(), merge = true }),
            "Member" => client.AddGraphMembershipAsync("user", "group"),
            "Feed" => client.Feeds().UpdateAsync("feed", new { name = "Packages" }),
            _ => throw new AssertionException("Unknown operation.")
        };
        await call;
    }

    /// <summary>Supplies an isolated request callback.</summary>
    /// <param name="send">The callback.</param>
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
