// -----------------------------------------------------------------------------
// File:        VideoSourceMonitorTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers deterministic producer/consumer monitor behavior with fake sources and substituted detectors.
// Created:     2026-06-10
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Detectors.Motion;
using Chishiki.Vision.Abstraction.Models;
using Chishiki.Vision.Abstraction.Monitors;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Vision.Common.Tests;

/// <summary>Provides focused tests for <see cref="TestVideoSourceMonitor"/>.</summary>
public sealed class VideoSourceMonitorTests
{
    /// <summary>Verifies the expected behavior for the Start Async Raises Motion Detected When Detector Finds Motion scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task StartAsyncRaisesMotionDetectedWhenDetectorFindsMotion()
    {
        var source = new SequenceVideoSource("camera-1", [new TestImage(), new TestImage(isEmpty: true)]);
        var detector = Substitute.For<IMotionDetector>();
        _ = detector.DetectAsync(Arg.Any<IImage>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult(new DetectionResult((IImage)callInfo[0], detections: [new Detection(new Rect(1, 1, 4, 4))])));

        await using var monitor = new TestVideoSourceMonitor(source, detector, new VideoMonitorOptions
        {
            FramesPerSecond = 200,
            ChannelCapacity = 1,
            RaiseOnlyOnMotion = true
        });

        var eventTaskSource = new TaskCompletionSource<DetectionEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        monitor.MotionDetected += (_, args) => eventTaskSource.TrySetResult(args);

        await monitor.StartAsync();
        var eventArgs = await eventTaskSource.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await monitor.StopAsync();

        Assert.That(eventArgs.VideoSourceId, Is.EqualTo("camera-1"));
        Assert.That(eventArgs.Result.Detections, Has.Count.EqualTo(1));
        _ = await detector.Received(1).DetectAsync(Arg.Any<IImage>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the Start Async Skips Empty Frames Without Invoking Detector scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task StartAsyncSkipsEmptyFramesWithoutInvokingDetector()
    {
        var source = new SequenceVideoSource("camera-2", [new TestImage(isEmpty: true), new TestImage(isEmpty: true)]);
        var detector = Substitute.For<IMotionDetector>();

        await using var monitor = new TestVideoSourceMonitor(source, detector, new VideoMonitorOptions
        {
            FramesPerSecond = 200,
            ChannelCapacity = 1,
            RaiseOnlyOnMotion = true
        });

        await monitor.StartAsync();
        await Task.Delay(100);
        await monitor.StopAsync();

        _ = await detector.DidNotReceive().DetectAsync(Arg.Any<IImage>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the Start Async Suppresses Events When Raise Only On Motion Is Enabled scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task StartAsyncSuppressesEventsWhenRaiseOnlyOnMotionIsEnabled()
    {
        var source = new SequenceVideoSource("camera-3", [new TestImage(), new TestImage(isEmpty: true)]);
        var detector = Substitute.For<IMotionDetector>();
        _ = detector.DetectAsync(Arg.Any<IImage>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult(new DetectionResult((IImage)callInfo[0])));

        await using var monitor = new TestVideoSourceMonitor(source, detector, new VideoMonitorOptions
        {
            FramesPerSecond = 200,
            ChannelCapacity = 1,
            RaiseOnlyOnMotion = true
        });

        var eventRaised = false;
        monitor.MotionDetected += (_, _) => eventRaised = true;

        await monitor.StartAsync();
        await Task.Delay(150);
        await monitor.StopAsync();

        Assert.That(eventRaised, Is.False);
        _ = await detector.Received(1).DetectAsync(Arg.Any<IImage>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the Dispose Async Disposes Owned Source And Detector scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DisposeAsyncDisposesOwnedSourceAndDetector()
    {
        var source = new SequenceVideoSource("camera-4", [new TestImage()]);
        var detector = Substitute.For<IMotionDetector>();

        var monitor = new TestVideoSourceMonitor(source, detector, new VideoMonitorOptions());

        await monitor.DisposeAsync();

        Assert.That(source.IsDisposed, Is.True);
        await detector.Received(1).DisposeAsync();
    }
}
