// -----------------------------------------------------------------------------
// File:        Program.cs
// Author:      Piergiorgio Vagnozzi
// Description: Compares shared text chunking with the prior range-allocation implementation.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Diagnostics;
using Chishiki;

/// <summary>Runs a repeatable allocation comparison for shared chunking.</summary>
internal static class Program
{
    /// <summary>Checks equivalent output before reporting warmed-up measurements.</summary>
    private static void Main()
    {
        var text = string.Join(' ', Enumerable.Range(0, 10000).Select(index => "word" + index));
        var expected = Baseline(text, 512, 64);
        var actual = TextChunker.Split(text, 512, 64);
        if (!actual.SequenceEqual(expected)) throw new InvalidOperationException("Benchmark implementations produce different chunks.");
        const int iterations = 200;
        Measure("Range-array reference", () => Baseline(text, 512, 64), iterations);
        Measure("Shared TextChunker", () => TextChunker.Split(text, 512, 64), iterations);
    }

/// <summary>Isolates the prior per-chunk range-array allocation using the same whitespace tokenization as the shared helper.</summary>
/// <param name="text">The source fixture.</param>
/// <param name="size">The window size.</param>
/// <param name="overlap">The shared words between windows.</param>
/// <returns>The original implementation's chunks.</returns>
static List<string> Baseline(string text, int size, int overlap)
{
    var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    var chunks = new List<string>();
    for (var start = 0; start < words.Length; start += size - overlap)
    {
        var end = Math.Min(start + size, words.Length);
        chunks.Add(string.Join(' ', words[start..end]));
        if (end == words.Length) break;
    }
    return chunks;
}

/// <summary>Measures warmed-up wall time and thread allocations without flaky pass/fail thresholds.</summary>
/// <param name="name">The implementation label.</param>
/// <param name="operation">The operation whose result must remain observable.</param>
/// <param name="iterations">The number of measured executions.</param>
static void Measure(string name, Func<IReadOnlyList<string>> operation, int iterations)
{
    for (var index = 0; index < 20; index++) GC.KeepAlive(operation());
    GC.Collect();
    GC.WaitForPendingFinalizers();
    var before = GC.GetAllocatedBytesForCurrentThread();
    var watch = Stopwatch.StartNew();
    for (var index = 0; index < iterations; index++) GC.KeepAlive(operation());
    watch.Stop();
    var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Console.WriteLine($"{name}: {watch.Elapsed.TotalMilliseconds / iterations:F3} ms/op; {allocated / iterations} allocated bytes/op; {iterations} iterations");
}
}
