// -----------------------------------------------------------------------------
// File:        IDrawer.cs
// Author:      Piergiorgio Vagnozzi
// Description: Interface for drawing detections on images.
// Created:     2026-06-07
// Modified:    2026-06-07
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Recognizers;

namespace Chishiki.Vision.Abstraction.Drawers;

/// <summary>Defines the contract for drawing detections on images.</summary>
public interface IDrawer
{
    /// <summary>
    /// Gets the configuration options for the drawer, including highlight color, thickness, and font scale.
    /// </summary>
    DrawerOptions Options { get; }

    /// <summary>Draws detection on the specified image.</summary>
    /// <remarks>
    /// This method performs drawing operations on the provided image, annotating it with visual indicators
    /// for the detected region. The implementation is responsible for handling optional features
    /// such as recognition text display.
    /// </remarks>
    /// <param name="image">The image on which to draw. The image is modified in-place.</param>
    /// <param name="detections">The detections to draw.</param>
    /// <returns>The image with the detections drawn on it.</returns>
    IImage DrawDetections(IImage image, Detection[] detections);

    /// <summary>Draws detection on the specified image.</summary>
    /// <remarks>
    /// This method performs drawing operations on the provided image, annotating it with visual indicators
    /// for the detected region. The implementation is responsible for handling optional features
    /// such as recognition text display.
    /// </remarks>
    /// <param name="image">The image on which to draw. The image is modified in-place.</param>
    /// <param name="recognitions">The recognitions to draw.</param>
    /// <returns>The image with the recognitions drawn on it.</returns>
    IImage DrawRecognitions(IImage image, Recognition[] recognitions);
}

