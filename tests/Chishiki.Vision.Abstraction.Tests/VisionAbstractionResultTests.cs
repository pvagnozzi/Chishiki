// -----------------------------------------------------------------------------
// File:        VisionAbstractionResultTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers deterministic DTO and result behaviors in the vision abstraction library.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Models;
using Chishiki.Vision.Abstraction.Recognizers;
using NUnit.Framework;

namespace Chishiki.Vision.Abstraction.Tests;

/// <summary>Provides deterministic coverage for result and recognition DTOs.</summary>
public sealed class VisionAbstractionResultTests
{
    /// <summary>Verifies a detection result defaults its annotated frame and timestamp.</summary>
    [Test]
    public void DetectionResultDefaultsAnnotatedFrameToOriginalAndUsesCurrentTimestamp()
    {
        var originalFrame = new TestImage();
        var before = DateTimeOffset.UtcNow;

        var result = new DetectionResult(originalFrame);

        var after = DateTimeOffset.UtcNow;
        Assert.That(result.OriginalFrame, Is.SameAs(originalFrame));
        Assert.That(result.AnnotatedFrame, Is.SameAs(originalFrame));
        Assert.That(result.Detections, Is.Empty);
        Assert.That(result.Timestamp, Is.InRange(before, after));
    }

    /// <summary>Verifies the result factory preserves the supplied frame, detections, and timestamp.</summary>
    [Test]
    public void DetectionResultCreateExtensionUsesProvidedValues()
    {
        var originalFrame = new TestImage();
        var annotatedFrame = new TestImage();
        var timestamp = new DateTimeOffset(2026, 06, 10, 11, 0, 0, TimeSpan.Zero);
        var detections = new[] { new Detection(new Rect(10, 20, 30, 40)) };

        var result = originalFrame.Create(annotatedFrame, detections, timestamp);

        Assert.That(result.OriginalFrame, Is.SameAs(originalFrame));
        Assert.That(result.AnnotatedFrame, Is.SameAs(annotatedFrame));
        Assert.That(result.Detections, Has.Count.EqualTo(1));
        Assert.That(result.Detections[0].Area, Is.EqualTo(1200));
        Assert.That(result.Timestamp, Is.EqualTo(timestamp));
    }

    /// <summary>Verifies recognition reports whether it contains usable output.</summary>
    [Test]
    public void RecognitionReportsWhetherItHasUsableOutput()
    {
        var detection = new Detection(new Rect(1, 2, 3, 4));
        var recognized = new Recognition(detection, labelId: "Alice", score: 0.9f, distance: 0.1);
        var empty = new Recognition(detection);

        Assert.That(recognized.Detection, Is.SameAs(detection));
        Assert.That(recognized.HasRecognition, Is.True);
        Assert.That(empty.HasRecognition, Is.False);
    }

    /// <summary>Verifies a detection preserves its geometry, score, and label.</summary>
    [Test]
    public void DetectionPreservesGeometryScoreAndLabel()
    {
        var detection = new Detection(new Rect(1, 2, 30, 10), 0.7f) { Label = "AB123CD" };

        Assert.That(detection.Area, Is.EqualTo(300));
        Assert.That(detection.Score, Is.EqualTo(0.7f));
        Assert.That(detection.Label, Is.EqualTo("AB123CD"));
    }

    /// <summary>Verifies recognition preserves its label and score.</summary>
    [Test]
    public void RecognitionPreservesLabelAndScore()
    {
        var detection = new Detection(new Rect(1, 2, 30, 10), 0.7f) { Label = "XY" };
        var recognition = new Recognition(detection, labelId: "XY", score: 0.6f, distance: 0.4);

        Assert.That(recognition.Detection, Is.SameAs(detection));
        Assert.That(recognition.LabelId, Is.EqualTo("XY"));
        Assert.That(recognition.Score, Is.EqualTo(0.6f));
        Assert.That(recognition.HasRecognition, Is.True);
    }

    /// <summary>Verifies a detection result retains every supplied detection.</summary>
    [Test]
    public void DetectionResultRetainsAllDetectionEntries()
    {
        var frame = new TestImage();
        var result = new DetectionResult(
            frame,
            detections:
            [
                new Detection(new Rect(0, 0, 30, 10), 0.8f) { Label = "AB12" },
                new Detection(new Rect(40, 0, 30, 10))
            ]);

        Assert.That(result.Detections, Has.Count.EqualTo(2));
        Assert.That(result.Detections[0].Label, Is.EqualTo("AB12"));
    }

    /// <summary>Defines the test image contract and implementation members.</summary>
    /// <param name="empty">The empty argument.</param>
    private sealed class TestImage(bool empty = false) : IImage
    {
        /// <summary>Gets image data.</summary>
        public byte[] ImageData { get; } = [0x01, 0x02, 0x03];

        /// <summary>Gets or sets is disposed.</summary>
        public bool IsDisposed { get; private set; }

        /// <summary>Performs the is empty operation using the supplied arguments.</summary>
        /// <returns>The operation result as bool.</returns>
        public bool IsEmpty() => empty;

        /// <summary>Performs the dispose operation using the supplied arguments.</summary>
        public void Dispose() => IsDisposed = true;
    }
}
