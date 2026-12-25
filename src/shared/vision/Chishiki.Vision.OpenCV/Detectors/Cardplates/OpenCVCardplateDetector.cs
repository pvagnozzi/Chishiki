// -----------------------------------------------------------------------------
// File:        OpenCVCardplateDetector.cs
// Author:      Piergiorgio Vagnozzi
// Description: OpenCV-based detector for vehicle cardplates with optional text recognition.
// Created:     2026-06-07
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Detectors.Cardplates;
using Microsoft.Extensions.Logging;
using OpenCvSharp;
using OpenCvRect = OpenCvSharp.Rect;
using VisionRect = Chishiki.Vision.Abstraction.Models.Rect;

namespace Chishiki.Vision.OpenCV.Detectors.Cardplates;

/// <summary>Detects vehicle cardplates in frames by combining OpenCV contour filtering with an optional text recognition step.</summary>
/// <remarks>Concrete implementations provide the cardplate recognition behavior.</remarks>
public partial class OpenCVCardplateDetector : OpenCVDetector, ICardplateDetector
{
    /// <summary>Stores close kernel for this type's operations.</summary>
    private readonly Mat _closeKernel;

    /// <summary>Gets the strongly typed cardplate detector options.</summary>
    public new OpenCVCardplateDetectorOptions Options => (OpenCVCardplateDetectorOptions)base.Options;

    /// <summary>Initializes the cardplate detector with the supplied options and logger.</summary>
    /// <param name="options">The detector configuration options.</param>
    /// <param name="logger">The logger used for diagnostics.</param>
    protected OpenCVCardplateDetector(OpenCVCardplateDetectorOptions options, ILogger<OpenCVCardplateDetector> logger)
        : base(options, logger)
    {
        _closeKernel = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(Math.Max(1, options.MorphologyKernelWidth), Math.Max(1, options.MorphologyKernelHeight)));
    }


    /// <inheritdoc/>
    public override void Reset() => CheckDisposed();

    /// <inheritdoc/>
    protected override Task<DetectionResult> ProcessFrameAsync(IImage originalImage, Mat image, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CheckDisposed();

        try
        {
            using var grayscale = image.ToGrayscale();
            using var blurred = new Mat();
            using var binary = new Mat();
            using var closed = new Mat();

            var blurKernel = Options.GaussianKernelSize.EnsureOddKernel();
            Cv2.GaussianBlur(grayscale, blurred, new Size(blurKernel, blurKernel), 0);
            Cv2.AdaptiveThreshold(
                blurred,
                binary,
                255,
                AdaptiveThresholdTypes.GaussianC,
                ThresholdTypes.BinaryInv,
                Options.AdaptiveThresholdBlockSize.EnsureOddKernel(),
                Options.AdaptiveThresholdC);
            Cv2.MorphologyEx(binary, closed, MorphTypes.Close, _closeKernel, iterations: Options.MorphologyIterations);

            Cv2.FindContours(closed, out var contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
            LogContoursDiscovered(Logger, contours.Length);

            var candidates = contours
                .Select(contour => CreateCandidate(contour, image.Size()))
                .Where(static candidate => candidate is not null)
                .Select(static candidate => candidate!.Value)
                .OrderByDescending(static candidate => candidate.DetectionScore)
                .Take(Math.Max(0, Options.MaxCandidates))
                .ToList();

            LogCandidatesAccepted(Logger, candidates.Count);

            var detections = new List<Detection>(candidates.Count);
            foreach (var candidate in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                detections.Add(new Detection(
                    new VisionRect(candidate.Region.X, candidate.Region.Y, candidate.Region.Width, candidate.Region.Height),
                    candidate.DetectionScore,
                    candidate.Area)
                {
                    Label = "Cardplate"
                });
            }

            LogDetectionCompleted(Logger, detections.Count, 0);
            return Task.FromResult(new DetectionResult(originalImage, detections: detections));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogDetectionFailed(Logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    protected override async ValueTask DisposeManagedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _closeKernel.Dispose();
        await base.DisposeManagedAsync(cancellationToken);
    }

    #region Private Helpers
    /// <summary>Performs the create candidate operation using the supplied arguments.</summary>
    /// <param name="contour">The contour argument.</param>
    /// <param name="imageSize">The image size argument.</param>
    /// <returns>The operation result as CandidateDetection?.</returns>
    private CandidateDetection? CreateCandidate(Point[] contour, Size imageSize)
    {
        var area = Cv2.ContourArea(contour);
        if (area < Options.MinContourArea)
        {
            return null;
        }

        var rect = Cv2.BoundingRect(contour);
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return null;
        }

        var aspectRatio = rect.Width / (double)rect.Height;
        if (aspectRatio < Options.MinAspectRatio || aspectRatio > Options.MaxAspectRatio)
        {
            return null;
        }

        var rectangularity = area / (rect.Width * (double)rect.Height);
        if (rectangularity < Options.MinRectangularity)
        {
            return null;
        }

        var paddedRect = rect.ExpandRect(imageSize, Options.CandidatePaddingFactor);
        return new CandidateDetection(paddedRect, area, aspectRatio.CalculateDetectionScore(rectangularity));
    }

    /// <summary>Defines the candidate detection contract and implementation members.</summary>
    /// <param name="Region">The region argument.</param>
    /// <param name="Area">The area argument.</param>
    /// <param name="DetectionScore">The detection score argument.</param>
    private readonly record struct CandidateDetection(OpenCvRect Region, double Area, float DetectionScore);
    #endregion

    #region Log Messages
    /// <summary>Emitted when raw contour extraction completes for the current frame.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Debug, Message = "Cardplate detector discovered {ContourCount} raw contour candidates.")]
    private static partial void LogContoursDiscovered(ILogger logger, int contourCount);

    /// <summary>Emitted when geometric filtering accepts candidate regions for recognition.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Debug, Message = "Cardplate detector accepted {CandidateCount} candidate regions for recognition.")]
    private static partial void LogCandidatesAccepted(ILogger logger, int candidateCount);

    /// <summary>Emitted after the cardplate detection pass completes successfully.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Debug, Message = "Cardplate detection completed with {DetectionCount} detections and {RecognizedCount} recognized cardplates.")]
    private static partial void LogDetectionCompleted(ILogger logger, int detectionCount, int recognizedCount);

    /// <summary>Emitted when recognition of an individual candidate region fails unexpectedly.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Error, Message = "Cardplate recognition failed for candidate region at ({CandidateX}, {CandidateY}, {CandidateWidth}, {CandidateHeight}).")]
    private static partial void LogCandidateRecognitionFailed(ILogger logger, int candidateX, int candidateY, int candidateWidth, int candidateHeight, Exception exception);

    /// <summary>Emitted when the detector fails unexpectedly while processing a frame.</summary>
    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Error, Message = "Cardplate detection failed.")]
    private static partial void LogDetectionFailed(ILogger logger, Exception exception);
    #endregion
}
