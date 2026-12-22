// -----------------------------------------------------------------------------
// File:        OpenCVFaceDetector.cs
// Author:      Piergiorgio Vagnozzi
// Description: OpenCV-based detector for faces with optional identity recognition.
// Created:     2026-06-07
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction;
using Chishiki.Vision.Abstraction.Detectors;
using Chishiki.Vision.Abstraction.Detectors.Faces;
using Chishiki.Vision.Abstraction.Recognizers;
using Microsoft.Extensions.Logging;
using OpenCvSharp;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;
using OpenCvRect = OpenCvSharp.Rect;
using VisionRect = Chishiki.Vision.Abstraction.Models.Rect;

namespace Chishiki.Vision.OpenCV.Detectors.Faces;

/// <summary>Detects faces in frames by combining an OpenCV cascade classifier with an optional recognition step.</summary>
/// <remarks>The optional recognizer is created from the configured model path.</remarks>
public partial class OpenCVFaceDetector : OpenCVDetector, IFaceDetector
{
    /// <summary>Gets the cascade classifier used to detect faces.</summary>
    private readonly CascadeClassifier _cascadeClassifier;

    /// <summary>Gets the optional recognizer used to identify detected faces.</summary>
    private readonly OpenCVLBPHFaceRecognizer? _recognizer;

    /// <summary>Gets the strongly typed face detector options.</summary>
    public new OpenCVFaceDetectorOptions Options => (OpenCVFaceDetectorOptions)base.Options;

    /// <summary>Initializes a face detector with the supplied options and logger.</summary>
    /// <param name="options">The detector configuration options.</param>
    /// <param name="logger">The logger used for diagnostics.</param>
    public OpenCVFaceDetector(
        OpenCVFaceDetectorOptions options,
        ILogger<OpenCVFaceDetector> logger)
        : base(options, logger)
    {
        ArgumentNullException.ThrowIfNull(options);

        var cascadeModelPath = Path.GetFullPath(options.CascadeModelPath);
        if (!File.Exists(cascadeModelPath))
        {
            throw new FileNotFoundException($"The face cascade model '{cascadeModelPath}' was not found.", cascadeModelPath);
        }

        _cascadeClassifier = new CascadeClassifier(cascadeModelPath);
        if (_cascadeClassifier.Empty())
        {
            _cascadeClassifier.Dispose();
            throw new InvalidOperationException($"The face cascade model '{cascadeModelPath}' could not be loaded.");
        }

        try
        {
            _recognizer = CreateDefaultRecognizer(options, logger);
            if (options.RequireRecognition && _recognizer is null)
            {
                throw new InvalidOperationException(
                    "Face recognition is required, but no recognition model path was configured.");
            }

            if (_recognizer is null)
            {
                LogRecognitionDisabled(logger);
            }
        }
        catch
        {
            _cascadeClassifier.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    protected override async Task<DetectionResult> ProcessFrameAsync(IImage originalImage, Mat image, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CheckDisposed();

        try
        {
            using var grayscale = image.ToGrayscale();
            if (Options.EqualizeHistogram)
            {
                Cv2.EqualizeHist(grayscale, grayscale);
            }

            var minSize = new Size(Math.Max(1, Options.MinFaceWidth), Math.Max(1, Options.MinFaceHeight));
            Size? maxSize = Options.MaxFaceWidth > 0 && Options.MaxFaceHeight > 0
                ? new Size(Options.MaxFaceWidth, Options.MaxFaceHeight)
                : null;

            var faceRegions = _cascadeClassifier.DetectMultiScale(grayscale, Options.ScaleFactor, Options.MinNeighbors, HaarDetectionTypes.ScaleImage, minSize, maxSize);
            LogFacesDetected(Logger, faceRegions.Length);

            var detections = new List<Detection>(faceRegions.Length);
            var recognizedCount = 0;
            foreach (var faceRegion in faceRegions)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var recognition = await RecognizeFaceAsync(image, faceRegion, cancellationToken);
                if (Options.RequireRecognition && !recognition.HasRecognition)
                {
                    continue;
                }

                if (recognition.HasRecognition)
                {
                    recognizedCount++;
                }

                detections.Add(new Detection(
                    new VisionRect(faceRegion.X, faceRegion.Y, faceRegion.Width, faceRegion.Height),
                    CalculateDetectionScore(faceRegion, image.Size()),
                    faceRegion.Width * (double)faceRegion.Height)
                {
                    Label = recognition.LabelId ?? "Face"
                });
            }

            LogDetectionCompleted(Logger, detections.Count, recognizedCount);
            return new DetectionResult(originalImage, detections: detections);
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
        _cascadeClassifier.Dispose();
        if (_recognizer is not null)
        {
            await _recognizer.DisposeAsync();
        }

        await base.DisposeManagedAsync(cancellationToken);
    }

    #region Private Helpers
    /// <summary>Recognizes a detected face region when a recognizer is configured.</summary>
    /// <param name="image">The frame containing the detected face.</param>
    /// <param name="region">The detected face region.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The recognition result for the face region.</returns>
    private async Task<Recognition> RecognizeFaceAsync(Mat image, OpenCvRect region, CancellationToken cancellationToken)
    {
        if (_recognizer is null)
        {
            return new Recognition(new Detection(new VisionRect(0, 0, region.Width, region.Height)));
        }

        try
        {
            using var face = new Mat(image, region);
            using var faceImage = new OpenCVImage(face.Clone());
            return await _recognizer.RecognizeAsync(faceImage, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogCandidateRecognitionFailed(Logger, region.X, region.Y, region.Width, region.Height, ex);
            throw;
        }
    }

    /// <summary>Creates the optional recognizer when a model path is configured.</summary>
    /// <param name="options">The detector options containing the recognizer configuration.</param>
    /// <param name="logger">The logger used by the recognizer.</param>
    /// <returns>The configured recognizer, or <see langword="null"/> when no model path is configured.</returns>
    private static OpenCVLBPHFaceRecognizer? CreateDefaultRecognizer(OpenCVFaceDetectorOptions options, ILogger logger) =>
        !string.IsNullOrWhiteSpace(options.RecognizerOptions.ModelPath)
            ? new OpenCVLBPHFaceRecognizer(options.RecognizerOptions, logger)
            : null;

    /// <summary>Calculates a confidence score from the face region's share of the frame.</summary>
    /// <param name="region">The detected face region.</param>
    /// <param name="imageSize">The dimensions of the source frame.</param>
    /// <returns>A normalized confidence score between zero and one.</returns>
    private static float CalculateDetectionScore(OpenCvRect region, Size imageSize)
    {
        var imageArea = Math.Max(1.0, imageSize.Width * (double)imageSize.Height);
        var areaRatio = region.Width * (double)region.Height / imageArea;
        return (float)Math.Clamp(areaRatio * 12.0, 0.0, 1.0);
    }
    #endregion

    #region Log Messages
    /// <summary>Emitted when the detector runs without a configured recognizer.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Face detector recognition step is disabled because no recognizer model was configured.")]
    private static partial void LogRecognitionDisabled(ILogger logger);

    /// <summary>Emitted when face regions are detected by the cascade classifier.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Face detector discovered {FaceCount} face candidates.")]
    private static partial void LogFacesDetected(ILogger logger, int faceCount);

    /// <summary>Emitted after the face detection pass completes successfully.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Face detection completed with {DetectionCount} detections and {RecognizedCount} recognized faces.")]
    private static partial void LogDetectionCompleted(ILogger logger, int detectionCount, int recognizedCount);

    /// <summary>Emitted when recognition of an individual face region fails unexpectedly.</summary>
    [LoggerMessage(Level = LogLevel.Error, Message = "Face recognition failed for candidate region at ({CandidateX}, {CandidateY}, {CandidateWidth}, {CandidateHeight}).")]
    private static partial void LogCandidateRecognitionFailed(ILogger logger, int candidateX, int candidateY, int candidateWidth, int candidateHeight, Exception exception);

    /// <summary>Emitted when the detector fails unexpectedly while processing a frame.</summary>
    [LoggerMessage(Level = LogLevel.Error, Message = "Face detection failed.")]
    private static partial void LogDetectionFailed(ILogger logger, Exception exception);

    /// <inheritdoc/>
    public override void Reset() => CheckDisposed();
    #endregion
}
