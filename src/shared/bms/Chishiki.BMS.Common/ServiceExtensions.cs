// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI extensions for Chishiki.BMS.Common.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chishiki.BMS.Common;

/// <summary><see cref="IServiceCollection"/> extensions for BMS Common.</summary>
public static class ServiceExtensions
{
    /// <summary>
    /// Registers the BMS common infrastructure.
    /// Protocol-specific packages register their own <c>AddBmsXxx()</c> extensions.
    /// </summary>
    public static IServiceCollection AddBmsCommon(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IBmsFactory>(
            _ => throw new InvalidOperationException(
                "No BMS factory registered. Call AddBmsDaly(), AddBmsPylontech(), etc."));

        return services;
    }
}
