// -----------------------------------------------------------------------------
// File:        SecurityArtifactWorker.cs
// Author:      Piergiorgio Vagnozzi
// Description: Polls explicitly configured local scanner artifacts with bounded I/O and incremental reports.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using System.Text;
using Chishiki.Security.Formats;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chishiki.Security.Ingestion;

/// <summary>Configures explicitly trusted local interchange files.</summary>
public sealed class SecurityArtifactOptions
{
    /// <summary>Gets or sets the non-overlapping polling interval.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);
    /// <summary>Gets or sets the explicitly configured file inputs.</summary>
    public List<SecurityArtifactInput> Inputs { get; set; } = [];
}

/// <summary>Identifies one trusted scanner output or rule document.</summary>
public sealed class SecurityArtifactInput
{
    /// <summary>Gets or sets the producer or target-scoped source identity.</summary>
    public string SourceId { get; set; } = "";
    /// <summary>Gets or sets the stable external document identity.</summary>
    public string DocumentId { get; set; } = "";
    /// <summary>Gets or sets the local file path configured by the operator.</summary>
    public string Path { get; set; } = "";
    /// <summary>Gets or sets the interchange family.</summary>
    public SecurityArtifactFormat Format { get; set; }
    /// <summary>Gets or sets whether the input uses YAML.</summary>
    public bool IsYaml { get; set; }
}

/// <summary>Updates only successfully changed artifacts and isolates input failures.</summary>
public sealed partial class SecurityArtifactWorker(SecurityArtifactIngestionService ingestion, IOptions<SecurityArtifactOptions> options,
    ILogger<SecurityArtifactWorker> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (settings.Interval <= TimeSpan.Zero || settings.Interval.TotalMilliseconds > uint.MaxValue - 1)
            throw new InvalidOperationException("Invalid artifact polling interval.");
        var identities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var input in settings.Inputs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(input.SourceId);
            ArgumentException.ThrowIfNullOrWhiteSpace(input.DocumentId);
            ArgumentException.ThrowIfNullOrWhiteSpace(input.Path);
            if (!identities.Add(input.SourceId + "\0" + input.DocumentId))
                throw new InvalidOperationException("Duplicate artifact input identity.");
        }
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        while (!stoppingToken.IsCancellationRequested)
        {
            foreach (var input in settings.Inputs)
            {
                stoppingToken.ThrowIfCancellationRequested();
                try
                {
                    await using var stream = new FileStream(input.Path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                        81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
                    var bytes = await BoundedStreamReader.ReadAsync(stream, 8 * 1024 * 1024, stoppingToken).ConfigureAwait(false);
                    var content = new UTF8Encoding(false, true).GetString(bytes);
                    var key = input.SourceId + "\0" + input.DocumentId;
                    var hash = SecurityDocumentReader.Hash(SecurityArtifactNormalizer.Version + ":" + input.Format + ":" + input.IsYaml + ":" + content);
                    if (hashes.TryGetValue(key, out var previous) && previous == hash)
                        continue;
                    var report = await ingestion.IngestAsync(Single(new(input.SourceId, input.DocumentId, input.Format, content, input.IsYaml), stoppingToken), stoppingToken).ConfigureAwait(false);
                    hashes[key] = hash; // Never suppress retries after a failed conversion or commit.
                    Imported(logger, input.SourceId, input.DocumentId, report.Statistics.Inserted, report.Statistics.Updated, report.Statistics.Unchanged);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception exception)
                {
                    Failed(logger, input.SourceId, input.DocumentId, exception.GetType().Name);
                    try
                    {
                        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                        await ingestion.RecordFailureAsync(input.SourceId, input.DocumentId, exception.GetType().Name, deadline.Token).ConfigureAwait(false);
                    }
                    catch (Exception reportingException) { ReportFailed(logger, input.SourceId, reportingException.GetType().Name); }
                }
            }
            await Task.Delay(settings.Interval, stoppingToken).ConfigureAwait(false);
        }
    }

    /// <summary>Provides a cancellable streaming single-document input.</summary>
    private static async IAsyncEnumerable<SecurityArtifact> Single(SecurityArtifact artifact, [EnumeratorCancellation] CancellationToken cancellationToken)
    { cancellationToken.ThrowIfCancellationRequested(); yield return artifact; await Task.CompletedTask.ConfigureAwait(false); }

    /// <summary>Logs only identities and committed counts.</summary>
    [LoggerMessage(Level = LogLevel.Information, Message = "Security artifact {SourceId}/{DocumentId}: inserted {Inserted}, updated {Updated}, unchanged {Unchanged}.")]
    private static partial void Imported(ILogger logger, string sourceId, string documentId, int inserted, int updated, int unchanged);

    /// <summary>Logs inability to persist a failure report.</summary>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Failure report for source {SourceId} could not be stored ({FailureKind}).")]
    private static partial void ReportFailed(ILogger logger, string sourceId, string failureKind);

    /// <summary>Logs a failure category without leaking paths, credentials or document bodies.</summary>
    [LoggerMessage(Level = LogLevel.Error, Message = "Security artifact {SourceId}/{DocumentId} failed ({FailureKind}); polling will retry.")]
    private static partial void Failed(ILogger logger, string sourceId, string documentId, string failureKind);
}
