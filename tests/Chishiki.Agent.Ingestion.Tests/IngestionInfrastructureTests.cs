// -----------------------------------------------------------------------------
// File:        IngestionInfrastructureTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Exercises actual S3-compatible storage and Kafka ingestion using isolated local services.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text;
using System.Text.Json;
using Chishiki.Agent.Ingestion.Extensions;
using Chishiki.Agent.Ingestion.Models;
using Chishiki.Agent.Ingestion.Services;
using Chishiki.Storage.Minio;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using NUnit.Framework;

namespace Chishiki.Agent.Ingestion.Tests;

/// <summary>Runs only when explicitly selected with disposable S3 and Kafka endpoints configured.</summary>
[Explicit("Run scripts/Run-IngestionIntegration.ps1 to provision isolated infrastructure.")]
[Category("Integration")]
[NonParallelizable]
public sealed class IngestionInfrastructureTests
{
    /// <summary>Verifies actual write/read/overwrite/delete/signing, byte limits and cross-scope isolation.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task ObjectStoreCompletesRealS3Lifecycle()
    {
        using var client = Client();
        var bucket = "audit-" + Guid.NewGuid().ToString("N");
        await client.MakeBucketAsync(new MakeBucketArgs().WithBucket(bucket));
        var store = new MinioObjectStore(client, Microsoft.Extensions.Options.Options.Create(new MinioObjectStoreOptions { Bucket = bucket }),
            NullLogger<MinioObjectStore>.Instance);
        var bytes = Encoding.UTF8.GetBytes("actual stored content");
        await store.WriteAsync("scope-a", "documents/test.txt", bytes, "text/plain");
        Assert.That(await store.ReadAsync("scope-a", "documents/test.txt", 1024), Is.EqualTo(bytes));
        await Assert.ThrowsAsync<FileNotFoundException>(() => store.ReadAsync("scope-b", "documents/test.txt", 1024));
        await Assert.ThrowsAsync<InvalidDataException>(() => store.ReadAsync("scope-a", "documents/test.txt", 2));
        await Assert.ThrowsAsync<OperationCanceledException>(() => store.ReadAsync("scope-a", "documents/test.txt", 1024, new(true)));
        var signed = await store.GetDownloadUrlAsync("scope-a", "documents/test.txt", TimeSpan.FromMinutes(1));
        using var http = new HttpClient();
        Assert.That(await http.GetByteArrayAsync(signed), Is.EqualTo(bytes));
        await store.WriteAsync("scope-a", "documents/test.txt", Encoding.UTF8.GetBytes("replacement"), "text/plain");
        Assert.That(Encoding.UTF8.GetString(await store.ReadAsync("scope-a", "documents/test.txt", 1024)), Is.EqualTo("replacement"));
        await store.DeleteAsync("scope-a", "documents/test.txt");
        await store.DeleteAsync("scope-a", "documents/test.txt");
        await Assert.ThrowsAsync<FileNotFoundException>(() => store.ReadAsync("scope-a", "documents/test.txt", 1024));
    }

    /// <summary>Verifies real Kafka delivery, text/HTML/PDF extraction, durable chunks, retries and malformed-message DLQ.</summary>
    [Test]
    public async Task KafkaWorkerPersistsActualDocumentsBeforeCompletionAndPreservesMalformedPayload()
    {
        var kafka = Required("CHISHIKI_TEST_KAFKA");
        var prefix = "audit-" + Guid.NewGuid().ToString("N");
        var raw = prefix + "-raw";
        var completedTopic = prefix + "-completed";
        var dlq = prefix + "-dlq";
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = kafka }).Build();
        await admin.CreateTopicsAsync(new[] { raw, completedTopic, dlq }.Select(name =>
            new TopicSpecification { Name = name, NumPartitions = 1, ReplicationFactor = 1 }));
        using var client = Client();
        var bucket = prefix;
        await client.MakeBucketAsync(new MakeBucketArgs().WithBucket(bucket));
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ObjectStorage:Endpoint"] = Required("CHISHIKI_TEST_S3"),
            ["ObjectStorage:AccessKey"] = Required("CHISHIKI_TEST_S3_ACCESS"),
            ["ObjectStorage:SecretKey"] = Required("CHISHIKI_TEST_S3_SECRET"),
            ["ObjectStorage:Bucket"] = bucket,
            ["ObjectStorage:UseSsl"] = "false",
            ["Ingestion:BootstrapServers"] = kafka,
            ["Ingestion:RawTopic"] = raw,
            ["Ingestion:CompletedTopic"] = completedTopic,
            ["Ingestion:DlqTopic"] = dlq,
            ["Ingestion:ConsumerGroup"] = prefix,
            ["Ingestion:ChunkSize"] = "3",
            ["Ingestion:ChunkOverlap"] = "1"
        });
        builder.Services.AddMinioChishikiIngestion(builder.Configuration);
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IObjectStore>();
        var formats = new[] { "text/plain", "text/html", "application/pdf" };
        var events = formats.Select((format, index) => new IngestionEvent(Guid.NewGuid(), "tenant", "corpus",
            $"documents/source-{index}", format, "reference", DateTimeOffset.UtcNow)).ToArray();
        foreach (var document in events)
        {
            var content = document.MimeType switch
            {
                "text/html" => Encoding.UTF8.GetBytes("<h1>GPIO</h1><p>configuration reference for embedded development</p><script>not indexed</script>"),
                "application/pdf" => ExtractionAndStorageTests.Pdf("GPIO configuration reference for embedded development"),
                _ => Encoding.UTF8.GetBytes("GPIO configuration reference for embedded development")
            };
            await store.WriteAsync(ObjectIngestionDocumentStore.Scope(document), document.SourceUri, content, document.MimeType);
        }
        using var consumer = new ConsumerBuilder<Ignore, string>(new ConsumerConfig
        {
            BootstrapServers = kafka,
            GroupId = prefix + "-observer",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            SessionTimeoutMs = 6000
        }).Build();
        consumer.Subscribe(new[] { completedTopic, dlq });
        using var producer = new ProducerBuilder<Null, string>(new ProducerConfig { BootstrapServers = kafka }).Build();
        await host.StartAsync();
        try
        {
            foreach (var document in events.Append(events[0]))
                await producer.ProduceAsync(raw, new Message<Null, string> { Value = JsonSerializer.Serialize(document) });
            const string malformed = "{ malformed original payload";
            await producer.ProduceAsync(raw, new Message<Null, string> { Value = malformed });
            var completions = new List<IngestionCompletedEvent>();
            string? deadLetter = null;
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            while (completions.Count < 4 || deadLetter is null)
            {
                var message = consumer.Consume(deadline.Token);
                if (message.Topic == dlq)
                    deadLetter = message.Message.Value;
                else
                    completions.Add(JsonSerializer.Deserialize<IngestionCompletedEvent>(message.Message.Value)!);
            }
            Assert.That(deadLetter, Is.EqualTo(malformed));
            Assert.That(completions.All(item => item.ChunkCount == 3), Is.True);
            foreach (var document in events)
            {
                var content = await store.ReadAsync(ObjectIngestionDocumentStore.Scope(document),
                    ObjectIngestionDocumentStore.ChunkKey(document.RequestId), 65536);
                var chunks = JsonSerializer.Deserialize<ChunkMessage[]>(content)!;
                Assert.That(chunks.Length, Is.EqualTo(3));
                Assert.That(chunks[0].Text, Is.EqualTo("GPIO configuration reference"));
                Assert.That(chunks.Select(chunk => chunk.ChunkId).Distinct().Count(), Is.EqualTo(3));
            }
        }
        finally
        {
            consumer.Close();
            using var shutdown = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await host.StopAsync(shutdown.Token);
        }
    }

    /// <summary>Creates the test-owned S3 client without requiring production credentials.</summary>
    /// <returns>The disposable local test client.</returns>
    private static IMinioClient Client() => new MinioClient().WithEndpoint(Required("CHISHIKI_TEST_S3"))
        .WithCredentials(Required("CHISHIKI_TEST_S3_ACCESS"), Required("CHISHIKI_TEST_S3_SECRET")).Build();

    /// <summary>Reads required explicitly configured test infrastructure settings.</summary>
    /// <param name="name">The environment variable name.</param>
    /// <returns>The configured value.</returns>
    private static string Required(string name) => Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException("Missing integration-test environment variable: " + name);
}
