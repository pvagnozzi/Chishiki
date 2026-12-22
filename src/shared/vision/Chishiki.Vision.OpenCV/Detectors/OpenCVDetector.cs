// -----------------------------------------------------------------------------
// File:        OpenCVDetector.cs
// Author:      Piergiorgio Vagnozzi
// Description: Base class for OpenCV-based detectors.
// Created:     2025-01-01
// Modified:    2026-10-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Common.Detectors;
using Microsoft.Extensions.Logging;
using OpenCvSharp;
using OpenCvRect = OpenCvSharp.Rect;

namespace Chishiki.Vision.OpenCV.Detectors;

/// <summary>Provides the shared frame conversion and annotation pipeline for OpenCV-backed detectors.</summary>
/// <remarks>Initializes an OpenCV detector with its options and logger.</remarks>
/// <param name="options">The configuration options for the detector.</param>
/// <param name="logger">The logger used for diagnostics.</param>
public abstract partial class OpenCVDetector(DetectorOptions options, ILogger logger) : Detector(options, logger)
{
    /// <inheritdoc/>
    public override async Task<DetectionResult> DetectAsync(IImage frame, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frame);
        cancellationToken.ThrowIfCancellationRequested();
        CheckDisposed();

        using var ownedMat = frame is OpenCVImage ? null : frame.ToMat();
        var mat = frame is OpenCVImage openCvImage ? openCvImage.Mat : ownedMat!;
        if (mat.Empty())
        {
            LogEmptyFrame(Logger);
            return CreateEmptyResult(frame);
        }

        var result = await ProcessFrameAsync(frame, mat, cancellationToken);
        var annotated = DrawDetections(mat, result.Detections);
        return result with { AnnotatedFrame = new OpenCVImage(annotated) };
    }

    /// <summary>
    /// Preprocesses the input frame before detection. This virtual method can be overridden by derived classes to apply specific preprocessing steps to the input image, such as resizing, color conversion, or noise reduction, before the actual detection logic is executed. By default, it returns the original image without modification.
    /// </summary>
    /// <param name="image">The OpenCV Mat object representing the image frame.</param>
    /// <returns></returns>
    protected virtual Mat PreprocessFrame(Mat image) => image;

    /// <summary>Processes one image frame and returns the detections found.</summary>
    /// <param name="originalImage">The original frame.</param>
    /// <param name="image">The OpenCV image data.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The detection result for the frame.</returns>
    protected abstract Task<DetectionResult> ProcessFrameAsync(IImage originalImage, Mat image, CancellationToken cancellationToken = default);

    /// <summary>Draws detection rectangles on a cloned frame so the captured source remains unchanged.</summary>
    /// <param name="image">The source frame to annotate.</param>
    /// <param name="detections">The detections to draw.</param>
    /// <returns>A new frame containing the detection annotations.</returns>
    protected virtual Mat DrawDetections(Mat image, IEnumerable<Detection> detections)
    {
        var annotated = image.Clone();
        foreach (var detection in detections)
        {
            var rect = detection.Rect;
            Cv2.Rectangle(annotated, new OpenCvRect(rect.X, rect.Y, rect.Width, rect.Height), new Scalar(0, 255, 0), 2);
        }

        return annotated;
    }

    /// <summary>Creates an empty result for an empty frame.</summary>
    /// <param name="image">The image associated with the result.</param>
    /// <returns>An empty detection result.</returns>
    protected virtual DetectionResult CreateEmptyResult(IImage image) => new(image);

    /// <summary>Emitted when an empty frame is received and skipped.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Debug, Message = "Empty frame received; skipping detection.")]
    private static partial void LogEmptyFrame(ILogger logger);
}

