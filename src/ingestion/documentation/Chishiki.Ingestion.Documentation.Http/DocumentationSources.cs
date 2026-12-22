// -----------------------------------------------------------------------------
// File:        DocumentationSources.cs
// Author:      Piergiorgio Vagnozzi
// Description: Catalogues approved official embedded documentation hosts.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Ingestion.Documentation.Abstractions;

namespace Chishiki.Ingestion.Documentation;

/// <summary>Provides discovery entry points and exact-host allowlists, not a complete document inventory.</summary>
public static class DocumentationSources
{
    /// <summary>Gets the official discovery entry point for a publisher.</summary>
    /// <param name="vendor">The publisher to look up.</param>
    /// <returns>The publisher documentation portal.</returns>
    public static Uri GetPortal(DocumentationVendor vendor) => new(vendor switch
    {
        DocumentationVendor.Espressif => "https://docs.espressif.com/projects/esp-idf/en/stable/esp32/index.html",
        DocumentationVendor.Nxp => "https://mcuxpresso.nxp.com/mcuxsdk/latest/index.html",
        DocumentationVendor.StMicroelectronics => "https://wiki.st.com/stm32mcu/wiki/Main_Page",
        DocumentationVendor.TexasInstruments => "https://dev.ti.com/tirex/explore/",
        DocumentationVendor.Microchip => "https://onlinedocs.microchip.com/",
        DocumentationVendor.Infineon => "https://documentation.infineon.com/",
        DocumentationVendor.Nordic => "https://docs.nordicsemi.com/",
        DocumentationVendor.SiliconLabs => "https://docs.silabs.com/",
        _ => throw new ArgumentOutOfRangeException(nameof(vendor))
    });

    /// <summary>Checks an address against an exact official-host allowlist.</summary>
    /// <param name="vendor">The publisher whose hosts are allowed.</param>
    /// <param name="uri">The document address.</param>
    /// <returns>Whether HTTPS, port, credentials and host satisfy the source policy.</returns>
    /// <remarks>Subdomains are not implicitly trusted. The hosting network must also enforce egress policy.</remarks>
    public static bool IsAllowed(DocumentationVendor vendor, Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps || uri.Port != 443
            || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0)
        {
            return false;
        }

        var hosts = vendor switch
        {
            DocumentationVendor.Espressif => new[] { "docs.espressif.com" },
            DocumentationVendor.Nxp => ["mcuxpresso.nxp.com", "www.nxp.com"],
            DocumentationVendor.StMicroelectronics => ["wiki.st.com", "www.st.com"],
            DocumentationVendor.TexasInstruments => ["dev.ti.com", "software-dl.ti.com", "www.ti.com"],
            DocumentationVendor.Microchip => ["onlinedocs.microchip.com", "ww1.microchip.com"],
            DocumentationVendor.Infineon => ["documentation.infineon.com", "www.infineon.com"],
            DocumentationVendor.Nordic => ["docs.nordicsemi.com", "developer.nordicsemi.com"],
            DocumentationVendor.SiliconLabs => ["docs.silabs.com"],
            _ => throw new ArgumentOutOfRangeException(nameof(vendor))
        };
        return hosts.Contains(uri.IdnHost, StringComparer.OrdinalIgnoreCase);
    }
}
