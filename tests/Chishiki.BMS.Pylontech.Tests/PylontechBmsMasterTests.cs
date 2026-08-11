// -----------------------------------------------------------------------------
// File:        PylontechBmsMasterTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for PylontechBmsMaster using mock IBmsTransport.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.BMS.Abstractions;
using Chishiki.BMS.Common;
using Chishiki.BMS.Pylontech;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.BMS.Pylontech.Tests;

[TestFixture]
public sealed class PylontechBmsMasterTests
{
    [Test]
    public void MasterProtocolIsPylontech()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var master = new PylontechBmsMaster(transport);

        Assert.That(master.Protocol, Is.EqualTo(BmsProtocol.Pylontech));
    }

    [Test]
    public void SlaveProtocolIsPylontech()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var slave = new PylontechBmsSlave(transport);

        Assert.That(slave.Protocol, Is.EqualTo(BmsProtocol.Pylontech));
    }

    [Test]
    public void SlaveDataDefaultsToEmptySnapshot()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var slave = new PylontechBmsSlave(transport);

        Assert.That(slave.Data, Is.Not.Null);
        Assert.That(slave.Data.CellVoltagesV, Is.Empty);
    }

    [Test]
    public void SlaveDataCanBeUpdated()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var slave = new PylontechBmsSlave(transport);

        var snap = new BmsSnapshot { PackVoltageV = 48.5f, StateOfCharge = 0.75f };
        slave.Data = snap;

        Assert.That(slave.Data.PackVoltageV, Is.EqualTo(48.5f));
    }

    [Test]
    public async Task ConnectAsyncDelegatesToTransport()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);
        using var master = new PylontechBmsMaster(transport);

        await master.ConnectAsync();

        await transport.Received(1).ConnectAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public void FactoryCreateMasterReturnsPylontechMaster()
    {
        var factory = new PylontechBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);

        using var master = factory.CreateMaster(transport);

        Assert.That(master, Is.InstanceOf<PylontechBmsMaster>());
    }

    [Test]
    public void FactoryCreateSlaveReturnsPylontechSlave()
    {
        var factory = new PylontechBmsFactory(NullLoggerFactory.Instance);
        var transport = CreateMockTransport(BmsProtocol.Pylontech, false);

        using var slave = factory.CreateSlave(transport);

        Assert.That(slave, Is.InstanceOf<PylontechBmsSlave>());
    }

    [Test]
    public void AddBmsPylontechRegistersPylontechFactory()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddBmsPylontech();

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IBmsFactory>();

        Assert.That(factory, Is.InstanceOf<PylontechBmsFactory>());
    }

    [Test]
    public void AddBmsPylontechIsIdempotent()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddBmsPylontech();
        services.AddBmsPylontech();

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<IBmsFactory>().ToList();

        Assert.That(factories, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task SetMosfetStateIsNoopForPylontech()
    {
        var transport = CreateMockTransport(BmsProtocol.Pylontech, true);
        using var master = new PylontechBmsMaster(transport);

        // Should complete without error and without calling the transport
        Assert.That(
            async () => await master.SetMosfetStateAsync(BmsMosfetState.BothOn),
            Throws.Nothing);
    }

    private static IBmsTransport CreateMockTransport(BmsProtocol protocol, bool isConnected)
    {
        var mock = Substitute.For<IBmsTransport>();
        mock.Protocol.Returns(protocol);
        mock.IsConnected.Returns(isConnected);
        return mock;
    }
}
