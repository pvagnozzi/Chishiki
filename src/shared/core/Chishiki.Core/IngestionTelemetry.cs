// -----------------------------------------------------------------------------
// File:        IngestionTelemetry.cs
// Author:      Piergiorgio Vagnozzi
// Description: Provides content-free ingestion spans and bounded operational metrics.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Chishiki.Core;

/// <summary>Provides process-lifetime instrumentation without logging document content or credentials.</summary>
public static class IngestionTelemetry
{
    /// <summary>Stores the shared instrumentation name.</summary>
    public const string Name = "Chishiki.Ingestion";
    /// <summary>Stores the process-lifetime activity source.</summary>
    private static readonly ActivitySource Source = new(Name);
    /// <summary>Stores the process-lifetime operational meter.</summary>
    private static readonly Meter Meter = new(Name);
    /// <summary>Counts completed ingestion operations by pipeline and outcome.</summary>
    private static readonly Counter<long> Operations = Meter.CreateCounter<long>("chishiki.ingestion.operations");
    /// <summary>Measures ingestion durations in seconds.</summary>
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("chishiki.ingestion.duration", "s");

    /// <summary>Starts a content-free ingestion activity.</summary>
    /// <param name="pipeline">A fixed pipeline label, not a document or tenant identifier.</param>
    /// <returns>The activity when instrumentation is enabled; otherwise null.</returns>
    public static Activity? Start(string pipeline) => Source.StartActivity($"ingestion.{pipeline}");

    /// <summary>Records an ingestion outcome without high-cardinality identity labels.</summary>
    /// <param name="pipeline">A fixed pipeline label.</param>
    /// <param name="outcome">A fixed success, failure or cancelled label.</param>
    /// <param name="started">The start timestamp obtained from Stopwatch.</param>
    public static void Record(string pipeline, string outcome, long started)
    {
        var tags = new TagList { { "pipeline", pipeline }, { "outcome", outcome } };
        Operations.Add(1, tags);
        Duration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds, tags);
        if (Activity.Current is { Source.Name: Name } activity)
            _ = activity.SetStatus(outcome == "success" ? ActivityStatusCode.Ok : ActivityStatusCode.Error);
    }
}
