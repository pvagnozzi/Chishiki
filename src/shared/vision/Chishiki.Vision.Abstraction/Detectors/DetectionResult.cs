// -----------------------------------------------------------------------------
// File:        DetectionResult.cs
// Author:      Piergiorgio Vagnozzi
// Description: Holds the result of a single motion detection pass on a video frame.
// Created:     2025-01-01
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Vision.Abstraction.Detectors;

/// <summary>
/// Represents a frame and its detected regions at a specific time.
/// </summary>
/// <param name="Frame">The captured image frame.</param>
/// <param name="Detections">The detected regions in the frame.</param>
/// <param name="Timestamp">The UTC time associated with the frame.</param>
public record DetectionResult(
    IImage Frame,
    IReadOnlyList<Detection> Detections,
    DateTimeOffset Timestamp)
{
    /// <summary>Initializes a detection result with optional detections and timestamp.</summary>
    /// <param name="frame">The original captured frame.</param>
    /// <param name="detections">The collection of detected regions.</param>
    /// <param name="timestamp">The UTC timestamp when the frame was captured.</param>
    public DetectionResult(
        IImage frame,
        IEnumerable<Detection>? detections = null,
        DateTimeOffset? timestamp = null) : this(frame, detections is not null ? detections.ToArray() : [], timestamp ?? DateTimeOffset.UtcNow)
    {
    }


    /// <summary>Gets the original captured frame.</summary>
    public IImage OriginalFrame { get; init; } = Frame;

    /// <summary>Gets the annotated frame, if one was produced.</summary>
    public IImage? AnnotatedFrame { get; init; } = Frame;

    /// <summary>Gets the collection of detected regions.</summary>
    public IReadOnlyList<Detection> Detections { get; init; } = Detections;

    /// <summary>Gets the UTC timestamp associated with the captured frame.</summary>
    public DateTimeOffset Timestamp { get; init; } = Timestamp;
}

/// <summary>
/// Provides factory and query methods for detection results.
/// </summary>
public static class DetectionResultExtensions
{
    /// <summary>
    /// Creates a detection result from the supplied original frame, optional annotated frame, detections, and timestamp.
    /// </summary>
    /// <param name="originalFrame">The original captured frame.</param>
    /// <param name="annotatedFrame">The frame with motion regions highlighted.</param>
    /// <param name="detections">The collection of detected regions.</param>
    /// <param name="timestamp">The UTC timestamp when the frame was captured.</param>
    /// <returns>The created detection result.</returns>
    public static DetectionResult Create(
        this IImage originalFrame,
        IImage? annotatedFrame,
        IEnumerable<Detection> detections,
        DateTimeOffset? timestamp = null) =>
        new DetectionResult(originalFrame, detections.ToArray(), timestamp ?? DateTimeOffset.UtcNow)
        {
            AnnotatedFrame = annotatedFrame
        };

    /// <summary>
    /// Determines whether the specified detection result contains any detected regions.
    /// </summary>
    /// <param name="detectionResult">The detection result to check.</param>
    /// <returns><c>true</c> if there are any detections; otherwise, <c>false</c>.</returns>
    public static bool HasDetections(this DetectionResult detectionResult) =>
        detectionResult.Detections is not null && detectionResult.Detections.Count > 0;
}
