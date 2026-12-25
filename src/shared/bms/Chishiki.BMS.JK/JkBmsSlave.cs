// -----------------------------------------------------------------------------
// File:        JkBmsSlave.cs
// Author:      Piergiorgio Vagnozzi
// Description: JK BMS slave — responds to a master using the JK protocol.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Chishiki.BMS.Protocol;
using Microsoft.Extensions.Logging;

namespace Chishiki.BMS.JK;

/// <summary>JK BMS slave — responds to a master using the JK protocol.</summary>
public sealed class JkBmsSlave : BmsSlave
{
    /// <summary>Initialises a new <see cref="JkBmsSlave"/>.</summary>
    /// <param name="transport">The protocol transport.</param>
    /// <param name="initialData">Initial BMS data to expose. Defaults to an empty snapshot.</param>
    /// <param name="logger">Optional logger.</param>
    public JkBmsSlave(IBmsTransport transport, BmsSnapshot? initialData = null, ILogger<JkBmsSlave>? logger = null)
        : base(transport, initialData, logger) { }

    /// <inheritdoc/>
    protected override async Task ProcessOneRequestAsync(CancellationToken cancellationToken)
    {
        var requestFrame = await ReceiveRequestAsync(cancellationToken).ConfigureAwait(false);
        if (requestFrame.Length < JkProtocol.HeaderSize)
            return;
        if (requestFrame[0] != JkProtocol.Header1 || requestFrame[1] != JkProtocol.Header2)
            return;

        var command = requestFrame[8];
        byte[] responseData;
        try
        { responseData = BuildResponsePayload(command); }
        catch { responseData = []; }

        if (responseData.Length == 0)
            return;

        var responseFrame = JkProtocol.BuildRequest(command, responseData, source: JkProtocol.SourceRs485);
        await SendResponseAsync(responseFrame, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Performs the build response payload operation using the supplied arguments.</summary>
    /// <param name="command">The command argument.</param>
    /// <returns>The operation result as byte[].</returns>
    private byte[] BuildResponsePayload(byte command)
    {
        var d = Data;
        if (command == JkProtocol.CmdGetBmsInfo)
        {
            var cells = d.CellVoltagesV;
            var payload = new List<byte> { (byte)cells.Count };
            foreach (var v in cells)
            { var mv = (ushort)(v * 1000); payload.Add((byte)(mv >> 8)); payload.Add((byte)(mv & 0xFF)); }
            var packMv = (uint)(d.PackVoltageV * 1000);
            payload.AddRange([(byte)(packMv >> 24), (byte)(packMv >> 16), (byte)(packMv >> 8), (byte)(packMv & 0xFF)]);
            var currRaw = (int)(d.PackCurrentA * 100);
            payload.AddRange([(byte)(currRaw >> 24), (byte)(currRaw >> 16), (byte)(currRaw >> 8), (byte)(currRaw & 0xFF)]);
            payload.Add((byte)(d.StateOfCharge * 100));
            return [.. payload];
        }
        return [];
    }
}
