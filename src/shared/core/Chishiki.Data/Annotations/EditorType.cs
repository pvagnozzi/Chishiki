// -----------------------------------------------------------------------------
// File:        EditorType.cs
// Author:      Piergiorgio Vagnozzi
// Description: Enumeration of editor types for property editing in UI scaffolding.
// Created:     2024-04-15
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
namespace Chishiki.Data.Annotations;

/// <summary>Enumerates the types of editors that can be used to edit a property.</summary>
public enum EditorType
{
    /// <summary>A single-line text editor.</summary>
    Text,
    /// <summary>A numeric editor.</summary>
    Number,
    /// <summary>A date editor.</summary>
    Date,
    /// <summary>A time editor.</summary>
    Time,
    /// <summary>A date and time editor.</summary>
    DateTime,
    /// <summary>An email address editor.</summary>
    Email,
    /// <summary>A URL editor.</summary>
    Url,
    /// <summary>A phone number editor.</summary>
    Phone,
    /// <summary>A password editor.</summary>
    Password,
    /// <summary>A hidden editor.</summary>
    Hidden,
    /// <summary>A multiline text editor.</summary>
    Multiline,
    /// <summary>A checkbox editor.</summary>
    Checkbox,
    /// <summary>A radio button editor.</summary>
    Radio,
    /// <summary>A selection editor.</summary>
    Select,
    /// <summary>A file upload editor.</summary>
    File,
    /// <summary>An image upload editor.</summary>
    Image,
    /// <summary>A color editor.</summary>
    Color,
    /// <summary>A range slider editor.</summary>
    Range,
    /// <summary>A search editor.</summary>
    Search,
}


