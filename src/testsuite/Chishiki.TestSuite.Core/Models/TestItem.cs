// -----------------------------------------------------------------------------
// File:        TestItem.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for TestItem.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.TestSuite.Models;

/// <summary>
/// Represents a test item in the test suite, which inherits from TestNamedObject.
/// </summary>
public class TestItem : TestNamedObject
{
    /// <summary>
    /// Gets or sets the URL associated with the test item.
    /// </summary>
    public string Url { get; internal set; } = string.Empty;
}
