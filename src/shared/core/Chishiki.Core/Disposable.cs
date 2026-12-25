// -----------------------------------------------------------------------------
// File:        Disposable.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base class implementing IDisposable with structured logging and error handling.
// Created:     2024-04-15
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Chishiki;

/// <summary>Provides a disposable base class for managed and unmanaged resource cleanup.</summary>
public abstract class Disposable : IDisposable
{
    /// <summary>Gets the logger used by derived disposable implementations.</summary>
    protected ILogger Logger { get; }

    /// <summary>Initializes a disposable base class.</summary>
    /// <param name="logger">Optional logger for diagnostics.</param>
    protected Disposable(ILogger? logger = null)
    {
        Logger = logger ?? NullLogger.Instance;
    }

    /// <summary>Gets a value indicating whether the object has already been disposed. This flag prevents multiple disposal attempts and ensures that disposal logic is executed only once.</summary>
    protected bool DisposedValue { get; private set; }

    /// <summary>Releases managed resources. Override to dispose owned <see cref="IDisposable"/> members.</summary>
    protected virtual void DisposeManaged() { }

    /// <summary>Releases unmanaged resources. Override only when holding raw OS handles.</summary>
    protected virtual void DisposeUnmanaged() { }

    /// <summary>Core disposal logic that invokes either managed or unmanaged cleanup based on <paramref name="disposing"/>.</summary>
    /// <param name="disposing"><c>true</c> when called from <see cref="IDisposable.Dispose"/>; <c>false</c> when called from the finalizer.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (DisposedValue)
        {
            return;
        }

        try
        {
            if (disposing)
            {
                DisposeManaged();
            }
            else
            {
                DisposeUnmanaged();
            }
        }
        finally
        {
            DisposedValue = true;
        }
    }

    /// <summary>
    /// Throws an exception if this object has been disposed.
    /// </summary>
    protected void CheckDisposed() => ObjectDisposedException.ThrowIf(DisposedValue, this);

    /// <summary>Finalizer that invokes unmanaged resource cleanup.</summary>
    ~Disposable() => Dispose(disposing: false);

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
