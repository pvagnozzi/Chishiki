// -----------------------------------------------------------------------------
// File:        ExtractionAndStorageTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies real document extraction, scope isolation and manifest indexing contracts.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Text;
using Chishiki.AI.LLM.Abstractions;
using Chishiki.Ingestion.Documentation;
using Chishiki.Ingestion.Documentation.Abstractions;
using Chishiki.Ingestion.Documentation.Extraction;
using Chishiki.Storage.Minio;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Chishiki.Agent.Ingestion.Tests;

/// <summary>Exercises extraction and isolation without network dependencies.</summary>
public sealed class ExtractionAndStorageTests
{
    /// <summary>Verifies HTML yields visible text, not scripts, navigation or fetched resources.</summary>
    [Test]
    public async Task HtmlExtractionPreservesBlockBoundariesAndRemovesExecutableContent()
    {
        var html = "<html><body><nav>menu</nav><h1>GPIO</h1><p>Configure pins</p><script>secret()</script><style>hidden</style></body></html>";
        var text = await new TextDocumentExtractor().ExtractAsync(Encoding.UTF8.GetBytes(html), "text/html");
        Assert.That(text, Is.EqualTo("GPIO Configure pins"));
    }

    /// <summary>Verifies actual PDF text extraction rather than placeholder content.</summary>
    [Test]
    public async Task PdfExtractionReadsTextBearingPages()
    {
        var text = await new TextDocumentExtractor().ExtractAsync(Pdf("GPIO configuration reference"), "application/pdf");
        Assert.That(text, Does.Contain("GPIO configuration reference"));
    }

    /// <summary>Verifies invalid UTF-8 is rejected instead of silently corrupting source text.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task InvalidUtf8IsRejected() => await Assert.ThrowsAsync<DecoderFallbackException>(() =>
        new TextDocumentExtractor().ExtractAsync(new byte[] { 0xff }, "text/plain"));

    /// <summary>Verifies unsupported binary formats are not treated as plain text.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task UnknownMediaTypeIsRejected() => await Assert.ThrowsAsync<NotSupportedException>(() =>
        new TextDocumentExtractor().ExtractAsync(new byte[] { 1 }, "application/octet-stream"));

    /// <summary>Verifies extraction observes a cancellation token before parsing.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task CanceledExtractionDoesNotParse() => await Assert.ThrowsAsync<OperationCanceledException>(() =>
        new TextDocumentExtractor().ExtractAsync(ReadOnlyMemory<byte>.Empty, "text/html", new(true)));

    /// <summary>Verifies delimiter-containing identity components cannot collide across scopes.</summary>
    [Test]
    public void CompositeScopesAreUnambiguous()
    {
        Assert.That(ObjectStoreIdentity.Scope("a/b", "c"), Is.Not.EqualTo(ObjectStoreIdentity.Scope("a", "b/c")));
        Assert.That(MinioObjectStore.Key("tenant-a", "documents/file"), Is.Not.EqualTo(MinioObjectStore.Key("tenant-b", "documents/file")));
    }

    /// <summary>Verifies relative keys reject traversal and absolute paths.</summary>
    /// <param name="key">An unsafe object path.</param>
    [TestCase("../secret")]
    [TestCase("a/../secret")]
    [TestCase("/absolute")]
    [TestCase("a//b")]
    [TestCase("a\\b")]
    public void UnsafeKeysAreRejected(string key) => Assert.Throws<ArgumentException>(() => ObjectStoreIdentity.ValidateKey(key));

    /// <summary>Verifies manifests archive actual source bytes and index provenance-bearing extracted chunks.</summary>
    [Test]
    public async Task ManifestArchivesAndIndexesStableDocumentIdentity()
    {
        var store = Substitute.For<IObjectStore>();
        _ = store.ReadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<byte[]>(new FileNotFoundException()));
        var rag = Substitute.For<ILLMRagClient>();
        var source = Substitute.For<IDocumentationSourceDriver>();
        _ = source.Vendor.Returns(DocumentationVendor.Nxp);
        var request = new DocumentationRequest(new("https://mcuxpresso.nxp.com/reference.html"), "GPIO reference", "1.0");
        var content = Encoding.UTF8.GetBytes("<p>Configure GPIO pins</p>");
        _ = source.ReadAsync(request, Arg.Any<CancellationToken>()).Returns(_ => new IngestedDocument(source.Vendor, request, "text/html", content, "hash", null));
        var service = new DocumentationIngestionService(store, new(), rag, NullLogger<DocumentationIngestionService>.Instance);
        Assert.That(await service.IngestAsync(source, "tenant-corpus", [request]), Is.EqualTo(1));
        var identity = DocumentationIngestionService.DocumentId(source.Vendor, request);
        await rag.Received(1).IngestBatchAsync("tenant-corpus", Arg.Is<IReadOnlyList<LLMRagDocument>>(documents =>
            documents.Single().Id == identity + "-0" && documents.Single().Text == "Configure GPIO pins" &&
            documents.Single().Metadata!["Version"] == "1.0"), Arg.Any<CancellationToken>());
        await store.Received(1).WriteAsync(Arg.Any<string>(), "sources/" + identity, Arg.Any<ReadOnlyMemory<byte>>(),
            "text/html", Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies a shorter replay removes obsolete tail chunks from the previous version.</summary>
    [Test]
    public async Task ShorterManifestReplayDeletesStaleChunks()
    {
        var store = Substitute.For<IObjectStore>();
        _ = store.ReadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Encoding.UTF8.GetBytes("3"));
        var rag = Substitute.For<ILLMRagClient>();
        var source = Substitute.For<IDocumentationSourceDriver>();
        _ = source.Vendor.Returns(DocumentationVendor.Nxp);
        var request = new DocumentationRequest(new("https://mcuxpresso.nxp.com/reference.html"), "GPIO", "1");
        _ = source.ReadAsync(request, Arg.Any<CancellationToken>()).Returns(_ => new IngestedDocument(source.Vendor, request,
            "text/plain", Encoding.UTF8.GetBytes("short text"), "hash", null));
        _ = await new DocumentationIngestionService(store, new(), rag, NullLogger<DocumentationIngestionService>.Instance)
            .IngestAsync(source, "docs", [request]);
        var identity = DocumentationIngestionService.DocumentId(source.Vendor, request);
        await rag.Received(1).DeleteAsync("docs", identity + "-1", Arg.Any<CancellationToken>());
        await rag.Received(1).DeleteAsync("docs", identity + "-2", Arg.Any<CancellationToken>());
    }

    /// <summary>Builds a minimal text-bearing PDF fixture using the real writer.</summary>
    /// <param name="text">The page content.</param>
    /// <returns>The serialized PDF bytes.</returns>
    internal static byte[] Pdf(string text)
    {
        var builder = new PdfDocumentBuilder();
        var page = builder.AddPage(PageSize.A4);
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        _ = page.AddText(text, 12, new PdfPoint(30, 700), font);
        return builder.Build();
    }
}
