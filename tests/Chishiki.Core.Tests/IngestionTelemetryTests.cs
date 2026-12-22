// -----------------------------------------------------------------------------
// File:        IngestionTelemetryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Verifies ingestion activity status and bounded metric dimensions.
// Created:     2026-12-19
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Diagnostics;
using System.Diagnostics.Metrics;
using NUnit.Framework;

namespace Chishiki.Core.Tests;

/// <summary>Exercises process-lifetime ingestion telemetry without external exporters.</summary>
public sealed class IngestionTelemetryTests
{
    /// <summary>Verifies the exported activity name, status and content-free counter labels.</summary>
    [Test]
    public void RecordsSuccessWithBoundedLabels()
    {
        using var activities = new ActivityListener
        {
            ShouldListenTo = source => source.Name == IngestionTelemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(activities);
        var measurements = new List<KeyValuePair<string, object?>[]>();
        using var metrics = new MeterListener();
        metrics.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == IngestionTelemetry.Name)
                listener.EnableMeasurementEvents(instrument);
        };
        metrics.SetMeasurementEventCallback<long>((_, _, tags, _) => measurements.Add(tags.ToArray()));
        metrics.Start();
        using var activity = IngestionTelemetry.Start("documentation");
        IngestionTelemetry.Record("documentation", "success", Stopwatch.GetTimestamp());
        Assert.Multiple(() =>
        {
            Assert.That(activity, Is.Not.Null);
            Assert.That(activity!.Status, Is.EqualTo(ActivityStatusCode.Ok));
            Assert.That(measurements, Has.Count.EqualTo(1));
            Assert.That(measurements[0].Select(tag => tag.Key), Is.EquivalentTo((string[])["pipeline", "outcome"]));
        });
    }
}
