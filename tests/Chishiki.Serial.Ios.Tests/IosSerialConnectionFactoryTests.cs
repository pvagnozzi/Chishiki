// -----------------------------------------------------------------------------
// File:        IosSerialConnectionFactoryTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for IosSerialConnectionFactory (requires iOS device or simulator).
// Created:     2026-07-14
// Modified:    2026-07-16
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Ios;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Chishiki.Serial.Ios.Tests;

/// <summary>
/// Tests for <see cref="IosSerialConnectionFactory"/>.
/// These tests target iOS and must be executed on an iOS device or simulator.
/// </summary>
[TestFixture]
[SupportedOSPlatform("ios")]
public sealed class IosSerialConnectionFactoryTests
{
    [Test]
    public void ConstructorWithNullLoggerFactoryThrows()
    {
        Assert.That(
            () => new IosSerialConnectionFactory(null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void GetAvailablePortsReturnsNonNullList()
    {
        var factory = new IosSerialConnectionFactory(NullLoggerFactory.Instance);

        // On a device with no connected MFi accessories, this returns an empty list.
        var ports = factory.GetAvailablePorts();

        Assert.That(ports, Is.Not.Null);
    }

    [Test]
    public void CreateConnectionWithNullPortNameThrows()
    {
        var factory = new IosSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "com.example.protocol" };

        Assert.That(
            () => factory.CreateConnection(null!, options),
            Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    public void CreateConnectionWithNullOptionsThrows()
    {
        var factory = new IosSerialConnectionFactory(NullLoggerFactory.Instance);

        Assert.That(
            () => factory.CreateConnection("com.example.protocol", null!),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void CreateConnectionReturnsClosedInstance()
    {
        var factory = new IosSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "com.example.protocol" };

        using var connection = factory.CreateConnection("com.example.protocol", options);

        Assert.That(connection.IsOpen, Is.False);
        Assert.That(connection.Options, Is.SameAs(options));
    }

    [Test]
    public void IosConnectionDoesNotSupportHardwareSignals()
    {
        var factory = new IosSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "com.example.protocol" };

        using var connection = factory.CreateConnection("com.example.protocol", options);

        Assert.Multiple(() =>
        {
            Assert.That(connection.DtrEnable, Is.False);
            Assert.That(connection.RtsEnable, Is.False);
            Assert.That(connection.CtsHolding, Is.False);
            Assert.That(connection.DsrHolding, Is.False);
            Assert.That(connection.CdHolding, Is.False);
        });
    }

    [Test]
    public void AddIosSerialRegistersFactoryInDI()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddIosSerial();

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetService<ISerialConnectionFactory>();

        Assert.That(factory, Is.Not.Null);
        Assert.That(factory, Is.InstanceOf<IosSerialConnectionFactory>());
    }

    [Test]
    public void AddIosSerialIsIdempotent()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddIosSerial();
        services.AddIosSerial();

        using var provider = services.BuildServiceProvider();
        var factories = provider.GetServices<ISerialConnectionFactory>().ToList();

        Assert.That(factories, Has.Count.EqualTo(1));
    }

    [Test]
    public void OpenWithNoConnectedAccessoryThrowsInvalidOperationException()
    {
        // Verifies the OpenCore path up to the NSRunLoop scheduling:
        // FindAccessory returns null (no device) → InvalidOperationException.
        // On device, this test is replaced by hardware integration tests.
        var factory = new IosSerialConnectionFactory(NullLoggerFactory.Instance);
        var options = new SerialConnectionOptions { PortName = "com.example.nonexistent.protocol" };
        using var connection = factory.CreateConnection("com.example.nonexistent.protocol", options);

        Assert.That(
            () => connection.Open(),
            Throws.TypeOf<InvalidOperationException>());
    }
}
