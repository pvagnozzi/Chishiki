// -----------------------------------------------------------------------------
// File:        IDetector.cs
// Author:      Piergiorgio Vagnozzi
// Description: Detector base class.
// Created:     2025-01-01
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Services;

namespace Chishiki.Vision.Abstraction.Detectors;

/// <summary>
/// Defines a detector that can analyze video frames and detect specific features or objects based on a background model.
/// </summary>
public interface IDetector : IService
{
    /// <summary>Analyzes the supplied <paramref name="frame"/> and returns its detection result.</summary>
    /// <param name="frame">The current video frame to analyze.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A <see cref="DetectionResult"/> describing the detections in the frame.</returns>
    Task<DetectionResult> DetectAsync(IImage frame, CancellationToken cancellationToken = default);

    /// <summary>Resets the internal model, discarding accumulated history.</summary>
    void Reset();
}
