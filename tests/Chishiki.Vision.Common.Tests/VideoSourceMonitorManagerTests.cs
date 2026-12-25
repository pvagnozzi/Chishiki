// -----------------------------------------------------------------------------
// File:        VideoSourceMonitorManagerTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers deterministic registration and orchestration behavior for the video source monitor manager.
// Created:     2026-06-10
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Models;
using Chishiki.Vision.Abstraction.Monitors;
using Chishiki.Vision.Abstraction.Sources;
using Chishiki.Vision.Common.Monitors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Vision.Common.Tests;

/// <summary>Provides focused tests for <see cref="VideoMonitorManager"/>.</summary>
public sealed class VideoSourceMonitorManagerTests
{
    /// <summary>Stores expected camera6 ids for this type's operations.</summary>
    private static readonly string[] ExpectedCamera6Ids = ["camera-6"];

    /// <summary>Verifies registration rejects duplicate video source identifiers.</summary>
    [Test]
    public void RegisterThrowsWhenVideoSourceIdIsDuplicated()
    {
        var manager = new VideoMonitorManager(NullLogger<VideoMonitorManager>.Instance);
        var firstMonitor = CreateMonitor("camera-1");
        var secondMonitor = CreateMonitor("camera-1");

        manager.Register(firstMonitor);

        var exception = Assert.Throws<InvalidOperationException>(() => manager.Register(secondMonitor));

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Message, Does.Contain("camera-1"));
    }

    /// <summary>Verifies the expected behavior for the Unregister Async Stops Running Monitor Disposes It And Removes It scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task UnregisterAsyncStopsRunningMonitorDisposesItAndRemovesIt()
    {
        var manager = new VideoMonitorManager(NullLogger<VideoMonitorManager>.Instance);
        var monitor = CreateMonitor("camera-2", isRunning: true);
        manager.Register(monitor);

        await manager.UnregisterAsync("camera-2");

        await monitor.Received(1).StopAsync();
        await monitor.Received(1).DisposeAsync();
        Assert.That(manager.CameraIds, Is.Empty);
    }

    /// <summary>Verifies motion events from registered monitors are forwarded.</summary>
    [Test]
    public void MotionDetectedFromRegisteredMonitorIsForwarded()
    {
        var manager = new VideoMonitorManager(NullLogger<VideoMonitorManager>.Instance);
        var monitor = CreateMonitor("camera-3");
        manager.Register(monitor);

        DetectionEventArgs? forwardedArgs = null;
        manager.MotionDetected += (_, args) => forwardedArgs = args;

        var result = new DetectionResult(new TestImage(), detections: [new Detection(new Rect(1, 1, 4, 4))]);
        monitor.MotionDetected += Raise.Event<EventHandler<DetectionEventArgs>>(monitor, new DetectionEventArgs("camera-3", result));

        Assert.That(forwardedArgs, Is.Not.Null);
        Assert.That(forwardedArgs!.VideoSourceId, Is.EqualTo("camera-3"));
        Assert.That(forwardedArgs.Result.Detections, Has.Count.EqualTo(1));
    }

    /// <summary>Verifies a failed monitor start does not prevent sibling monitors from starting.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task StartAllAsyncSwallowsSiblingStartFailures()
    {
        var manager = new VideoMonitorManager(NullLogger<VideoMonitorManager>.Instance);
        var failingMonitor = CreateMonitor("camera-4");
        var healthyMonitor = CreateMonitor("camera-5");
        _ = failingMonitor.StartAsync(Arg.Any<CancellationToken>()).Returns(_ => throw new InvalidOperationException("boom"));

        manager.Register(failingMonitor);
        manager.Register(healthyMonitor);

        await Assert.DoesNotThrowAsync(async () => await manager.StartAllAsync());
        await healthyMonitor.Received(1).StartAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies configured monitor entries are registered by the manager constructor.</summary>
    [Test]
    public void ConstructorRegistersConfiguredMonitorsWhenConfigurationContainsEntries()
    {
        var configuredMonitor = CreateMonitor("camera-6");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Vision:ManagedVideoSources:0:VideoSourceId"] = "camera-6",
                ["Vision:ManagedVideoSources:0:SourceType"] = "Camera",
                ["Vision:ManagedVideoSources:0:CameraIndex"] = "0",
                ["Vision:ManagedVideoSources:0:MonitorOptions:FramesPerSecond"] = "2"
            })
            .Build();
        var factory = Substitute.For<IVideoMonitorFactory>();
        _ = factory.Create(Arg.Any<ManagedVideoSourceOptions>()).Returns(configuredMonitor);

        var manager = new VideoMonitorManager(configuration, factory, NullLogger<VideoMonitorManager>.Instance);

        Assert.That(manager.CameraIds, Is.EqualTo(ExpectedCamera6Ids));
        _ = factory.Received(1).Create(Arg.Is<ManagedVideoSourceOptions>(options =>
            options != null
            && options.VideoSourceId == "camera-6"
            && options.SourceType == "Camera"
            && options.CameraIndex == 0
            && options.MonitorOptions != null
            && Math.Abs(options.MonitorOptions.FramesPerSecond - 2d) < 0.001));
    }

    /// <summary>Performs the create monitor operation using the supplied arguments.</summary>
    /// <param name="videoSourceId">The video source id argument.</param>
    /// <param name="isRunning">The is running argument.</param>
    /// <returns>The operation result as IVideoMonitor.</returns>
    private static IVideoMonitor CreateMonitor(string videoSourceId, bool isRunning = false)
    {
        var source = Substitute.For<IVideoSource>();
        _ = source.VideoSourceId.Returns(videoSourceId);

        var monitor = Substitute.For<IVideoMonitor>();
        _ = monitor.VideoSources.Returns([source]);
        _ = monitor.IsRunning.Returns(isRunning);
        _ = monitor.StopAsync().Returns(Task.CompletedTask);
        _ = monitor.StartAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
#pragma warning disable CA2012 // NSubstitute setup — ValueTask is consumed by the Returns extension method
        _ = monitor.DisposeAsync().Returns(ValueTask.CompletedTask);
#pragma warning restore CA2012

        return monitor;
    }
}
