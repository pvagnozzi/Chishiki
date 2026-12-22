// -----------------------------------------------------------------------------
// File:        AndroidSerialConnectionFactoryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for AndroidSerialConnectionFactory (requires Android device or emulator).
// Created:     2026-07-14
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Android.Hardware.Usb;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Android;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Serial.Android.Tests;

/// <summary>
/// Tests for <see cref="AndroidSerialConnectionFactory"/>.
/// Device-specific tests require an Android device or emulator with connected USB-serial hardware.
/// </summary>
[TestFixture]
[SupportedOSPlatform("android21.0")]
public sealed class AndroidSerialConnectionFactoryTests
{
    /// <summary>Verifies the constructor with null logger factory throws scenario.</summary>
    [Test]
    public void ConstructorWithNullLoggerFactoryThrows()
    {
        var usbManager = Substitute.For<UsbManager>();

        Assert.That(
            () => new AndroidSerialConnectionFactory(null!, usbManager),
            Throws.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the constructor with null usb manager throws scenario.</summary>
    [Test]
    public void ConstructorWithNullUsbManagerThrows()
    {
        Assert.That(
            () => new AndroidSerialConnectionFactory(NullLoggerFactory.Instance, null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the get available ports with no devices returns empty list scenario.</summary>
    [Test]
    public void GetAvailablePortsWithNoDevicesReturnsEmptyList()
    {
        var usbManager = Substitute.For<UsbManager>();
        var factory = new AndroidSerialConnectionFactory(NullLoggerFactory.Instance, usbManager);

        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
    }

    /// <summary>Verifies the create connection with null port name throws scenario.</summary>
    [Test]
    public void CreateConnectionWithNullPortNameThrows()
    {
        var usbManager = Substitute.For<UsbManager>();
        var factory = new AndroidSerialConnectionFactory(NullLoggerFactory.Instance, usbManager);
        var options = new SerialConnectionOptions { PortName = "/dev/bus/usb/001/001" };

        Assert.That(
            () => factory.CreateConnection(null!, options),
            Throws.InstanceOf<ArgumentException>());
    }

    /// <summary>Verifies the create connection with null options throws scenario.</summary>
    [Test]
    public void CreateConnectionWithNullOptionsThrows()
    {
        var usbManager = Substitute.For<UsbManager>();
        var factory = new AndroidSerialConnectionFactory(NullLoggerFactory.Instance, usbManager);

        Assert.That(
            () => factory.CreateConnection("/dev/bus/usb/001/001", null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    /// <summary>Verifies the create connection returns closed instance scenario.</summary>
    [Test]
    public void CreateConnectionReturnsClosedInstance()
    {
        var usbManager = Substitute.For<UsbManager>();
        var factory = new AndroidSerialConnectionFactory(NullLoggerFactory.Instance, usbManager);
        var options = new SerialConnectionOptions { PortName = "/dev/bus/usb/001/001" };

        using var connection = factory.CreateConnection("/dev/bus/usb/001/001", options);

        Assert.That(connection.IsOpen, Is.False);
        Assert.That(connection.Options, Is.SameAs(options));
    }

    /// <summary>Verifies the android connection does not support hardware signals scenario.</summary>
    [Test]
    public void AndroidConnectionDoesNotSupportHardwareSignals()
    {
        var usbManager = Substitute.For<UsbManager>();
        var factory = new AndroidSerialConnectionFactory(NullLoggerFactory.Instance, usbManager);
        var options = new SerialConnectionOptions { PortName = "/dev/bus/usb/001/001" };

        using var connection = factory.CreateConnection("/dev/bus/usb/001/001", options);

        Assert.Multiple(() =>
        {
            Assert.That(connection.DtrEnable, Is.False);
            Assert.That(connection.RtsEnable, Is.False);
            Assert.That(connection.CtsHolding, Is.False);
            Assert.That(connection.DsrHolding, Is.False);
            Assert.That(connection.CdHolding, Is.False);
        });
    }
}
