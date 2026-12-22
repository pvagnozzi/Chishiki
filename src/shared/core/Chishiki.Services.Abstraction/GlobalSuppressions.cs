// -----------------------------------------------------------------------------
// File:        GlobalSuppressions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Declares assembly-level code analysis suppressions.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Naming", "CA1720:L'identificatore contiene il nome di tipo", Justification = "<In sospeso>", Scope = "type", Target = "~T:Chishiki.Services.Abstraction.Query.QueryValueType")]
