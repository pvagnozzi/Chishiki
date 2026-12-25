// -----------------------------------------------------------------------------
// File:        ComposedObjectDetectorTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers deterministic aggregation behavior for the composed object detector.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Detectors.Objects;
using Chishiki.Vision.Abstraction.Models;
using Chishiki.Vision.Common.Detectors;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Vision.Common.Tests;

/// <summary>Provides focused tests for <see cref="ComposedDetector"/>.</summary>
public sealed class ComposedObjectDetectorTests
{
    /// <summary>Stores expected class labels for this type's operations.</summary>
    private static readonly string[] ExpectedClassLabels = ["1", "2"];

    /// <summary>Verifies the expected behavior for the Detect Async Aggregates Detections From All Inner Detectors scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DetectAsyncAggregatesDetectionsFromAllInnerDetectors()
    {
        var frame = new TestImage();
        var detector1 = Substitute.For<IObjectDetector>();
        var detector2 = Substitute.For<IObjectDetector>();
        _ = detector1.DetectAsync(Arg.Any<IImage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new DetectionResult(frame, detections: [new Detection(new Rect(1, 2, 3, 4), 0.9f) { Label = "1" }])));
        _ = detector2.DetectAsync(Arg.Any<IImage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new DetectionResult(frame, detections: [new Detection(new Rect(5, 6, 7, 8), 0.8f) { Label = "2" }])));

        var composedDetector = new ComposedDetector(new TestDetectorOptions(), [detector1, detector2], NullLogger<ComposedDetector>.Instance);

        var result = await composedDetector.DetectAsync(frame);

        Assert.That(result.OriginalFrame, Is.SameAs(frame));
        Assert.That(result.Detections.Select(detection => detection.Label), Is.EqualTo(ExpectedClassLabels));
    }

    /// <summary>Verifies resetting a composed detector resets each inner detector.</summary>
    [Test]
    public void ResetCallsResetOnAllInnerDetectors()
    {
        var detector1 = Substitute.For<IObjectDetector>();
        var detector2 = Substitute.For<IObjectDetector>();
        var composedDetector = new ComposedDetector(new TestDetectorOptions(), [detector1, detector2], NullLogger<ComposedDetector>.Instance);

        composedDetector.Reset();

        detector1.Received(1).Reset();
        detector2.Received(1).Reset();
    }
}
