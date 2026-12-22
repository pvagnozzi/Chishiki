// -----------------------------------------------------------------------------
// File:        TestProject.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for TestProject.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.TestSuite.Models;

/// <summary>
/// Represents a test project in the test suite, which inherits from TestNamedObject.
/// </summary>
public class TestProject : TestNamedObject
{
    /// <summary>
    /// Gets or sets the list of test groups associated with this test project.
    /// </summary>
    public IList<TestGroup> TestGroups { get; set; } = [];
}
