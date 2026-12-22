// -----------------------------------------------------------------------------
// File:        TextDocumentExtractor.cs
// Author:      Piergiorgio Vagnozzi
// Description: Extracts bounded plain text, HTML and text-bearing PDF documentation without external requests.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Chishiki.Ingestion.Documentation.Extraction;

/// <summary>Extracts text without following HTML links, executing scripts or silently accepting unsupported media types.</summary>
/// <remarks>Scanned PDFs need a separately configured OCR service. PDF parsing is synchronous; byte, page and output limits do not provide a hard CPU deadline.</remarks>
public sealed partial class TextDocumentExtractor
{
    /// <summary>Maximum accepted source document size, in bytes.</summary>
    public const int MaximumBytes = 16 * 1024 * 1024;
    /// <summary>Maximum extracted text length, in UTF-16 characters.</summary>
    public const int MaximumCharacters = 8 * 1024 * 1024;
    /// <summary>The strict UTF-8 decoder for text and HTML input.</summary>
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    /// <summary>Extracts a bounded document while observing cancellation at parsing and page boundaries.</summary>
    /// <param name="content">The actual source bytes.</param>
    /// <param name="mediaType">The declared text, HTML, Markdown or PDF media type.</param>
    /// <param name="cancellationToken">Token observed during extraction.</param>
    /// <returns>The extracted plain text.</returns>
    /// <exception cref="InvalidDataException">The source exceeds a limit or a PDF contains no extractable text.</exception>
    /// <exception cref="NotSupportedException">The declared format is unsupported.</exception>
    [SuppressMessage("Performance", "CA1822", Justification = "The extractor is an application-injected service boundary.")]
    public async Task<string> ExtractAsync(ReadOnlyMemory<byte> content, string mediaType, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        cancellationToken.ThrowIfCancellationRequested();
        if (content.Length > MaximumBytes)
            throw new InvalidDataException("The document exceeds 16 MiB.");
        var type = mediaType.Split(';', 2)[0].Trim().ToLowerInvariant();
        string text;
        switch (type)
        {
            case "text/plain":
            case "text/markdown":
                text = Utf8.GetString(content.Span).TrimStart('\uFEFF');
                break;
            case "text/html":
            case "application/xhtml+xml":
                var document = await new HtmlParser().ParseDocumentAsync(Utf8.GetString(content.Span), cancellationToken).ConfigureAwait(false);
                foreach (var node in document.QuerySelectorAll("script,style,nav,template,iframe,svg"))
                    node.Remove();
                // Mark block boundaries so adjacent headings and paragraphs do not merge words.
                foreach (var node in document.QuerySelectorAll("p,div,section,article,li,h1,h2,h3,h4,h5,h6,pre,br,tr,td"))
                    node.InsertAdjacentText("beforeend", "\n");
                text = Whitespace().Replace(document.Body?.TextContent ?? document.DocumentElement.TextContent, " ").Trim();
                break;
            case "application/pdf":
                using (var pdf = PdfDocument.Open(content.ToArray()))
                {
                    if (pdf.NumberOfPages > 1000)
                        throw new InvalidDataException("The PDF exceeds 1000 pages.");
                    var builder = new StringBuilder();
                    foreach (var page in pdf.GetPages())
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        builder.AppendLine(ContentOrderTextExtractor.GetText(page));
                        if (builder.Length > MaximumCharacters)
                            throw new InvalidDataException("Extracted text exceeds its character limit.");
                    }
                    text = builder.ToString().Trim();
                }
                if (text.Length == 0)
                    throw new InvalidDataException("The PDF contains no extractable text; configure OCR for scanned documents.");
                break;
            default:
                throw new NotSupportedException("Only UTF-8 text, Markdown, HTML and text-bearing PDF are supported.");
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (text.Length > MaximumCharacters)
            throw new InvalidDataException("Extracted text exceeds its character limit.");
        return text;
    }

    /// <summary>Normalizes whitespace in visible HTML text with a bounded regex execution time.</summary>
    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Whitespace();
}
