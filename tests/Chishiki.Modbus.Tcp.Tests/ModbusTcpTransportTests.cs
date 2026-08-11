// -----------------------------------------------------------------------------
// File:        ModbusTcpTransportTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for ModbusTcpTransport, ModbusTcpFrame, and TcpModbusFactory.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Common;
using Chishiki.Modbus.Protocol;
using Chishiki.Modbus.Tcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Chishiki.Modbus.Tcp.Tests;

/// <summary>Tests for TCP transport, MBAP framing, and the TCP Modbus factory.</summary>
[TestFixture]
public sealed class ModbusTcpTransportTests
{
    #region MBAP Frame Tests

    [Test]
    public void ModbusTcpFrameBuildProducesCorrectHeaderAndPdu()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var adu = ModbusTcpFrame.Build(transactionId: 0x0001, unitId: 0x01, pdu: pdu);

        Assert.Multiple(() =>
        {
            Assert.That(adu.Length, Is.EqualTo(ModbusTcpFrame.HeaderSize + pdu.Length));
            Assert.That(adu[0], Is.EqualTo(0x00));  // txn ID hi
            Assert.That(adu[1], Is.EqualTo(0x01));  // txn ID lo
            Assert.That(adu[2], Is.EqualTo(0x00));  // protocol hi
            Assert.That(adu[3], Is.EqualTo(0x00));  // protocol lo
            Assert.That(adu[4], Is.EqualTo(0x00));  // length hi
            Assert.That(adu[5], Is.EqualTo(0x06));  // length lo = unitId(1) + pdu(5) = 6
            Assert.That(adu[6], Is.EqualTo(0x01));  // unit ID
            Assert.That(adu[7..], Is.EqualTo(pdu)); // PDU
        });
    }

    [Test]
    public void ModbusTcpFrameParseHeaderExtractsFields()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var adu = ModbusTcpFrame.Build(0x1234, 0x05, pdu);

        var (txId, unitId, pduLen) = ModbusTcpFrame.ParseHeader(adu.AsSpan(0, 7), 0x1234);

        Assert.Multiple(() =>
        {
            Assert.That(txId, Is.EqualTo((ushort)0x1234));
            Assert.That(unitId, Is.EqualTo((byte)0x05));
            Assert.That(pduLen, Is.EqualTo((ushort)pdu.Length));
        });
    }

    [Test]
    public void ModbusTcpFrameParseHeaderThrowsOnWrongProtocolId()
    {
        var badHeader = new byte[] { 0x00, 0x01, 0x12, 0x34, 0x00, 0x06, 0x01 };

        Assert.That(
            () => ModbusTcpFrame.ParseHeader(badHeader, 0),
            Throws.TypeOf<ModbusException>().With.Message.Contains("0x1234"));
    }

    [Test]
    public void ModbusTcpFrameParseHeaderThrowsOnTxIdMismatch()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var adu = ModbusTcpFrame.Build(0x0001, 0x01, pdu);

        Assert.That(
            () => ModbusTcpFrame.ParseHeader(adu.AsSpan(0, 7), 0x0002),
            Throws.TypeOf<ModbusException>());
    }

    [Test]
    public void ModbusTcpFrameParseHeaderWithZeroExpectedTxIdSkipsCheck()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var adu = ModbusTcpFrame.Build(0xABCD, 0x01, pdu);

        Assert.That(
            () => ModbusTcpFrame.ParseHeader(adu.AsSpan(0, 7), 0),
            Throws.Nothing);
    }

    #endregion

    #region TCP Transport Connection Tests

    [Test]
    public void NewTransportIsNotConnected()
    {
        using var transport = new ModbusTcpTransport(new ModbusTcpOptions { Host = "localhost", Port = 50001 });

        Assert.That(transport.IsConnected, Is.False);
    }

    [Test]
    public void TransportModeIsTcp()
    {
        using var transport = new ModbusTcpTransport();

        Assert.That(transport.Mode, Is.EqualTo(ModbusTransportMode.Tcp));
    }

    [Test]
    public async Task ConnectAsyncThrowsWhenServerNotListening()
    {
        using var transport = new ModbusTcpTransport(
            new ModbusTcpOptions { Host = "127.0.0.1", Port = 59876, ConnectTimeout = TimeSpan.FromMilliseconds(300) });

        Assert.That(
            async () => await transport.ConnectAsync(),
            Throws.Exception);
    }

    [Test]
    public async Task FullTcpRoundTripWithEchoServer()
    {
        // Spin up a minimal echo-style Modbus TCP slave.
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        // Server task: accept one connection, read one MBAP frame, respond.
        var serverTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync(cts.Token);
            var ns = client.GetStream();
            var header = new byte[7];
            var off = 0;
            while (off < 7) off += await ns.ReadAsync(header.AsMemory(off, 7 - off), cts.Token);

            var (txId, unitId, pduLen) = ModbusTcpFrame.ParseHeader(header, 0);
            var reqPdu = new byte[pduLen];
            off = 0;
            while (off < pduLen) off += await ns.ReadAsync(reqPdu.AsMemory(off, pduLen - off), cts.Token);

            // Build a minimal FC03 response: FC=0x03, byteCount=2, one register=0x0042
            var respPdu = new byte[] { 0x03, 0x02, 0x00, 0x42 };
            var respAdu = ModbusTcpFrame.Build(txId, unitId, respPdu);
            await ns.WriteAsync(respAdu.AsMemory(), cts.Token);
            listener.Stop();
        }, cts.Token);

        // Client: connect and read one register.
        using var transport = new ModbusTcpTransport(
            new ModbusTcpOptions { Host = "127.0.0.1", Port = port });
        await transport.ConnectAsync(cts.Token);

        var pdu = ModbusPduEncoder.ReadHoldingRegisters(0, 1);
        var responsePdu = await transport.SendAsync(0x01, pdu.AsMemory(), cts.Token);

        await serverTask;

        var registers = ModbusPduDecoder.ParseReadRegisters(responsePdu, 0x01, 1);
        Assert.That(registers[0], Is.EqualTo((ushort)0x0042));
    }

    #endregion

    #region Factory Tests

    [Test]
    public void TcpModbusFactoryCreateTcpMasterReturnsDisconnectedMaster()
    {
        var factory = new TcpModbusFactory(NullLoggerFactory.Instance);
        var opts = new ModbusTcpOptions { Host = "127.0.0.1", Port = 59875 };

        using var master = factory.CreateTcpMaster(opts);

        Assert.That(master.TransportMode, Is.EqualTo(ModbusTransportMode.Tcp));
        Assert.That(master.IsConnected, Is.False);
    }

    [Test]
    public void TcpModbusFactoryCreateDefaultDataStoreReturnsStore()
    {
        var factory = new TcpModbusFactory();

        var store = factory.CreateDefaultDataStore(128);

        Assert.That(store, Is.Not.Null);
        Assert.That(store.HoldingRegisters.Count, Is.EqualTo(128));
    }

    [Test]
    public void AddModbusTcpRegistersFactory()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddModbusTcp(new ModbusTcpOptions { Host = "localhost", Port = 502 });

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IModbusFactory>();

        Assert.That(factory, Is.InstanceOf<TcpModbusFactory>());
    }

    [Test]
    public void AddModbusTcpIsIdempotent()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddModbusTcp();
        services.AddModbusTcp();

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<IModbusFactory>().ToList();

        // TryAddSingleton + Replace ensure exactly 1 registration
        Assert.That(factories, Has.Count.EqualTo(1));
    }

    #endregion

    #region Data Store Tests

    [Test]
    public void DataCollectionGetAndSetValuesRoundTrip()
    {
        var col = new ModbusDataCollection<ushort>(100);
        col.SetValues(10, [0x0001, 0x0002, 0x0003]);

        var result = col.GetValues(10, 3);

        Assert.That(result, Is.EqualTo(new ushort[] { 0x0001, 0x0002, 0x0003 }));
    }

    [Test]
    public void DataCollectionIndexerRoundTrip()
    {
        var col = new ModbusDataCollection<bool>(50);
        col[5] = true;
        col[10] = false;

        Assert.Multiple(() =>
        {
            Assert.That(col[5], Is.True);
            Assert.That(col[10], Is.False);
        });
    }

    [Test]
    public void DataCollectionThrowsForOutOfRangeRead()
    {
        var col = new ModbusDataCollection<ushort>(10);

        Assert.That(
            () => col.GetValues(8, 5),  // 8 + 5 = 13 > 10
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    #endregion
}
