// -----------------------------------------------------------------------------
// File:        ServiceExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: DI extensions for Chishiki.BMS.Pylontech.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chishiki.BMS.Pylontech;

/// <summary><see cref="IServiceCollection"/> extensions for the Pylontech BMS library.</summary>
public static class ServiceExtensions
{
    /// <summary>
    /// Registers the Pylontech BMS implementation so that <see cref="IBmsFactory"/>
    /// resolves to <see cref="PylontechBmsFactory"/>.
    /// </summary>
    public static IServiceCollection AddBmsPylontech(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _ = services.AddBmsCommon();
        _ = services.Replace(ServiceDescriptor.Singleton<IBmsFactory, PylontechBmsFactory>());
        return services;
    }
}
