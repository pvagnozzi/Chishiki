// -----------------------------------------------------------------------------
// File:        OpenCVDrawer.cs
// Author:      Piergiorgio Vagnozzi
// Description: OpenCV implementation for drawing vehicle cardplate detections.
// Created:     2026-06-07
// Modified:    2026-10-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Drawers;
using Chishiki.Vision.Abstraction.Recognizers;
using Microsoft.Extensions.Logging;
using OpenCvSharp;

namespace Chishiki.Vision.OpenCV.Drawers;

/// <summary>Draws vehicle cardplate detections on OpenCV Mat images with optional recognition text.</summary>
/// <remarks>Initializes a new <see cref="DrawerOptions"/> with the supplied options and logger.</remarks>
/// <param name="options">Drawer configuration options containing highlight color and thickness.</param>
/// <param name="logger">Logger used for diagnostics.</param>
public partial class OpenCVDrawer(DrawerOptions options, ILogger<OpenCVDrawer> logger) : IDrawer
{
    /// <summary>Gets the drawer options.</summary>
    public DrawerOptions Options { get; } = options ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc/>
    public IImage DrawDetections(IImage image, Detection[] detections)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(detections);

        var openCvImage = image as OpenCVImage;
        using var ownedImage = openCvImage is null ? image.ToOpenCVImage() : null;
        var mat = openCvImage?.Mat ?? ownedImage!.Mat;
        if (mat.Empty())
        {
            LogImageEmpty();
            return image;
        }

        foreach (var detection in detections)
        {
            DrawDetection(mat, detection);
        }

        return openCvImage is null ? new OpenCVImage(mat.Clone()) : image;
    }

    /// <inheritdoc/>
    public IImage DrawRecognitions(IImage image, Recognition[] recognitions)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(recognitions);

        var openCvImage = image as OpenCVImage;
        using var ownedImage = openCvImage is null ? image.ToOpenCVImage() : null;
        var mat = openCvImage?.Mat ?? ownedImage!.Mat;
        if (mat.Empty())
        {
            LogImageEmpty();
            return image;
        }

        foreach (var recognition in recognitions)
        {
            DrawDetection(mat, recognition.Detection with { Label = recognition.LabelId ?? string.Empty });
        }

        return openCvImage is null ? new OpenCVImage(mat.Clone()) : image;
    }

    /// <summary>Draws one detection on the supplied image.</summary>
    /// <param name="image">The image to modify.</param>
    /// <param name="detection">The detection to draw.</param>
    public void DrawDetection(IImage image, Detection detection)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(detection);

        var openCvImage = image as OpenCVImage;
        using var ownedImage = openCvImage is null ? image.ToOpenCVImage() : null;
        var mat = openCvImage?.Mat ?? ownedImage!.Mat;
        if (mat.Empty())
        {
            LogImageEmpty();
            return;
        }

        DrawDetection(mat, detection);
    }

    /// <summary>
    /// Draws a vehicle cardplate detection on the provided OpenCV Mat image, including an optional recognized text label.
    /// </summary>
    /// <param name="mat">The OpenCV Mat to draw on.</param>
    /// <param name="detection">The detection containing the recognized text.</param>
    public void DrawDetection(Mat mat, Detection detection)
    {
        ArgumentNullException.ThrowIfNull(mat);
        ArgumentNullException.ThrowIfNull(detection);

        var color = Options.DetectionStyle.RegionColor.ToScalar();
        var rect = new Rect(detection.Rect.X, detection.Rect.Y, detection.Rect.Width, detection.Rect.Height);
        Cv2.Rectangle(mat, rect, color, Options.DetectionStyle.RegionThickness);

        DrawRecognitionText(mat, detection);

        LogDetectionDrawn(detection.Rect.X, detection.Rect.Y, detection.Rect.Width, detection.Rect.Height);
    }

    /// <summary>Draws the recognized cardplate text above or below the detection region.</summary>
    /// <param name="mat">The OpenCV Mat to draw on.</param>
    /// <param name="detection">The detection containing the recognized text.</param>
    private void DrawRecognitionText(Mat mat, Detection detection)
    {
        if (string.IsNullOrWhiteSpace(detection.Label))
        {
            return;
        }

        var style = Options.RecognitionStyle;
        var color = style.TextColor.ToScalar();
        var textThickness = Math.Max(1, style.RegionThickness);
        var textOriginY = detection.Rect.Y > 16
            ? detection.Rect.Y - 6
            : detection.Rect.Y + detection.Rect.Height + 16;

        Cv2.PutText(
            mat,
            detection.Label,
            new Point(detection.Rect.X, textOriginY),
            HersheyFonts.HersheySimplex,
            style.TextFontScale,
            color,
            textThickness,
            LineTypes.AntiAlias);

        LogTextDrawn(detection.Label);
    }

    #region Log Messages
    /// <summary>Emitted when a cardplate detection is drawn.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Debug, Message = "Cardplate detection drawn at ({X}, {Y}, {Width}, {Height}).")]
    private partial void LogDetectionDrawn(int x, int y, int width, int height);

    /// <summary>Emitted when cardplate text is drawn on the image.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Debug, Message = "Cardplate text '{Text}' drawn on image.")]
    private partial void LogTextDrawn(string text);

    /// <summary>Emitted when the image is empty or invalid.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Warning, Message = "Cannot draw detection on empty image.")]
    private partial void LogImageEmpty();
    #endregion
}
