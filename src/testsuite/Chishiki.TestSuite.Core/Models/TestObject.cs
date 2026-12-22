// -----------------------------------------------------------------------------
// File:        TestObject.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for TestObject.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.TestSuite.Models;

/// <summary>
/// Represents a test item in the test suite.
/// </summary>
public class TestObject
{
    /// <summary>
    /// Gets or sets the unique identifier for the test object.
    /// </summary>
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the creation timestamp of the test object.
    /// </summary>
    public DateTimeOffset CreatedAt { get; internal set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets the last updated timestamp of the test object.
    /// </summary>
    public DateTimeOffset UpdatedAt { get; internal set; } = DateTimeOffset.UtcNow;
}
