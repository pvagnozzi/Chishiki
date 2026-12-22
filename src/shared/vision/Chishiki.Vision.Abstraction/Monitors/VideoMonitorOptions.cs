// -----------------------------------------------------------------------------
// File:        VideoMonitorOptions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Configuration options for the video monitor capture-and-detect loop.
// Created:     2025-01-01
// Modified:    2026-10-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Detectors.Motion;
using Chishiki.Vision.Abstraction.Recognizers;

namespace Chishiki.Vision.Abstraction.Monitors;

/// <summary>Configuration options for the <see cref="IVideoMonitor"/> capture-and-detect loop.</summary>
/// <param name="motionDetector">Optional motion detector used for captured frames.</param>
/// <param name="detectors">Optional additional detectors applied to captured frames.</param>
// ReSharper disable once ClassNeverInstantiated.Global
public class VideoMonitorOptions(
    IMotionDetector? motionDetector = null,
    IEnumerable<VideoMonitorDetectorOptions>? detectors = null)
{
    /// <summary>Gets or sets the target capture rate in frames per second. Default is 1.</summary>
    public double FramesPerSecond { get; set; } = 1;

    /// <summary>Gets or sets the maximum number of unprocessed results buffered in the internal channel. Default is 32.</summary>
    public int ChannelCapacity { get; set; } = 32;

    /// <summary>Gets or sets a value indicating whether only frames with detected motion are raised via the event. Default is true.</summary>
    public bool RaiseOnlyOnMotion { get; set; } = true;

    /// <summary>Gets the optional motion detector to use for captured frames.</summary>
    public IMotionDetector? MotionDetector { get; } = motionDetector;

    /// <summary>Gets the additional detectors that can be applied to captured frames.</summary>
    public IList<VideoMonitorDetectorOptions> Detectors { get; set; } = [.. detectors ?? Array.Empty<VideoMonitorDetectorOptions>()];
}

/// <summary>
/// Configuration options for a specific detector to be applied to the video monitor's frames.
/// </summary>
/// <param name="Detector">The detector to use for processing frames.</param>
/// <param name="Recognizer">The recognizer to use for processing detected regions.</param>
/// <param name="ApplyOnlyOnMotion">A value indicating whether the detector should be applied only to frames with detected motion.</param>
public record VideoMonitorDetectorOptions(IDetector Detector, IRecognizer? Recognizer = null, bool ApplyOnlyOnMotion = true)
{
    /// <summary>Gets the detector to use for processing frames.</summary>
    public IDetector Detector { get; } = Detector;

    /// <summary>Gets the recognizer to use for processing detected regions.</summary>
    public IRecognizer? Recognizer { get; } = Recognizer;

    /// <summary>Gets or sets a value indicating whether the detector should be applied only to frames with detected motion. Default is true.</summary>
    public bool ApplyOnlyOnMotion { get; set; } = ApplyOnlyOnMotion;
}
