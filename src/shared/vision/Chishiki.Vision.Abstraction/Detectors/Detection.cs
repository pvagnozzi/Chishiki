// -----------------------------------------------------------------------------
// File:        Detection.cs
// Author:      Piergiorgio Vagnozzi
// Description: Represents a rectangular region within a frame.
// Created:     2025-01-01
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction.Models;

namespace Chishiki.Vision.Abstraction.Detectors;

/// <summary>Represents a rectangular region within a frame.</summary>
public record Detection
{
    /// <summary>
    /// Gets the detection rect.
    /// </summary>
    public Rect Rect { get; }

    /// <summary>
    /// Gets the area of the region, calculated as width multiplied by height.
    /// </summary>
    public double Area { get; init; }

    /// <summary>
    /// Gets the confidence score associated with this detection, typically in the range [0.0, 1.0], where higher values indicate greater confidence in the detection's validity.
    /// </summary>
    public float Score { get; init; }

    /// <summary>
    /// Gets or sets the label associated with this detection, which can be used to categorize or identify the detected object or region.
    /// </summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="Detection"/> record with the specified point and size.
    /// </summary>
    /// <param name="rect">The detection rectangle.</param>
    /// <param name="score">The confidence score associated with the detection.</param>
    /// <param name="area">The area of the region. If not provided, it will be calculated as width multiplied by height.</param>
    // ReSharper disable once MemberCanBePrivate.Global
    // ReSharper disable once MemberCanBeProtected.Global
    public Detection(Rect rect, float score = 0.0f, double area = -1)
    {
        Rect = rect;
        Score = score;
        Area = area >= 0 ? area : rect.Width * rect.Height;
    }
}
