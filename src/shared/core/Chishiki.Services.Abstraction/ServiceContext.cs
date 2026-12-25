// -----------------------------------------------------------------------------
// File:        ServiceContext.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for ServiceContext.
// Created:     2026-09-27
// Modified:    2026-09-27
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki.Services.Abstraction;

/// <summary>
/// Service context.
/// </summary>
public record ServiceContext : Context, IServiceContext;
