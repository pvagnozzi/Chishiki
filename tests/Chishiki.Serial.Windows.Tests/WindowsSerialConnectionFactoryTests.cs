// -----------------------------------------------------------------------------
// File:        WindowsSerialConnectionFactoryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for WindowsSerialConnectionFactory.
// Created:     2026-07-14
// Modified:    2026-07-14
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Serial.Windows.Tests;

/// <summary>
/// Tests for <see cref="WindowsSerialConnectionFactory"/> and the Windows DI integration.
/// </summary>
[TestFixture]
[SupportedOSPlatform("windows")]
public sealed class WindowsSerialConnectionFactoryTests
{
    private ILoggerFactory _loggerFactory = null!;

    [SetUp]
    public void SetUp()
    {
        _loggerFactory = Substitute.For<ILoggerFactory>();
        _loggerFactory.CreateLogger(Arg.Any<string>()).Returns(NullLogger.Instance);
    }

    [Test]
    public void CreateConnectionReturnsClosedConnectionWithCorrectOptions()
    {
        var factory = new WindowsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions
        {
            PortName = "COM1",
            BaudRate = 115200
        };

        using var connection = factory.CreateConnection("COM1", options);

        Assert.That(connection.Options, Is.SameAs(options));
        Assert.That(connection.IsOpen, Is.False);
    }

    [Test]
    public void CreateConnectionWithUnsupportedParityThrows()
    {
        var factory = new WindowsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "COM1", Parity = (SerialParity)999 };

        Assert.That(
            () => factory.CreateConnection("COM1", options),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                  .With.Property("ParamName").EqualTo("options"));
    }

    [Test]
    public void CreateConnectionWithUnsupportedStopBitsThrows()
    {
        var factory = new WindowsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "COM1", StopBits = (SerialStopBits)999 };

        Assert.That(
            () => factory.CreateConnection("COM1", options),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                  .With.Property("ParamName").EqualTo("options"));
    }

    [Test]
    public void CreateConnectionWithUnsupportedHandshakeThrows()
    {
        var factory = new WindowsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "COM1", Handshake = (SerialHandshake)999 };

        Assert.That(
            () => factory.CreateConnection("COM1", options),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                  .With.Property("ParamName").EqualTo("options"));
    }

    [Test]
    public void GetAvailablePortsReturnsSortedNonNullList()
    {
        var factory = new WindowsSerialConnectionFactory(NullLoggerFactory.Instance);

        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
        Assert.That(ports, Is.Ordered.Ascending.Using<string>(StringComparer.OrdinalIgnoreCase));
    }

    [Test]
    public void CreateConnectionWithNullPortNameThrows()
    {
        var factory = new WindowsSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "COM1" };

        Assert.That(
            () => factory.CreateConnection(null!, options),
            Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    public void CreateConnectionWithNullOptionsThrows()
    {
        var factory = new WindowsSerialConnectionFactory(NullLoggerFactory.Instance);

        Assert.That(
            () => factory.CreateConnection("COM1", null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void ConstructorWithNullLoggerFactoryThrows()
    {
        Assert.That(
            () => new WindowsSerialConnectionFactory(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void AddWindowsSerialRegistersFactoryInDI()
    {
        var services = new ServiceCollection();
        services.AddWindowsSerial();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetService<ISerialConnectionFactory>();

        Assert.That(factory, Is.Not.Null);
        Assert.That(factory, Is.InstanceOf<WindowsSerialConnectionFactory>());
    }

    [Test]
    public void AddWindowsSerialDoesNotRegisterDuplicate()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddWindowsSerial();
        services.AddWindowsSerial(); // second call should be a no-op

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<ISerialConnectionFactory>().ToList();

        Assert.That(factories, Has.Count.EqualTo(1));
    }
}
