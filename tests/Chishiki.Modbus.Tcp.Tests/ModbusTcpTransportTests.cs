// -----------------------------------------------------------------------------
// File:        ModbusTcpTransportTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for ModbusTcpTransport, ModbusTcpFrame, and TcpModbusFactory.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Net;
using System.Net.Sockets;
using Chishiki.Modbus.Abstractions;
using Chishiki.Modbus.Common;
using Chishiki.Modbus.Protocol;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Modbus.Tcp.Tests;

/// <summary>Tests for TCP transport, MBAP framing, and the TCP Modbus factory.</summary>
[TestFixture]
public sealed class ModbusTcpTransportTests
{
    #region MBAP Frame Tests

    /// <summary>Verifies the expected behavior for the “Modbus Tcp Frame Build Produces Correct Header And Pdu” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Modbus Tcp Frame Parse Header Extracts Fields” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Modbus Tcp Frame Parse Header Throws On Wrong Protocol Id” scenario.</summary>
    [Test]
    public void ModbusTcpFrameParseHeaderThrowsOnWrongProtocolId()
    {
        var badHeader = new byte[] { 0x00, 0x01, 0x12, 0x34, 0x00, 0x06, 0x01 };

        Assert.That(
            () => ModbusTcpFrame.ParseHeader(badHeader, 0),
            Throws.TypeOf<ModbusException>().With.Message.Contains("0x1234"));
    }

    /// <summary>Verifies the expected behavior for the “Modbus Tcp Frame Parse Header Throws On Tx Id Mismatch” scenario.</summary>
    [Test]
    public void ModbusTcpFrameParseHeaderThrowsOnTxIdMismatch()
    {
        var pdu = new byte[] { 0x03, 0x00, 0x00, 0x00, 0x0A };
        var adu = ModbusTcpFrame.Build(0x0001, 0x01, pdu);

        Assert.That(
            () => ModbusTcpFrame.ParseHeader(adu.AsSpan(0, 7), 0x0002),
            Throws.TypeOf<ModbusException>());
    }

    /// <summary>Verifies the expected behavior for the “Modbus Tcp Frame Parse Header With Zero Expected Tx Id Skips Check” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “New Transport Is Not Connected” scenario.</summary>
    [Test]
    public void NewTransportIsNotConnected()
    {
        using var transport = new ModbusTcpTransport(new ModbusTcpOptions { Host = "localhost", Port = 50001 });

        Assert.That(transport.IsConnected, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Transport Mode Is Tcp” scenario.</summary>
    [Test]
    public void TransportModeIsTcp()
    {
        using var transport = new ModbusTcpTransport();

        Assert.That(transport.Mode, Is.EqualTo(ModbusTransportMode.Tcp));
    }

    /// <summary>Verifies the expected behavior for the “Connect Async Throws When Server Not Listening” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public Task ConnectAsyncThrowsWhenServerNotListening()
    {
        using var transport = new ModbusTcpTransport(
            new ModbusTcpOptions { Host = "127.0.0.1", Port = 59876, ConnectTimeout = TimeSpan.FromMilliseconds(300) });

        Assert.That(
            async () => await transport.ConnectAsync(),
            Throws.Exception);
        return Task.CompletedTask;
    }

    /// <summary>Verifies the expected behavior for the “Full Tcp Round Trip With Echo Server” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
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
            while (off < 7)
                off += await ns.ReadAsync(header.AsMemory(off, 7 - off), cts.Token);

            var (txId, unitId, pduLen) = ModbusTcpFrame.ParseHeader(header, 0);
            var reqPdu = new byte[pduLen];
            off = 0;
            while (off < pduLen)
                off += await ns.ReadAsync(reqPdu.AsMemory(off, pduLen - off), cts.Token);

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

    /// <summary>Verifies the expected behavior for the “Tcp Modbus Factory Create Tcp Master Returns Disconnected Master” scenario.</summary>
    [Test]
    public void TcpModbusFactoryCreateTcpMasterReturnsDisconnectedMaster()
    {
        var factory = new TcpModbusFactory(NullLoggerFactory.Instance);
        var opts = new ModbusTcpOptions { Host = "127.0.0.1", Port = 59875 };

        using var master = factory.CreateTcpMaster(opts);

        Assert.That(master.TransportMode, Is.EqualTo(ModbusTransportMode.Tcp));
        Assert.That(master.IsConnected, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Tcp Modbus Factory Create Default Data Store Returns Store” scenario.</summary>
    [Test]
    public void TcpModbusFactoryCreateDefaultDataStoreReturnsStore()
    {
        var factory = new TcpModbusFactory();

        var store = factory.CreateDefaultDataStore(128);

        Assert.That(store, Is.Not.Null);
        Assert.That(store.HoldingRegisters.Count, Is.EqualTo(128));
    }

    /// <summary>Verifies the expected behavior for the “Add Modbus Tcp Registers Factory” scenario.</summary>
    [Test]
    public void AddModbusTcpRegistersFactory()
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        _ = services.AddModbusTcp(new ModbusTcpOptions { Host = "localhost", Port = 502 });

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IModbusFactory>();

        Assert.That(factory, Is.InstanceOf<TcpModbusFactory>());
    }

    /// <summary>Verifies the expected behavior for the “Add Modbus Tcp Is Idempotent” scenario.</summary>
    [Test]
    public void AddModbusTcpIsIdempotent()
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        _ = services.AddModbusTcp();
        _ = services.AddModbusTcp();

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<IModbusFactory>().ToList();

        // TryAddSingleton + Replace ensure exactly 1 registration
        Assert.That(factories, Has.Count.EqualTo(1));
    }

    #endregion

    #region Data Store Tests

    /// <summary>Verifies the expected behavior for the “Data Collection Get And Set Values Round Trip” scenario.</summary>
    [Test]
    public void DataCollectionGetAndSetValuesRoundTrip()
    {
        var col = new ModbusDataCollection<ushort>(100);
        col.SetValues(10, [0x0001, 0x0002, 0x0003]);

        var result = col.GetValues(10, 3);

        Assert.That(result, Is.EqualTo(new ushort[] { 0x0001, 0x0002, 0x0003 }));
    }

    /// <summary>Verifies the expected behavior for the “Data Collection Indexer Round Trip” scenario.</summary>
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

    /// <summary>Verifies the expected behavior for the “Data Collection Throws For Out Of Range Read” scenario.</summary>
    [Test]
    public void DataCollectionThrowsForOutOfRangeRead()
    {
        var col = new ModbusDataCollection<ushort>(10);

        Assert.That(
            () => col.GetValues(8, 5),  // 8 + 5 = 13 > 10
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>Verifies large writes cannot bypass range validation through integer narrowing.</summary>
    [Test]
    public void DataCollectionSetValues_ExcessiveLength_ThrowsWithoutChangingData()
    {
        var collection = new ModbusDataCollection<ushort>(10);
        collection[0] = 7;

        Assert.That(() => collection.SetValues(0, new ushort[65536]),
            Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(collection[0], Is.EqualTo(7));
    }

    /// <summary>Verifies invalid multi-write ranges do not partially modify the data store.</summary>
    /// <param name="coils">Whether to exercise coil writes rather than register writes.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Slave_MultipleWriteOutsideStore_ReturnsErrorWithoutPartialWrite(bool coils)
    {
        var store = new ModbusSlaveDataStore(2);
        byte[] request = coils
            ? [0x0F, 0, 1, 0, 2, 1, 0x03]
            : [0x10, 0, 1, 0, 2, 4, 0, 3, 0, 4];

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { (byte)(request[0] | 0x80), 0x02 }));
        Assert.That(store.Coils[1], Is.False);
        Assert.That(store.HoldingRegisters[1], Is.Zero);
    }

    /// <summary>Verifies truncated multiple writes are rejected before changing registers.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Slave_TruncatedMultipleRegisterWrite_ReturnsErrorWithoutPartialWrite()
    {
        var store = new ModbusSlaveDataStore(2);
        byte[] request = [0x10, 0, 0, 0, 2, 4, 0, 3, 0];

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { 0x90, 0x03 }));
        Assert.That(store.HoldingRegisters[0], Is.Zero);
    }

    /// <summary>Verifies invalid quantities and payload lengths are rejected before any write.</summary>
    /// <param name="coils">Whether to exercise coil writes rather than register writes.</param>
    /// <param name="invalidField">The invalid request condition to exercise.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(true, 0)]
    [TestCase(false, 0)]
    [TestCase(true, 1)]
    [TestCase(false, 1)]
    [TestCase(true, 2)]
    [TestCase(false, 2)]
    [TestCase(true, 3)]
    [TestCase(false, 3)]
    public async Task Slave_InvalidMultipleWrite_ReturnsErrorWithoutChangingStore(bool coils, int invalidField)
    {
        var store = new ModbusSlaveDataStore(2);
        store.Coils[0] = true;
        store.HoldingRegisters[0] = 9;
        byte[] request = coils
            ? [0x0F, 0, 0, 0, 1, 1, 0]
            : [0x10, 0, 0, 0, 1, 2, 0, 0];

        switch (invalidField)
        {
            case 0:
                request[4] = 0;
                request[5] = 0;
                Array.Resize(ref request, 6);
                break;
            case 1:
                request[3] = coils ? (byte)0x07 : (byte)0;
                request[4] = coils ? (byte)0xB1 : (byte)124;
                request[5] = coils ? (byte)247 : (byte)248;
                Array.Resize(ref request, 6 + request[5]);
                break;
            case 2:
                request[5] = 0;
                break;
            case 3:
                request = [.. request, 0];
                break;
        }

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { (byte)(request[0] | 0x80), 0x03 }));
        Assert.That(store.Coils[0], Is.True);
        Assert.That(store.HoldingRegisters[0], Is.EqualTo(9));
    }

    /// <summary>Verifies valid multi-register requests still update the data store.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Slave_ValidMultipleRegisterWrite_UpdatesAllValues()
    {
        var store = new ModbusSlaveDataStore(2);
        byte[] request = [0x10, 0, 0, 0, 2, 4, 0, 3, 0, 4];

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { 0x10, 0, 0, 0, 2 }));
        Assert.That(store.HoldingRegisters.GetValues(0, 2), Is.EqualTo(new ushort[] { 3, 4 }));
    }

    /// <summary>Verifies valid multi-coil requests preserve the documented least-significant-bit ordering.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task Slave_ValidMultipleCoilWrite_UpdatesAllValues()
    {
        var store = new ModbusSlaveDataStore(3);
        byte[] request = [0x0F, 0, 0, 0, 3, 1, 0x05];
        bool[] expected = [true, false, true];

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { 0x0F, 0, 0, 0, 3 }));
        Assert.That(store.Coils.GetValues(0, 3), Is.EqualTo(expected));
    }

    /// <summary>Verifies unsupported coil encodings never change the addressed coil.</summary>
    /// <param name="high">The high byte of the requested coil value.</param>
    /// <param name="low">The low byte of the requested coil value.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(0x00, 0x01)]
    [TestCase(0xFF, 0x01)]
    [TestCase(0x01, 0x00)]
    public async Task Slave_InvalidSingleCoilValue_ReturnsErrorWithoutWriting(byte high, byte low)
    {
        var store = new ModbusSlaveDataStore(1);
        store.Coils[0] = true;
        byte[] request = [0x05, 0, 0, high, low];

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { 0x85, 0x03 }));
        Assert.That(store.Coils[0], Is.True);
    }

    /// <summary>Verifies both supported single-coil encodings update the coil and echo the request.</summary>
    /// <param name="value">The value to write.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Slave_ValidSingleCoilValue_WritesAndEchoes(bool value)
    {
        var store = new ModbusSlaveDataStore(1);
        store.Coils[0] = !value;
        var request = ModbusPduEncoder.WriteSingleCoil(0, value);

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(request));
        Assert.That(store.Coils[0], Is.EqualTo(value));
    }

    /// <summary>Verifies malformed single writes do not update a coil or register.</summary>
    /// <param name="function">The write function code.</param>
    /// <param name="length">The malformed request length.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(0x05, 4)]
    [TestCase(0x05, 6)]
    [TestCase(0x06, 4)]
    [TestCase(0x06, 6)]
    public async Task Slave_InvalidSingleWriteLength_ReturnsErrorWithoutWriting(byte function, int length)
    {
        var store = new ModbusSlaveDataStore(1);
        store.Coils[0] = true;
        store.HoldingRegisters[0] = 9;
        var request = new byte[length];
        request[0] = function;

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { (byte)(function | 0x80), 0x03 }));
        Assert.That(store.Coils[0], Is.True);
        Assert.That(store.HoldingRegisters[0], Is.EqualTo(9));
    }

    /// <summary>Verifies invalid read quantities are rejected before accessing the data store.</summary>
    /// <param name="function">The read function code.</param>
    /// <param name="quantity">The invalid number of requested values.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [TestCase(0x01, 0)]
    [TestCase(0x02, 2001)]
    [TestCase(0x03, 0)]
    [TestCase(0x04, 126)]
    public async Task Slave_InvalidReadQuantity_ReturnsIllegalDataValue(byte function, int quantity)
    {
        var store = new ModbusSlaveDataStore(1);
        byte[] request = [function, 0, 0, (byte)(quantity >> 8), (byte)quantity];

        var response = await ProcessSlaveRequestAsync(store, request);

        Assert.That(response, Is.EqualTo(new byte[] { (byte)(function | 0x80), 0x03 }));
    }

    /// <summary>Verifies reads accept the maximum quantity for bit and register functions.</summary>
    /// <param name="function">The read function code.</param>
    /// <param name="quantity">The maximum number of requested values.</param>
    [TestCase(0x01, 2000)]
    [TestCase(0x03, 125)]
    public void Slave_MaximumReadQuantity_ReturnsAllValues(byte function, int quantity)
    {
        var store = new ModbusSlaveDataStore((ushort)quantity);
        byte[] request = [function, 0, 0, (byte)(quantity >> 8), (byte)quantity];

        var response = ModbusSlave.ProcessRequest(request, store);

        Assert.That(response.Length, Is.EqualTo(252));
        Assert.That(response[0], Is.EqualTo(function));
        Assert.That(response[1], Is.EqualTo(250));
    }

    /// <summary>Verifies reads with a malformed PDU length return an illegal-data-value response.</summary>
    /// <param name="function">The read function code.</param>
    /// <param name="length">The malformed request length.</param>
    [TestCase(0x01, 4)]
    [TestCase(0x01, 6)]
    [TestCase(0x03, 4)]
    [TestCase(0x03, 6)]
    public void Slave_InvalidReadLength_ReturnsIllegalDataValue(byte function, int length)
    {
        var store = new ModbusSlaveDataStore(1);
        var request = new byte[length];
        request[0] = function;

        var response = ModbusSlave.ProcessRequest(request, store);

        Assert.That(response, Is.EqualTo(new byte[] { (byte)(function | 0x80), 0x03 }));
    }

    /// <summary>Verifies TCP requests share validation and preserve their transaction identifiers.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task TcpSlaveNetwork_MultipleRequests_ValidatesAndPreservesTransactions()
    {
        var reservation = new TcpListener(IPAddress.Loopback, 0);
        reservation.Start();
        var port = ((IPEndPoint)reservation.LocalEndpoint).Port;
        reservation.Stop();

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var network = new TcpModbusSlaveNetwork(new ModbusTcpOptions { Port = port });
        var store = new ModbusSlaveDataStore(2);
        network.AddSlave(1, store);
        var listening = network.ListenAsync(cancellation.Token);

        try
        {
            using var transport = new ModbusTcpTransport(new ModbusTcpOptions { Host = "127.0.0.1", Port = port });
            byte[] valid = [0x05, 0, 0, 0xFF, 0];
            byte[] invalidCoil = [0x05, 0, 0, 0, 1];
            byte[] outsideRange = [0x10, 0, 1, 0, 2, 4, 0, 3, 0, 4];

            var first = await transport.SendAsync(1, valid, cancellation.Token);
            var second = await transport.SendAsync(1, invalidCoil, cancellation.Token);
            var third = await transport.SendAsync(1, outsideRange, cancellation.Token);

            Assert.That(first, Is.EqualTo(valid));
            Assert.That(second, Is.EqualTo(new byte[] { 0x85, 0x03 }));
            Assert.That(third, Is.EqualTo(new byte[] { 0x90, 0x02 }));
            Assert.That(store.Coils[0], Is.True);
            Assert.That(store.HoldingRegisters[1], Is.Zero);
        }
        finally
        {
            cancellation.Cancel();
            await listening;
        }
    }

    /// <summary>Processes one request through a slave with a simulated transport.</summary>
    private static async Task<byte[]> ProcessSlaveRequestAsync(ModbusSlaveDataStore store, byte[] request)
    {
        var transport = Substitute.For<IModbusTransport>();
        _ = transport.IsConnected.Returns(true);
        _ = transport.ReceiveRequestAsync(Arg.Any<CancellationToken>()).Returns(((byte)1, request));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        byte[]? response = null;
        _ = transport.SendResponseAsync(Arg.Any<byte>(), Arg.Any<ReadOnlyMemory<byte>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                response = call.ArgAt<ReadOnlyMemory<byte>>(1).ToArray();
                cancellation.Cancel();
                return Task.CompletedTask;
            });
        using var slave = new ModbusSlave(1, transport, store);

        await slave.ListenAsync(cancellation.Token);

        return response ?? throw new AssertionException("The slave did not send a response.");
    }

    #endregion
}
