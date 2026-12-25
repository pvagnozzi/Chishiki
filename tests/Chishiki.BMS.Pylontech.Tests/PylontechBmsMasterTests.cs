// -----------------------------------------------------------------------------
// File:        PylontechBmsMasterTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for PylontechBmsMaster using mock IBmsTransport.
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.BMS.Pylontech.Tests;

/// <summary>Contains tests for Pylontech Bms Master.</summary>
[TestFixture]
public sealed class PylontechBmsMasterTests
{
    /// <summary>Verifies the expected behavior for the “Master Protocol Is Pylontech” scenario.</summary>
    [Test]
    public void MasterProtocolIsPylontech()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var master = new PylontechBmsMaster(transport);

        Assert.That(master.Protocol, Is.EqualTo(BmsProtocol.Pylontech));
    }

    /// <summary>Verifies the expected behavior for the “Slave Protocol Is Pylontech” scenario.</summary>
    [Test]
    public void SlaveProtocolIsPylontech()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var slave = new PylontechBmsSlave(transport);

        Assert.That(slave.Protocol, Is.EqualTo(BmsProtocol.Pylontech));
    }

    /// <summary>Verifies the expected behavior for the “Slave Data Defaults To Empty Snapshot” scenario.</summary>
    [Test]
    public void SlaveDataDefaultsToEmptySnapshot()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var slave = new PylontechBmsSlave(transport);

        Assert.That(slave.Data, Is.Not.Null);
        Assert.That(slave.Data.CellVoltagesV, Is.Empty);
    }

    /// <summary>Verifies the expected behavior for the “Slave Data Can Be Updated” scenario.</summary>
    [Test]
    public void SlaveDataCanBeUpdated()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var slave = new PylontechBmsSlave(transport);

        var snap = new BmsSnapshot { PackVoltageV = 48.5f, StateOfCharge = 0.75f };
        slave.Data = snap;

        Assert.That(slave.Data.PackVoltageV, Is.EqualTo(48.5f));
    }

    /// <summary>Verifies the expected behavior for the “Connect Async Delegates To Transport” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ConnectAsyncDelegatesToTransport()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var master = new PylontechBmsMaster(transport);

        await master.ConnectAsync();

        await transport.Received(1).ConnectAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies the expected behavior for the “Factory Create Master Returns Pylontech Master” scenario.</summary>
    [Test]
    public void FactoryCreateMasterReturnsPylontechMaster()
    {
        var factory = new PylontechBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);

        using var master = factory.CreateMaster(transport);

        Assert.That(master, Is.InstanceOf<PylontechBmsMaster>());
    }

    /// <summary>Verifies the expected behavior for the “Factory Create Slave Returns Pylontech Slave” scenario.</summary>
    [Test]
    public void FactoryCreateSlaveReturnsPylontechSlave()
    {
        var factory = new PylontechBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);

        using var slave = factory.CreateSlave(transport);

        Assert.That(slave, Is.InstanceOf<PylontechBmsSlave>());
    }

    /// <summary>Verifies the expected behavior for the “Add Bms Pylontech Registers Pylontech Factory” scenario.</summary>
    [Test]
    public void AddBmsPylontechRegistersPylontechFactory()
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        _ = services.AddBmsPylontech();

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IBmsFactory>();

        Assert.That(factory, Is.InstanceOf<PylontechBmsFactory>());
    }

    /// <summary>Verifies the expected behavior for the “Add Bms Pylontech Is Idempotent” scenario.</summary>
    [Test]
    public void AddBmsPylontechIsIdempotent()
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        _ = services.AddBmsPylontech();
        _ = services.AddBmsPylontech();

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<IBmsFactory>().ToList();

        Assert.That(factories, Has.Count.EqualTo(1));
    }

    /// <summary>Verifies the expected behavior for the “Set Mosfet State Is Noop For Pylontech” scenario.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public Task SetMosfetStateIsNoopForPylontech()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, true);
        using var master = new PylontechBmsMaster(transport);

        // Should complete without error and without calling the transport
        Assert.That(
            async () => await master.SetMosfetStateAsync(BmsMosfetState.BothOn),
            Throws.Nothing);
        return Task.CompletedTask;
    }

    /// <summary>Performs the create mock transport operation using the supplied arguments.</summary>
    /// <param name="protocol">The protocol argument.</param>
    /// <param name="isConnected">The is connected argument.</param>
    /// <returns>The operation result as IBmsTransport.</returns>
    private static IBmsTransport CreateMockTransport(BmsProtocol protocol, bool isConnected)
    {
        var mock = Substitute.For<IBmsTransport>();
        _ = mock.Protocol.Returns(protocol);
        _ = mock.IsConnected.Returns(isConnected);
        return mock;
    }
}
