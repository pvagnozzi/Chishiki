// -----------------------------------------------------------------------------
// File:        TcpModbusSlaveNetwork.cs
// Author:      Piergiorgio Vagnozzi
// Description: Multi-client Modbus TCP slave network that listens for connections.
// Created:     2026-07-14
// Modified:    2026-12-19
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Common;
using Microsoft.Extensions.Logging;

namespace Chishiki.Modbus.Tcp;

/// <summary>
/// Modbus TCP slave network that listens on a TCP endpoint and dispatches incoming
/// connections to registered <see cref="IModbusSlave"/> instances.
/// Each accepted connection runs its own slave loop on a dedicated <see cref="Task"/>.
/// </summary>
public sealed class TcpModbusSlaveNetwork : Disposable
{
    #region Fields

    /// <summary>The registered data stores indexed by unit identifier.</summary>
    private readonly Dictionary<byte, IModbusSlaveDataStore> _stores = [];
    /// <summary>The TCP listener options.</summary>
    private readonly ModbusTcpOptions _options;
    /// <summary>The logger used for network events.</summary>
    private readonly ILogger _logger;
    /// <summary>The active TCP listener, if started.</summary>
    private TcpListener? _listener;

    #endregion

    #region Constructor

    /// <summary>Initialises a new <see cref="TcpModbusSlaveNetwork"/>.</summary>
    /// <param name="options">TCP listener options. The <see cref="ModbusTcpOptions.Port"/> is used.</param>
    /// <param name="loggerFactory">Optional logger factory.</param>
    public TcpModbusSlaveNetwork(
        ModbusTcpOptions? options = null,
        ILoggerFactory? loggerFactory = null)
    {
        _options = options ?? new ModbusTcpOptions();
        _logger = loggerFactory?.CreateLogger<TcpModbusSlaveNetwork>() ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<TcpModbusSlaveNetwork>.Instance;
    }

    #endregion

    #region Public API

    /// <summary>Registers a slave with the given unit ID and data store.</summary>
    /// <param name="unitId">Slave unit identifier (1–247).</param>
    /// <param name="dataStore">
    /// Optional data store. A default store is created automatically when <c>null</c>.
    /// </param>
    public void AddSlave(byte unitId, IModbusSlaveDataStore? dataStore = null)
    {
        _stores[unitId] = dataStore ?? new ModbusSlaveDataStore();
    }

    /// <summary>
    /// Starts listening for TCP connections and processes incoming Modbus requests
    /// until <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <param name="cancellationToken">Token to signal the network to stop.</param>
    public async Task ListenAsync(CancellationToken cancellationToken = default)
    {
        _listener = new TcpListener(IPAddress.Any, _options.Port);
        _listener.Start();

        TcpModbusSlaveNetworkLogging.LogListening(_logger, _options.Port);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                TcpModbusSlaveNetworkLogging.LogClientConnected(_logger, client.Client.RemoteEndPoint);
                _ = Task.Run(() => HandleClientAsync(client, cancellationToken), cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        finally
        {
            _listener.Stop();
        }
    }

    #endregion

    #region Dispose

    /// <inheritdoc/>
    protected override void DisposeManaged()
    {
        _listener?.Stop();
    }

    #endregion

    #region Private Helpers

    /// <summary>Processes requests from one TCP client until it disconnects or cancellation is requested.</summary>
    /// <param name="client">The accepted client connection.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using var transport = new ModbusTcpTransport(client, _options);

        try
        {
            while (!cancellationToken.IsCancellationRequested && client.Connected)
            {
                var (unitId, requestPdu) = await transport
                    .ReceiveRequestAsync(cancellationToken)
                    .ConfigureAwait(false);

                if (!_stores.TryGetValue(unitId, out var store))
                {
                    if (unitId != 0)
                    {
                        TcpModbusSlaveNetworkLogging.LogUnknownUnit(_logger, unitId);
                    }
                    continue;
                }

                var responsePdu = ModbusSlave.ProcessRequest(requestPdu, store);
                await transport.SendResponseAsync(unitId, responsePdu.AsMemory(), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            TcpModbusSlaveNetworkLogging.LogClientError(_logger, ex);
        }
        finally
        {
            client.Dispose();
        }
    }

    #endregion
}
