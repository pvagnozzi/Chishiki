// -----------------------------------------------------------------------------
// File:        TestGroup.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for TestGroup.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.TestSuite.Models;

/// <summary>
/// Represents a test group in the test suite, which inherits from TestNamedObject.
/// </summary>
public class TestGroup : TestNamedObject
{
    /// <summary>
    /// Gets or sets the list of test items associated with this test group.
    /// </summary>
    public IList<TestItem> TestItems { get; set; } = [];
}
