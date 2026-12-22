// -----------------------------------------------------------------------------
// File:        ModbusAbstractionsTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests for Modbus abstractions DTOs, enums, and exception types.
// Created:     2026-07-14
// Modified:    2026-11-22
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Modbus.Abstractions;
using NUnit.Framework;

namespace Chishiki.Modbus.Abstractions.Tests;

/// <summary>Tests for the Modbus abstractions layer — options, enums, and exceptions.</summary>
[TestFixture]
public sealed class ModbusAbstractionsTests
{
    /// <summary>Verifies the expected behavior for the “Modbus Options Have Expected Defaults” scenario.</summary>
    [Test]
    public void ModbusOptionsHaveExpectedDefaults()
    {
        var opts = new ModbusOptions();

        Assert.Multiple(() =>
        {
            Assert.That(opts.ReadTimeout, Is.EqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(opts.WriteTimeout, Is.EqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(opts.Retries, Is.EqualTo(0));
            Assert.That(opts.RetryDelay, Is.EqualTo(TimeSpan.FromMilliseconds(200)));
            Assert.That(opts.MaxReadRegisters, Is.EqualTo((ushort)125));
            Assert.That(opts.MaxReadCoils, Is.EqualTo((ushort)2000));
        });
    }

    /// <summary>Verifies the expected behavior for the “Modbus Exception With Slave Code Has Expected Message” scenario.</summary>
    [Test]
    public void ModbusExceptionWithSlaveCodeHasExpectedMessage()
    {
        var ex = new ModbusException(
            slaveAddress: 0x01,
            functionCode: ModbusFunctionCode.ReadHoldingRegisters,
            exceptionCode: ModbusExceptionCode.IllegalDataAddress);

        Assert.That(ex.SlaveAddress, Is.EqualTo((byte)0x01));
        Assert.That(ex.FunctionCode, Is.EqualTo(ModbusFunctionCode.ReadHoldingRegisters));
        Assert.That(ex.ExceptionCode, Is.EqualTo(ModbusExceptionCode.IllegalDataAddress));
        Assert.That(ex.Message, Does.Contain("0x01"));
        Assert.That(ex.Message, Does.Contain("0x02")); // IllegalDataAddress = 0x02
    }

    /// <summary>Verifies the expected behavior for the “Modbus Exception With Message Preserves Inner Exception” scenario.</summary>
    [Test]
    public void ModbusExceptionWithMessagePreservesInnerException()
    {
        var inner = new IOException("timeout");
        var ex = new ModbusException("outer", inner);

        Assert.That(ex.Message, Is.EqualTo("outer"));
        Assert.That(ex.InnerException, Is.SameAs(inner));
    }

    /// <summary>Verifies the expected behavior for the “Function Code Enum Values Match Specification” scenario.</summary>
    [Test]
    public void FunctionCodeEnumValuesMatchSpecification()
    {
        Assert.Multiple(() =>
        {
            Assert.That((byte)ModbusFunctionCode.ReadCoils, Is.EqualTo(0x01));
            Assert.That((byte)ModbusFunctionCode.ReadDiscreteInputs, Is.EqualTo(0x02));
            Assert.That((byte)ModbusFunctionCode.ReadHoldingRegisters, Is.EqualTo(0x03));
            Assert.That((byte)ModbusFunctionCode.ReadInputRegisters, Is.EqualTo(0x04));
            Assert.That((byte)ModbusFunctionCode.WriteSingleCoil, Is.EqualTo(0x05));
            Assert.That((byte)ModbusFunctionCode.WriteSingleRegister, Is.EqualTo(0x06));
            Assert.That((byte)ModbusFunctionCode.WriteMultipleCoils, Is.EqualTo(0x0F));
            Assert.That((byte)ModbusFunctionCode.WriteMultipleRegisters, Is.EqualTo(0x10));
            Assert.That((byte)ModbusFunctionCode.ReadWriteMultipleRegisters, Is.EqualTo(0x17));
        });
    }

    /// <summary>Verifies the expected behavior for the “Exception Code Enum Values Match Specification” scenario.</summary>
    [Test]
    public void ExceptionCodeEnumValuesMatchSpecification()
    {
        Assert.Multiple(() =>
        {
            Assert.That((byte)ModbusExceptionCode.IllegalFunction, Is.EqualTo(0x01));
            Assert.That((byte)ModbusExceptionCode.IllegalDataAddress, Is.EqualTo(0x02));
            Assert.That((byte)ModbusExceptionCode.IllegalDataValue, Is.EqualTo(0x03));
            Assert.That((byte)ModbusExceptionCode.SlaveDeviceFailure, Is.EqualTo(0x04));
            Assert.That((byte)ModbusExceptionCode.GatewayTargetDeviceFailedToRespond, Is.EqualTo(0x0B));
        });
    }

    /// <summary>Verifies the expected behavior for the “Transport Mode Enum Has Three Values” scenario.</summary>
    [Test]
    public void TransportModeEnumHasThreeValues()
    {
        var values = Enum.GetValues<ModbusTransportMode>();

        Assert.That(values, Has.Length.EqualTo(3));
        Assert.That(values, Does.Contain(ModbusTransportMode.Rtu));
        Assert.That(values, Does.Contain(ModbusTransportMode.Ascii));
        Assert.That(values, Does.Contain(ModbusTransportMode.Tcp));
    }
}
