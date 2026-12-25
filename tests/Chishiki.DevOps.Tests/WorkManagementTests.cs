// -----------------------------------------------------------------------------
// File:        WorkManagementTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exercises named work-tracking, sprint, collection and ProjectsV2 operations.
// Created:     2026-12-13
// Modified:    2026-12-13
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Text;
using System.Text.Json;
using Chishiki.DevOps.AzureDevOps;
using Chishiki.DevOps.GitHub;
using NUnit.Framework;

namespace Chishiki.DevOps.Tests;

/// <summary>Validates domain-specific routes, representations, payloads and concurrency semantics.</summary>
public sealed class WorkManagementTests
{
    /// <summary>Validates dedicated Azure work and sprint operations.</summary>
    /// <param name="operation">Operation selector.</param>
    /// <param name="verb">Expected method.</param>
    /// <param name="path">Expected path below the organization root.</param>
    [TestCase("Get", "GET", "proj/_apis/wit/workitems/12")]
    [TestCase("Create", "POST", "proj/_apis/wit/workitems/$Bug")]
    [TestCase("Update", "PATCH", "proj/_apis/wit/workitems/12")]
    [TestCase("Delete", "DELETE", "proj/_apis/wit/workitems/12")]
    [TestCase("Query", "POST", "proj/_apis/wit/wiql")]
    [TestCase("Batch", "POST", "proj/_apis/wit/workitemsbatch")]
    [TestCase("Comments", "POST", "proj/_apis/wit/workitems/12/comments")]
    [TestCase("Relation", "PATCH", "proj/_apis/wit/workitems/12")]
    [TestCase("RemoveRelation", "PATCH", "proj/_apis/wit/workitems/12")]
    [TestCase("AssignWork", "PATCH", "proj/_apis/wit/workitems/12")]
    [TestCase("SprintCreate", "POST", "proj/_apis/wit/classificationnodes/iterations")]
    [TestCase("SprintUpdate", "PATCH", "proj/_apis/wit/classificationnodes/iterations/Release%201/Sprint%202")]
    [TestCase("SprintDelete", "DELETE", "proj/_apis/wit/classificationnodes/iterations/Sprint")]
    [TestCase("SprintAssign", "POST", "proj/team/_apis/work/teamsettings/iterations")]
    [TestCase("SprintUnassign", "DELETE", "proj/team/_apis/work/teamsettings/iterations/iteration")]
    [TestCase("SprintList", "GET", "proj/team/_apis/work/teamsettings/iterations")]
    [TestCase("SprintWork", "GET", "proj/team/_apis/work/teamsettings/iterations/iteration/workitems")]
    [TestCase("Capacity", "PATCH", "proj/team/_apis/work/teamsettings/iterations/iteration/capacities/member")]
    [TestCase("DaysOff", "PATCH", "proj/team/_apis/work/teamsettings/iterations/iteration/teamdaysoff")]
    [TestCase("Backlog", "GET", "proj/team/_apis/work/backlogs/backlog/workItems")]
    [TestCase("Reorder", "PATCH", "proj/team/_apis/work/backlogs/backlog/workItems")]
    [TestCase("Columns", "PUT", "proj/team/_apis/work/boards/board/columns")]
    [TestCase("Rows", "PUT", "proj/team/_apis/work/boards/board/rows")]
    [TestCase("TeamSettings", "PATCH", "proj/team/_apis/work/teamsettings")]
    [TestCase("SavedQuery", "POST", "proj/_apis/wit/queries/folder")]
    [TestCase("BuildDefinition", "PUT", "proj/_apis/build/definitions/12")]
    [TestCase("TestPlan", "POST", "proj/_apis/testplan/plans")]
    [TestCase("Team", "POST", "_apis/projects/proj/teams")]
    public async Task AzureDomainOperationsHaveDocumentedRoutes(string operation, string verb, string path)
    {
        var calls = 0;
        using var client = new AzureDevOpsClient(new DevOpsClientOptions { BaseUri = new Uri("https://dev.azure.com/org/") }, new Handler(async (request, token) =>
        {
            calls++;
            Assert.That(request.Method.Method, Is.EqualTo(verb));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/org/" + path));
            if (operation is "Update" or "Relation" or "RemoveRelation" or "AssignWork")
            {
                Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("application/json-patch+json"));
                using var body = JsonDocument.Parse(await request.Content.ReadAsStringAsync(token));
                Assert.That(body.RootElement[0].GetProperty("op").GetString(), Is.EqualTo("test"));
                Assert.That(body.RootElement[0].GetProperty("path").GetString(), Is.EqualTo("/rev"));
                Assert.That(body.RootElement[0].GetProperty("value").GetInt32(), Is.EqualTo(7));
                if (operation == "AssignWork")
                    Assert.That(body.RootElement[1].GetProperty("value").GetString(), Is.EqualTo("proj\\Sprint"));
            }
            if (operation == "Comments")
                Assert.That(request.RequestUri.Query, Does.Contain("api-version=7.1-preview.4"));
            if (operation == "Query")
                Assert.That(await request.Content!.ReadAsStringAsync(token), Does.Contain("System.Id"));
            return Response(operation == "Batch" ? "{\"count\":1,\"value\":[{\"id\":12}]}" : "{\"id\":12,\"rev\":8,\"fields\":{\"Custom.Value\":42}}");
        }));
        var request = new { name = "Sprint", attributes = new { startDate = "2026-12-14", finishDate = "2026-12-25" } };
        AzureDevOpsPatchOperation[] patch = [new("add", "/fields/System.Title", "New title")];
        Task call = operation switch
        {
            "Get" => client.WorkItems.GetAsync("proj", 12),
            "Create" => client.WorkItems.CreateAsync("proj", "Bug", patch),
            "Update" => client.WorkItems.UpdateAsync("proj", 12, patch, 7),
            "Delete" => client.WorkItems.DeleteAsync("proj", 12),
            "Query" => client.WorkItems.QueryAsync("proj", "SELECT [System.Id] FROM WorkItems"),
            "Batch" => client.WorkItems.GetBatchAsync("proj", [12]),
            "Comments" => client.WorkItems.AddCommentAsync("proj", 12, new { text = "Review" }),
            "Relation" => client.WorkItems.AddRelationAsync("proj", 12, "System.LinkTypes.Hierarchy-Forward", "https://dev.azure.com/org/_apis/wit/workItems/13", 7),
            "RemoveRelation" => client.WorkItems.RemoveRelationAsync("proj", 12, 0, 7),
            "AssignWork" => client.WorkItems.AssignToSprintAsync("proj", 12, "proj\\Sprint", 7),
            "SprintCreate" => client.Sprints.CreateAsync("proj", request),
            "SprintUpdate" => client.Sprints.UpdateAsync("proj", "Release 1/Sprint 2", request),
            "SprintDelete" => client.Sprints.DeleteAsync("proj", "Sprint", new Dictionary<string, string> { ["$reclassifyId"] = "1" }),
            "SprintAssign" => client.Sprints.AssignAsync("proj", "team", "iteration"),
            "SprintUnassign" => client.Sprints.UnassignAsync("proj", "team", "iteration"),
            "SprintList" => client.Sprints.ListAsync("proj", "team"),
            "SprintWork" => client.Sprints.GetWorkItemsAsync("proj", "team", "iteration"),
            "Capacity" => client.Sprints.UpdateCapacityAsync("proj", "team", "iteration", "member", new { activities = new[] { new { name = "Development", capacityPerDay = 6 } } }),
            "DaysOff" => client.Sprints.UpdateDaysOffAsync("proj", "team", "iteration", new { daysOff = Array.Empty<object>() }),
            "Backlog" => client.Sprints.GetBacklogWorkItemsAsync("proj", "team", "backlog"),
            "Reorder" => client.Sprints.ReorderBacklogAsync("proj", "team", "backlog", new { ids = (int[])[12], previousId = 11 }),
            "Columns" => client.Sprints.UpdateColumnsAsync("proj", "team", "board", Array.Empty<object>()),
            "Rows" => client.Sprints.UpdateRowsAsync("proj", "team", "board", Array.Empty<object>()),
            "TeamSettings" => client.Sprints.UpdateTeamSettingsAsync("proj", "team", new { defaultIteration = "iteration" }),
            "SavedQuery" => client.WorkItems.CreateQueryAsync("proj", "folder", new { name = "Bugs", wiql = "SELECT [System.Id] FROM WorkItems" }),
            "BuildDefinition" => client.BuildDefinitions("proj").UpdateAsync("12", new { name = "Build" }),
            "TestPlan" => client.TestPlans("proj").CreateAsync(new { name = "Verification" }),
            "Team" => client.Teams("proj").CreateAsync(new { name = "Platform" }),
            _ => throw new AssertionException("Unknown operation.")
        };
        await call;
        Assert.That(calls, Is.EqualTo(1));
    }

    /// <summary>Rejects invalid work-item patches and service batch limits before external I/O.</summary>
    [Test]
    public async Task WorkItemValidationRejectsInvalidMutations()
    {
        using var client = new AzureDevOpsClient(new DevOpsClientOptions { BaseUri = new Uri("https://dev.azure.com/org/") }, new Handler((_, _) => throw new AssertionException("No I/O expected.")));
        _ = await Assert.ThrowsAsync<ArgumentException>(async () => await client.WorkItems.UpdateAsync("proj", 12, []));
        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () => await client.WorkItems.GetBatchAsync("proj", [.. Enumerable.Range(1, 201)]));
        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () => await client.WorkItems.GetAsync("proj", 0));
        _ = await Assert.ThrowsAsync<ArgumentException>(async () => await client.Sprints.UpdateAsync("proj", "safe/../escape", new { name = "Invalid" }));
        _ = await Assert.ThrowsAsync<NotSupportedException>(async () => await client.SecurityNamespaces().CreateAsync(new { name = "Invalid" }));
    }

    /// <summary>Verifies named GraphQL project mutations and retained creation IDs.</summary>
    /// <param name="operation">The operation selector.</param>
    /// <param name="mutation">The expected fixed mutation name.</param>
    [TestCase("Create", "createProjectV2"), TestCase("Update", "updateProjectV2"), TestCase("Delete", "deleteProjectV2")]
    [TestCase("Add", "addProjectV2ItemById"), TestCase("Draft", "addProjectV2DraftIssue"), TestCase("Remove", "deleteProjectV2Item")]
    [TestCase("Archive", "archiveProjectV2Item"), TestCase("Unarchive", "unarchiveProjectV2Item")]
    [TestCase("Iteration", "updateProjectV2ItemFieldValue"), TestCase("Clear", "clearProjectV2ItemFieldValue")]
    [TestCase("CreateField", "createProjectV2Field"), TestCase("Reorder", "updateProjectV2ItemPosition")]
    public async Task GitHubProjectMutationsSerializeVariables(string operation, string mutation)
    {
        using var graphql = new GitHubGraphQLClient(new DevOpsClientOptions { BaseUri = new Uri("https://api.github.com/") }, new Handler(async (request, token) =>
        {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            Assert.That(body.RootElement.GetProperty("query").GetString(), Does.Contain(mutation + "(input:$input)"));
            var input = body.RootElement.GetProperty("variables").GetProperty("input");
            if (operation == "Iteration")
                Assert.That(input.GetProperty("value").GetProperty("iterationId").GetString(), Is.EqualTo("iteration"));
            return Response("{\"data\":{\"" + mutation + "\":{\"projectV2\":{\"id\":\"created\"},\"clientMutationId\":null}}}");
        }));
        var input = new Dictionary<string, object?> { ["projectId"] = "project", ["title"] = "Roadmap" };
        var call = operation switch
        {
            "Create" => graphql.Projects.CreateAsync("owner", "Roadmap"),
            "Update" => graphql.Projects.UpdateAsync(input),
            "Delete" => graphql.Projects.DeleteAsync("project"),
            "Add" => graphql.Projects.AddItemAsync("project", "issue"),
            "Draft" => graphql.Projects.AddDraftAsync(input),
            "Remove" => graphql.Projects.RemoveItemAsync("project", "item"),
            "Archive" => graphql.Projects.ArchiveItemAsync("project", "item"),
            "Unarchive" => graphql.Projects.UnarchiveItemAsync("project", "item"),
            "Iteration" => graphql.Projects.AssignIterationAsync("project", "item", "field", "iteration"),
            "Clear" => graphql.Projects.ClearFieldValueAsync("project", "item", "field"),
            "CreateField" => graphql.Projects.CreateFieldAsync(input),
            "Reorder" => graphql.Projects.ReorderItemAsync(input),
            _ => throw new AssertionException("Unknown operation.")
        };
        var result = await call;
        Assert.That(result.Value!.Errors, Is.Null);
        if (operation == "Create")
            Assert.That(result.Value.Data.GetProperty(mutation).GetProperty("projectV2").GetProperty("id").GetString(), Is.EqualTo("created"));
    }

    /// <summary>Gets iteration IDs and item cursors from project GraphQL selections.</summary>
    [Test]
    public async Task GitHubProjectReadIncludesIterationsAndPagination()
    {
        using var graphql = new GitHubGraphQLClient(new DevOpsClientOptions { BaseUri = new Uri("https://api.github.com/") }, new Handler(async (request, token) =>
        {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            Assert.That(body.RootElement.GetProperty("query").GetString(), Does.Contain("ProjectV2IterationField").And.Contain("completedIterations").And.Contain("pageInfo"));
            Assert.That(body.RootElement.GetProperty("variables").GetProperty("after").GetString(), Is.EqualTo("cursor"));
            return Response("{\"data\":{\"node\":{\"id\":\"project\"}}}");
        }));
        var response = await graphql.Projects.GetAsync("project", "cursor");
        Assert.That(response.Value!.Data.GetProperty("node").GetProperty("id").GetString(), Is.EqualTo("project"));
    }

    /// <summary>Uploads bounded binary attachments and preserves custom work-item fields.</summary>
    [Test]
    public async Task AttachmentBytesAndCustomFieldsArePreserved()
    {
        using var client = new AzureDevOpsClient(new DevOpsClientOptions { BaseUri = new Uri("https://dev.azure.com/org/"), MaximumRequestBytes = 4 }, new Handler(async (request, token) =>
        {
            if (request.Method == HttpMethod.Post)
            {
                Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("application/octet-stream"));
                Assert.That(await request.Content.ReadAsByteArrayAsync(token), Is.EqualTo((byte[])[1, 2, 3]));
                Assert.That(request.RequestUri!.Query, Does.Contain("fileName=design%20notes.txt"));
                return Response("{\"id\":\"attachment\",\"url\":\"https://dev.azure.com/org/attachment\"}");
            }
            return Response("{\"id\":12,\"rev\":7,\"fields\":{\"Custom.Value\":42},\"futureField\":true}");
        }));
        var upload = await client.WorkItems.UploadAttachmentAsync("proj", "design notes.txt", (byte[])[1, 2, 3]);
        Assert.That(upload.Value.GetProperty("id").GetString(), Is.EqualTo("attachment"));
        _ = await Assert.ThrowsAsync<InvalidDataException>(async () => await client.WorkItems.UploadAttachmentAsync("proj", "large", new byte[5]));
        var item = await client.WorkItems.GetAsync("proj", 12);
        Assert.That(item.Value!.Fields["Custom.Value"].GetInt32(), Is.EqualTo(42));
        Assert.That(item.Value.AdditionalFields["futureField"].GetBoolean(), Is.True);
    }

    /// <summary>Constructs a deterministic JSON response.</summary>
    /// <param name="json">The JSON body.</param>
    /// <returns>The owned response.</returns>
    private static HttpResponseMessage Response(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    /// <summary>Provides an isolated transport callback.</summary>
    /// <param name="send">The callback.</param>
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
