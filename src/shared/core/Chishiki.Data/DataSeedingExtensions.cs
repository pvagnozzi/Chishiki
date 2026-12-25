// -----------------------------------------------------------------------------
// File:        DataSeedingExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Extension methods for CSV-based data seeding operations.
// Created:     2024-04-15
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------
using CsvHelper;

namespace Chishiki.Data;

/// <summary>Provides extension methods for CSV-based data seeding operations.</summary>
public static class DataSeedingExtensions
{
    /// <summary>Imports records from a CSV-formatted text reader.</summary>
    /// <param name="reader">The reader containing CSV data.</param>
    /// <param name="delimiter">The single ASCII character used to separate fields.</param>
    /// <typeparam name="T">A partial record type marked with <see cref="CsvRecordAttribute"/>.</typeparam>
    /// <returns>The records parsed from the CSV data.</returns>
    // ReSharper disable once MemberCanBePrivate.Global
    public static IList<T> ImportFromCsv<T>(this TextReader reader, string delimiter = ";")
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentException.ThrowIfNullOrEmpty(delimiter);
        if (delimiter.Length != 1 || !char.IsAscii(delimiter[0]))
        {
            throw new ArgumentException("The delimiter must be a single ASCII character.", nameof(delimiter));
        }

        var options = new CsvReaderOptions
        {
            HasHeader = true,
            Separator = delimiter[0],
        };
        using var csv = CsvReader.Create(reader, options);
        var records = csv.GetRecords<T>();
        return [.. records];
    }

    /// <summary>Imports records from a CSV-formatted string.</summary>
    /// <param name="csvContent">CSV content as a string.</param>
    /// <param name="delimiter">Field delimiter. Default is semicolon.</param>
    /// <typeparam name="T">A partial record type marked with <see cref="CsvRecordAttribute"/>.</typeparam>
    /// <returns>A list of deserialized records parsed from the CSV content.</returns>
    public static IList<T> ImportFromCsv<T>(this string csvContent, string delimiter = ";")
    {
        using var reader = new StringReader(csvContent);
        return reader.ImportFromCsv<T>(delimiter);
    }
}


