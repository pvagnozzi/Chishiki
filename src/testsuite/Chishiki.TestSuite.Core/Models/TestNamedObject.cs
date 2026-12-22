// -----------------------------------------------------------------------------
// File:        TestNamedObject.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for TestNamedObject.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.TestSuite.Models;

/// <summary>
/// Represents a named test object in the test suite, which inherits from TestObject.
/// </summary>
public class TestNamedObject : TestObject
{
    /// <summary>
    /// Gets or sets the name of the test object.
    /// </summary>
    public string Name { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the test object.
    /// </summary>
    public string Description { get; internal set; } = string.Empty;
}
