// -----------------------------------------------------------------------------
// File:        BmsSerialTransportTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for BMS serial response timeouts and cancellation.
// Created:     2026-11-22
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Chishiki.BMS.Protocol;
using Chishiki.Serial.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.BMS.Daly.Tests;

/// <summary>Tests the shared BMS serial transport.</summary>
[TestFixture]
public sealed class BmsSerialTransportTests
{
    /// <summary>Verifies that inter-frame silence completes a response.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ExchangeAsync_InterFrameSilence_ReturnsReceivedBytes()
    {
        var serial = Substitute.For<ISerialConnection>();
        var reads = 0;
        _ = serial.ReadAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (++reads != 1)
                {
                    return WaitForCancellationAsync(call.ArgAt<CancellationToken>(3));
                }

                call.ArgAt<byte[]>(0)[0] = 0xA5;
                return Task.FromResult(1);
            });
        using var transport = new BmsSerialTransport(BmsProtocol.Daly, serial, new BmsOptions
        {
            ResponseTimeout = TimeSpan.FromSeconds(2),
            InterFrameDelay = TimeSpan.FromMilliseconds(50),
        });

        var response = await transport.ExchangeAsync([1]);

        Assert.That(response, Is.EqualTo(new byte[] { 0xA5 }));
    }

    /// <summary>Verifies that a response timeout is reported as a communication failure.</summary>
    [Test]
    public void ExchangeAsync_NoResponse_ThrowsBmsException()
    {
        var serial = Substitute.For<ISerialConnection>();
        _ = serial.ReadAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitForCancellationAsync(call.ArgAt<CancellationToken>(3)));
        using var transport = new BmsSerialTransport(
            BmsProtocol.Daly, serial, new BmsOptions { ResponseTimeout = TimeSpan.FromMilliseconds(50) });

        Assert.That(async () => await transport.ExchangeAsync([1]), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that the response deadline also applies after the first byte.</summary>
    [Test]
    public void ExchangeAsync_IncompleteResponse_ThrowsBmsExceptionAtDeadline()
    {
        var serial = Substitute.For<ISerialConnection>();
        var reads = 0;
        _ = serial.ReadAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => ++reads == 1
                ? Task.FromResult(1)
                : WaitForCancellationAsync(call.ArgAt<CancellationToken>(3)));
        using var transport = new BmsSerialTransport(BmsProtocol.Daly, serial, new BmsOptions
        {
            ResponseTimeout = TimeSpan.FromMilliseconds(50),
            InterFrameDelay = TimeSpan.FromSeconds(1),
        });

        Assert.That(async () => await transport.ExchangeAsync([1]), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that caller cancellation remains distinguishable from a timeout.</summary>
    [Test]
    public void ExchangeAsync_CallerCancels_PropagatesCancellation()
    {
        var serial = Substitute.For<ISerialConnection>();
        _ = serial.ReadAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitForCancellationAsync(call.ArgAt<CancellationToken>(3)));
        using var transport = new BmsSerialTransport(BmsProtocol.Daly, serial);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        Assert.That(
            async () => await transport.ExchangeAsync([1], cancellation.Token),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>Verifies that a response filling the buffer is not returned as a complete frame.</summary>
    [Test]
    public void ExchangeAsync_ResponseFillsBuffer_ThrowsBmsException()
    {
        var serial = Substitute.For<ISerialConnection>();
        _ = serial.ReadAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(call.ArgAt<int>(2)));
        using var transport = new BmsSerialTransport(BmsProtocol.Daly, serial);

        Assert.That(async () => await transport.ExchangeAsync([1]), Throws.TypeOf<BmsException>());
    }

    /// <summary>Verifies that a master can retry after a serial response timeout.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadTemperaturesAsync_FirstResponseTimesOut_Retries()
    {
        var serial = Substitute.For<ISerialConnection>();
        byte[] status = [0xA5, 0x01, 0x94, 0x08, 0x01, 0x01, 0, 0, 0, 0, 0, 0, 0];
        status[^1] = BmsChecksum.Daly(status.AsSpan(0, status.Length - 1));
        byte[] response = [0xA5, 0x01, DalyProtocol.CmdReadTemperatures, 0x08, 0, 0x41, 0, 0, 0, 0, 0, 0, 0];
        response[^1] = BmsChecksum.Daly(response.AsSpan(0, response.Length - 1));
        var reads = 0;
        _ = serial.ReadAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                reads++;
                if (reads == 1)
                {
                    return WaitForCancellationAsync(call.ArgAt<CancellationToken>(3));
                }

                if (reads is 2 or 5)
                {
                    call.ArgAt<byte[]>(0)[0] = status[0];
                    return Task.FromResult(1);
                }

                if (reads is 3 or 6)
                {
                    var frame = reads == 3 ? status : response;
                    frame.AsSpan(1).CopyTo(call.ArgAt<byte[]>(0).AsSpan(call.ArgAt<int>(1)));
                    return Task.FromResult(frame.Length - 1);
                }

                return Task.FromResult(0);
            });
        var options = new BmsOptions
        {
            ResponseTimeout = TimeSpan.FromMilliseconds(50),
            RetryDelay = TimeSpan.Zero,
            Retries = 1,
        };
        using var master = new DalyBmsMaster(new BmsSerialTransport(BmsProtocol.Daly, serial, options), options);

        var temperatures = await master.ReadTemperaturesAsync();

        Assert.That(temperatures, Has.Count.EqualTo(1));
        Assert.That(temperatures[0], Is.EqualTo(25f));
        await serial.Received(3).WriteAsync(
            Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies retry exhaustion propagates the final transport exception unchanged.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ReadAlarmsAsync_RetriesExhausted_PreservesFinalException()
    {
        var transport = Substitute.For<IBmsTransport>();
        var failure = new IOException("Transport unavailable.");
        _ = transport.ExchangeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(_ => ThrowTransportFailure(failure));
        using var master = new DalyBmsMaster(transport, new BmsOptions
        {
            Retries = 1,
            RetryDelay = TimeSpan.Zero,
        });

        var exception = await Assert.ThrowsAsync<IOException>(async () => await master.ReadAlarmsAsync());

        Assert.That(exception, Is.SameAs(failure));
        Assert.That(exception!.StackTrace, Does.Contain(nameof(ThrowTransportFailure)));
        Assert.That(
            transport.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IBmsTransport.ExchangeAsync)),
            Is.EqualTo(2));
    }

    /// <summary>Verifies that slave mode receives buffered requests and sends without reading again.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ListenAsync_RequestReceived_SendsResponseWithoutDiscardingInput()
    {
        var serial = Substitute.For<ISerialConnection>();
        _ = serial.IsOpen.Returns(true);
        using var cancellation = new CancellationTokenSource();
        var request = DalyProtocol.BuildRequest(DalyProtocol.CmdReadStatusInfo);
        var reads = 0;
        _ = serial.ReadAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                reads++;
                if (reads == 1)
                {
                    call.ArgAt<byte[]>(0)[0] = request[0];
                    return Task.FromResult(1);
                }

                if (reads == 2)
                {
                    request.AsSpan(1).CopyTo(call.ArgAt<byte[]>(0).AsSpan(call.ArgAt<int>(1)));
                    return Task.FromResult(request.Length - 1);
                }

                return Task.FromResult(0);
            });
        _ = serial.WriteAsync(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                cancellation.Cancel();
                return Task.CompletedTask;
            });
        using var slave = new DalyBmsSlave(new BmsSerialTransport(BmsProtocol.Daly, serial));

        await slave.ListenAsync(cancellation.Token);

        serial.DidNotReceive().DiscardInBuffer();
        await serial.Received(1).WriteAsync(
            Arg.Is<byte[]>(bytes => BmsChecksum.VerifyDaly(bytes)),
            Arg.Is(0), Arg.Any<int>(), Arg.Any<CancellationToken>());
        Assert.That(reads, Is.EqualTo(3));
    }

    /// <summary>Verifies that unsupported slave transports fail before listening.</summary>
    [Test]
    public void ListenAsync_TransportWithoutListenerSupport_Throws()
    {
        using var slave = new DalyBmsSlave(Substitute.For<IBmsTransport>());
        Assert.That(async () => await slave.ListenAsync(), Throws.TypeOf<NotSupportedException>());
    }

    /// <summary>Waits until the supplied cancellation token is cancelled.</summary>
    private static async Task<int> WaitForCancellationAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return 0;
    }

    /// <summary>Throws an exception from the transport to retain a meaningful origin in its stack trace.</summary>
    private static Task<byte[]> ThrowTransportFailure(Exception exception) => throw exception;
}
