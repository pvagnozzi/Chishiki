// -----------------------------------------------------------------------------
// File:        Detector.cs
// Author:      Piergiorgio Vagnozzi
// Description: Detector base class.
// Created:     2025-01-01
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services;
using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Microsoft.Extensions.Logging;

namespace Chishiki.Vision.Common.Detectors;

/// <summary>
/// Base class for stateful detectors that analyse sequential video frames. Concrete implementations should inherit from this class and implement the abstract members to provide specific detection functionality.
/// </summary>
/// <param name="options">The configuration options for the detector.</param>
/// <param name="logger">Logger instance.</param>
public abstract class Detector(DetectorOptions options, ILogger logger) :
    Service(logger), IDetector
{
    /// <summary> Gets the detector options. </summary>
    public DetectorOptions Options { get; } = options;

    /// <summary>Analyzes the supplied <paramref name="frame"/> and returns its detection result.</summary>
    /// <param name="frame">Source frame.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A <see cref="DetectionResult"/> describing the detections in the frame.</returns>
    public abstract Task<DetectionResult> DetectAsync(IImage frame, CancellationToken cancellationToken = default);

    /// <summary> Resets the history. </summary>
    public abstract void Reset();
}
