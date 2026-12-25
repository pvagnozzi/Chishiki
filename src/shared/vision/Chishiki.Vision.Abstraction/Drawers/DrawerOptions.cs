// -----------------------------------------------------------------------------
// File:        DrawerOptions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Configuration options for drawing operations.
// Created:     2026-06-07
// Modified:    2026-06-07
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Vision.Abstraction.Models;

namespace Chishiki.Vision.Abstraction.Drawers;

/// <summary>
/// Configuration options for drawing vehicle cardplate detections.
/// </summary>
public class DrawerOptions
{
    /// <summary>
    /// Gets or sets the style for drawn detection rectangles.
    /// </summary>    
    public DrawerStyle DetectionStyle { get; set; } = new DrawerStyle();

    /// <summary>
    /// Gets or sets the style for drawn recognition text.
    /// </summary>
    public DrawerStyle RecognitionStyle { get; set; } = new DrawerStyle();
}

/// <summary>
/// Drawer style configuration for customizing the appearance of drawn elements.
/// </summary>
public record DrawerStyle
{
    /// <summary>Gets or sets the color for drawn detection rectangles.</summary>
    /// <remarks>Default: Green (0, 255, 0).</remarks>
    public Color RegionColor { get; set; } = new Color(0, 255, 0);

    /// <summary>Gets or sets the thickness of drawn rectangle borders and text.</summary>
    /// <remarks>Default: 2 pixels.</remarks>
    public int RegionThickness { get; set; } = 2;

    /// <summary>
    /// Gets or sets the text color for drawn recognition text.
    /// </summary>
    public Color TextColor { get; set; } = new Color(0, 255, 0);

    /// <summary>Gets or sets the font scale for drawn text.</summary>
    /// <remarks>Default: 0.55.</remarks>
    public double TextFontScale { get; set; } = 0.55;
}
