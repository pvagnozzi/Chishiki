// -----------------------------------------------------------------------------
// File:        AsyncDisposable.cs
// Author:      Piergiorgio Vagnozzi
// Description: Abstract base class implementing IAsyncDisposable with structured logging for async resource cleanup.
// Created:     2026-04-26
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

namespace Chishiki;

/// <summary>Abstract base class implementing IAsyncDisposable with structured logging for async resource cleanup.</summary>
public abstract partial class AsyncDisposable : IAsyncDisposable
{
    /// <summary>Gets a value indicating whether the object has already been disposed. This flag prevents multiple disposal attempts and ensures that disposal logic is executed only once. .</summary>
    protected bool IsDisposed { get; private set; }

    /// <summary>Releases managed resources asynchronously. Override to dispose owned <see cref="IAsyncDisposable"/> or <see cref="IDisposable"/> members.</summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task representing the asynchronous managed resource cleanup.</returns>
    protected virtual ValueTask DisposeManagedAsync(CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;

    /// <summary>Releases unmanaged resources. Override only when holding raw OS handles that require synchronous cleanup.</summary>
    protected virtual void DisposeUnmanaged() { }

    /// <summary>Core async disposal logic that invokes either managed or unmanaged cleanup based on <paramref name="disposing"/>.</summary>
    /// <param name="disposing"><c>true</c> when called from <see cref="IAsyncDisposable.DisposeAsync"/>; <c>false</c> when called from the finalizer.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task representing the asynchronous disposal.</returns>
    protected virtual async ValueTask DisposeAsync(bool disposing, CancellationToken cancellationToken = default)
    {
        if (IsDisposed)
        {
            return;
        }

        try
        {
            if (disposing)
            {
                await DisposeManagedAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                DisposeUnmanaged();
            }
        }
        finally
        {
            IsDisposed = true;
        }
    }

    /// <summary>Finalizer that invokes unmanaged resource cleanup synchronously.</summary>
    ~AsyncDisposable() => DisposeUnmanaged();

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await DisposeAsync(disposing: true).ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Checks if the object has already been disposed and throws an <see cref="ObjectDisposedException"/> if it has. This method should be called at the beginning of any public method that accesses resources to ensure that operations are not performed on a disposed object.
    /// </summary>
    protected void CheckDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);
}
