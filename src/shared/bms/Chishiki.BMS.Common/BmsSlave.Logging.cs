// -----------------------------------------------------------------------------
// File:        BmsSlave.Logging.cs
// Author:      Piergiorgio Vagnozzi
// Description: Source-generated log messages for BmsSlave.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.Common;

internal static partial class BmsSlaveLogging
{
    [LoggerMessage(Level = LogLevel.Error, Message = "BMS slave error processing incoming request")]
    public static partial void LogRequestError(ILogger logger, Exception ex);
}
