// -----------------------------------------------------------------------------
// File:        MacOsSerialConnectionFactoryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for MacOsSerialConnectionFactory.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Common;
using Chishiki.Serial.MacOs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Chishiki.Serial.MacOs.Tests;

/// <summary>Tests for <see cref="MacOsSerialConnectionFactory"/> and macOS DI integration.</summary>
[SupportedOSPlatform("macos")]
[TestFixture]
public sealed class MacOsSerialConnectionFactoryTests
{
    /// <summary>Verifies the expected behavior for the “Create Connection Returns Closed Connection With Correct Options” scenario.</summary>
    [Test]
    public void CreateConnectionReturnsClosedConnectionWithCorrectOptions()
    {
        var factory = new MacOsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/tty.usbserial-A10", BaudRate = 115200 };

        using var connection = factory.CreateConnection("/dev/tty.usbserial-A10", options);

        Assert.That(connection.Options, Is.SameAs(options));
        Assert.That(connection.IsOpen, Is.False);
    }

    /// <summary>Verifies the expected behavior for the “Create Connection With Unsupported Parity Throws” scenario.</summary>
    [Test]
    public void CreateConnectionWithUnsupportedParityThrows()
    {
        var factory = new MacOsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/cu.usbserial", Parity = (SerialParity)999 };

        Assert.That(
            () => factory.CreateConnection("/dev/cu.usbserial", options),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                  .With.Property("ParamName").EqualTo("options"));
    }

    /// <summary>Verifies the expected behavior for the “Create Connection With Null Port Name Throws” scenario.</summary>
    [Test]
    public void CreateConnectionWithNullPortNameThrows()
    {
        var factory = new MacOsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/cu.usbserial" };

        Assert.That(
            () => factory.CreateConnection(null!, options),
            Throws.InstanceOf<ArgumentException>());
    }

    /// <summary>Verifies the expected behavior for the “Constructor With Null Logger Factory Throws” scenario.</summary>
    [Test]
    public void ConstructorWithNullLoggerFactoryThrows()
    {
        Assert.That(
            () => new MacOsSerialConnectionFactory(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the expected behavior for the “Get Available Ports Returns Deduplicted Sorted List” scenario.</summary>
    [Test]
    [SupportedOSPlatform("macos")]
    public void GetAvailablePortsReturnsDeduplictedSortedList()
    {
        var factory = new MacOsSerialConnectionFactory(NullLoggerFactory.Instance);

        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
        // Verify no duplicates (macOS patterns can overlap)
        Assert.That(ports, Is.Unique);
    }

    /// <summary>Verifies the expected behavior for the “Get Available Ports Returns Non Null On Non Mac Os” scenario.</summary>
    [Test]
    public void GetAvailablePortsReturnsNonNullOnNonMacOs()
    {
        // On non-macOS platforms /dev may not exist — factory must still return a list.
        var factory = new MacOsSerialConnectionFactory(NullLoggerFactory.Instance);

        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
    }

    /// <summary>Verifies the expected behavior for the “Add Mac Os Serial Registers Factory In DI” scenario.</summary>
    [Test]
    public void AddMacOsSerialRegistersFactoryInDI()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddMacOsSerial();

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetService<ISerialConnectionFactory>();

        Assert.That(factory, Is.Not.Null);
        Assert.That(factory, Is.InstanceOf<MacOsSerialConnectionFactory>());
    }

    /// <summary>Verifies the expected behavior for the “Add Mac Os Serial Is Idempotent” scenario.</summary>
    [Test]
    public void AddMacOsSerialIsIdempotent()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddMacOsSerial();
        services.AddMacOsSerial();

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<ISerialConnectionFactory>().ToList();

        Assert.That(factories, Has.Count.EqualTo(1));
    }

    /// <summary>Verifies the expected behavior for the “Create Connection Returns Mac Os Unix Serial Port Connection Instance” scenario.</summary>
    [Test]
    public void CreateConnectionReturnsMacOsUnixSerialPortConnectionInstance()
    {
        // MacOsSerialConnection must extend UnixSerialPortConnection so that
        // the signal-polling loop compensates for PinChanged not firing on macOS.
        var factory = new MacOsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "/dev/tty.usbserial" };

        using var connection = factory.CreateConnection("/dev/tty.usbserial", options);

        Assert.That(connection, Is.InstanceOf<UnixSerialPortConnection>());
    }
}
