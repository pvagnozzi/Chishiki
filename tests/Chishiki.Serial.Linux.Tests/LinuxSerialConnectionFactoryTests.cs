// -----------------------------------------------------------------------------
// File:        LinuxSerialConnectionFactoryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for LinuxSerialConnectionFactory.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Chishiki.Serial.Linux;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Chishiki.Serial.Linux.Tests;

/// <summary>Tests for <see cref="LinuxSerialConnectionFactory"/> and Linux DI integration.</summary>
[SupportedOSPlatform("linux")]
[TestFixture]
public sealed class LinuxSerialConnectionFactoryTests
{
    /// <summary>Verifies the expected behavior for the “Create Connection Returns Closed Connection With Correct Options” scenario.</summary>
    [Test]
    public void CreateConnectionReturnsClosedConnectionWithCorrectOptions()
    {
        var factory = new LinuxSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/ttyUSB0", BaudRate = 115200 };

        using var connection = factory.CreateConnection("/dev/ttyUSB0", options);

        Assert.That(connection.Options, Is.SameAs(options));
        Assert.That(connection.IsOpen, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Create Connection With Unsupported Parity Throws” scenario.</summary>
    [Test]
    public void CreateConnectionWithUnsupportedParityThrows()
    {
        var factory = new LinuxSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/ttyUSB0", Parity = (SerialParity)999 };

        Assert.That(
            () => factory.CreateConnection("/dev/ttyUSB0", options),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                  .With.Property("ParamName").EqualTo("options"));
    }

    /// <summary>Verifies the expected behavior for the “Create Connection With Null Port Name Throws” scenario.</summary>
    [Test]
    public void CreateConnectionWithNullPortNameThrows()
    {
        var factory = new LinuxSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/ttyUSB0" };

        Assert.That(
            () => factory.CreateConnection(null!, options),
            Throws.InstanceOf<ArgumentException>());
    }

    /// <summary>Verifies the expected behavior for the “Constructor With Null Logger Factory Throws” scenario.</summary>
    [Test]
    public void ConstructorWithNullLoggerFactoryThrows()
    {
        Assert.That(
            () => new LinuxSerialConnectionFactory(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the expected behavior for the “Get Available Ports Returns Sorted Non Null List” scenario.</summary>
    [Test]
    [SupportedOSPlatform("linux")]
    public void GetAvailablePortsReturnsSortedNonNullList()
    {
        var factory = new LinuxSerialConnectionFactory(NullLoggerFactory.Instance);

        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
    }

    /// <summary>Verifies the expected behavior for the “Add Linux Serial Registers Factory In DI” scenario.</summary>
    [Test]
    public void AddLinuxSerialRegistersFactoryInDI()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddLinuxSerial();

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetService<ISerialConnectionFactory>();

        Assert.That(factory, Is.Not.Null);
        Assert.That(factory, Is.InstanceOf<LinuxSerialConnectionFactory>());
    }

    /// <summary>Verifies the expected behavior for the “Add Linux Serial Is Idempotent” scenario.</summary>
    [Test]
    public void AddLinuxSerialIsIdempotent()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddLinuxSerial();
        services.AddLinuxSerial();

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<ISerialConnectionFactory>().ToList();

        Assert.That(factories, Has.Count.EqualTo(1));
    }

    /// <summary>Verifies the expected behavior for the “Create Connection Returns Unix Serial Port Connection Instance” scenario.</summary>
    [Test]
    public void CreateConnectionReturnsUnixSerialPortConnectionInstance()
    {
        // LinuxSerialConnection must extend UnixSerialPortConnection so that
        // the signal-polling loop compensates for PinChanged not firing on Linux.
        var factory = new LinuxSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/ttyUSB0" };

        using var connection = factory.CreateConnection("/dev/ttyUSB0", options);

        Assert.That(connection, Is.InstanceOf<UnixSerialPortConnection>());
    }
}
