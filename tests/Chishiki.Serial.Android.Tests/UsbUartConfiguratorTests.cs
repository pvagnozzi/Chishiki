// -----------------------------------------------------------------------------
// File:        UsbUartConfiguratorTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Tests USB UART line coding, baud registers, and divisor computations.
// Created:     2026-07-16
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Reflection;
using System.Runtime.Versioning;
using Chishiki.Serial.Abstractions;
using Chishiki.Serial.Android;
using NUnit.Framework;

namespace Chishiki.Serial.Android.Tests;

/// <summary>
/// Tests for the private static helper methods of <c>UsbUartConfigurator</c>.
/// All methods are accessed via reflection because they are private implementation
/// details that cannot be meaningfully tested through the public API without real hardware.
/// </summary>
[TestFixture]
[SupportedOSPlatform("android21.0")]
public sealed class UsbUartConfiguratorTests
{
    // Resolve UsbUartConfigurator from the Android assembly (internal type).
    /// <summary>Stores configurator type for this type's operations.</summary>
    private static readonly Type ConfiguratorType =
        typeof(AndroidSerialConnectionFactory).Assembly
            .GetType("Chishiki.Serial.Android.UsbUartConfigurator")!;

    #region CDC ACM — BuildCdcLineCoding

    /// <summary>Encodes the default serial options as a CDC line-coding payload.</summary>
    /// <param name="expected">The expected seven-byte line-coding payload.</param>
    /// <param name="baud">The baud rate in bits per second.</param>
    [Test]
    [TestCase(9600,   new byte[] { 0x80, 0x25, 0x00, 0x00, 0, 0, 8 })]
    [TestCase(115200, new byte[] { 0x00, 0xC2, 0x01, 0x00, 0, 0, 8 })]
    [TestCase(57600,  new byte[] { 0x00, 0xE1, 0x00, 0x00, 0, 0, 8 })]
    public void BuildCdcLineCodingEncodesDefaultOptions(int baud, byte[] expected)
    {
        var options = new SerialConnectionOptions
        {
            PortName = "/dev/test",
            BaudRate = baud,
            DataBits = 8,
            StopBits = SerialStopBits.One,
            Parity = SerialParity.None
        };

        var result = InvokeBuildCdcLineCoding(options);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>Encodes serial parity in the CDC line-coding payload.</summary>
    /// <param name="expected">The expected parity byte.</param>
    /// <param name="parity">The parity setting to encode.</param>
    [Test]
    [TestCase(SerialParity.None,  (byte)0)]
    [TestCase(SerialParity.Odd,   (byte)1)]
    [TestCase(SerialParity.Even,  (byte)2)]
    [TestCase(SerialParity.Mark,  (byte)3)]
    [TestCase(SerialParity.Space, (byte)4)]
    public void BuildCdcLineCodingEncodesParityInByte5(SerialParity parity, byte expected)
    {
        var options = new SerialConnectionOptions
        {
            PortName = "/dev/test",
            BaudRate = 9600,
            DataBits = 8,
            Parity = parity,
            StopBits = SerialStopBits.One
        };

        var result = InvokeBuildCdcLineCoding(options);

        Assert.That(result[5], Is.EqualTo(expected));
    }

    /// <summary>Encodes the stop-bit setting in the CDC line-coding payload.</summary>
    /// <param name="expected">The expected stop-bits byte.</param>
    /// <param name="stopBits">The stop-bit setting to encode.</param>
    [Test]
    [TestCase(SerialStopBits.One,          (byte)0)]
    [TestCase(SerialStopBits.OnePointFive, (byte)1)]
    [TestCase(SerialStopBits.Two,          (byte)2)]
    public void BuildCdcLineCodingEncodesStopBitsInByte4(SerialStopBits stopBits, byte expected)
    {
        var options = new SerialConnectionOptions
        {
            PortName = "/dev/test",
            BaudRate = 9600,
            DataBits = 8,
            Parity = SerialParity.None,
            StopBits = stopBits
        };

        var result = InvokeBuildCdcLineCoding(options);

        Assert.That(result[4], Is.EqualTo(expected));
    }

    /// <summary>Encodes the data-bit count in the CDC line-coding payload.</summary>
    /// <param name="expected">The expected data-bits byte.</param>
    /// <param name="dataBits">The number of data bits to encode.</param>
    [Test]
    [TestCase(5, (byte)5)]
    [TestCase(6, (byte)6)]
    [TestCase(7, (byte)7)]
    [TestCase(8, (byte)8)]
    public void BuildCdcLineCodingEncodesDataBitsInByte6(int dataBits, byte expected)
    {
        var options = new SerialConnectionOptions
        {
            PortName = "/dev/test",
            BaudRate = 9600,
            DataBits = dataBits,
            Parity = SerialParity.None,
            StopBits = SerialStopBits.One
        };

        var result = InvokeBuildCdcLineCoding(options);

        Assert.That(result[6], Is.EqualTo(expected));
    }

    /// <summary>Verifies the build cdc line coding returns seven bytes scenario.</summary>
    [Test]
    public void BuildCdcLineCodingReturnsSevenBytes()
    {
        var options = new SerialConnectionOptions { PortName = "/dev/test", BaudRate = 9600 };
        var result = InvokeBuildCdcLineCoding(options);
        Assert.That(result, Has.Length.EqualTo(7));
    }

    #endregion

    #region CH340/CH341 — ComputeCh340BaudRegisters

    // Expected values derived from formula: factor = 0x10000 - (1843200/baud), divisor = 3
    // val1 = (factor & 0xFF00) | divisor   val2 = (factor & 0xFF) << 8
    /// <summary>Computes CH340 baud-rate register values for standard rates.</summary>
    /// <param name="expectedVal2">The expected value for register 0x0F2C.</param>
    /// <param name="expectedVal1">The expected value for register 0x1312.</param>
    /// <param name="baud">The baud rate in bits per second.</param>
    [Test]
    [TestCase(9600,   0xFF03, 0x4000)]   // factor = 192  → 0xFF40
    [TestCase(115200, 0xFF03, 0xF000)]   // factor = 16   → 0xFFF0
    [TestCase(57600,  0xFF03, 0xE000)]   // factor = 32   → 0xFFE0
    [TestCase(19200,  0xFF03, 0xA000)]   // factor = 96   → 0xFFA0
    public void ComputeCh340BaudRegistersForStandardRates(
        int baud,
        int expectedVal1,
        int expectedVal2)
    {
        var (val1, val2) = InvokeComputeCh340BaudRegisters(baud);

        Assert.Multiple(() =>
        {
            Assert.That(val1, Is.EqualTo(expectedVal1), "val1 (register 0x1312)");
            Assert.That(val2, Is.EqualTo(expectedVal2), "val2 (register 0x0F2C)");
        });
    }

    /// <summary>Verifies the compute ch340 baud registers never returns zero val1 scenario.</summary>
    [Test]
    public void ComputeCh340BaudRegistersNeverReturnsZeroVal1()
    {
        // val1 = 0 would program the CH340 timer to an invalid state.
        foreach (var baud in new[] { 300, 1200, 4800, 9600, 19200, 38400, 57600, 115200 })
        {
            var (val1, _) = InvokeComputeCh340BaudRegisters(baud);
            Assert.That(val1, Is.Not.Zero, $"val1 must not be zero for {baud} baud");
        }
    }

    #endregion

    #region FTDI FT232 — ComputeFtdiBaudDivisor

    // Expected values derived from FTDI FT232BM formula (3 MHz base clock):
    // divFull = 3000000/baud; integer + fractional encoded per FTDI AN_232R-01
    /// <summary>Computes the FTDI baud divisor values for standard rates.</summary>
    /// <param name="expectedWValue">The expected USB control-request value.</param>
    /// <param name="port">The FTDI port number.</param>
    /// <param name="expectedWIndex">The expected USB control-request index.</param>
    /// <param name="baud">The baud rate in bits per second.</param>
    [Test]
    [TestCase(9600,   1, 0x4138, 0x0001)]  // div=312.5   → code 1 (1/2) → 0x4138
    [TestCase(115200, 1, 0x001A, 0x0001)]  // div=26.04   → code 0 (0)   → 0x001A
    [TestCase(57600,  1, 0xC034, 0x0001)]  // div=52.08   → code 3 (1/8) → 0xC034
    [TestCase(38400,  1, 0xC04E, 0x0001)]  // div=78.125  → code 3 (1/8) → 0xC04E
    public void ComputeFtdiBaudDivisorForStandardRates(
        int baud,
        int port,
        int expectedWValue,
        int expectedWIndex)
    {
        var (wValue, wIndex) = InvokeComputeFtdiBaudDivisor(baud, port);

        Assert.Multiple(() =>
        {
            Assert.That(wValue, Is.EqualTo(expectedWValue), "wValue");
            Assert.That(wIndex, Is.EqualTo(expectedWIndex), "wIndex");
        });
    }

    /// <summary>Verifies the compute ftdi baud divisor port2 shifts windex low byte scenario.</summary>
    [Test]
    public void ComputeFtdiBaudDivisorPort2ShiftsWIndexLowByte()
    {
        // For port=2, wIndex low byte should be 2.
        var (_, wIndex) = InvokeComputeFtdiBaudDivisor(9600, 2);
        Assert.That(wIndex & 0xFF, Is.EqualTo(2));
    }

    /// <summary>Verifies the compute ftdi baud divisor never zero wvalue scenario.</summary>
    [Test]
    public void ComputeFtdiBaudDivisorNeverZeroWValue()
    {
        foreach (var baud in new[] { 9600, 19200, 38400, 57600, 115200, 230400 })
        {
            var (wValue, _) = InvokeComputeFtdiBaudDivisor(baud, 1);
            Assert.That(wValue, Is.Not.Zero, $"wValue must not be zero for {baud} baud");
        }
    }

    #endregion

    #region Reflection Helpers

    /// <summary>Performs the invoke build cdc line coding operation using the supplied arguments.</summary>
    /// <param name="options">The options argument.</param>
    /// <returns>The operation result as byte[].</returns>
    private static byte[] InvokeBuildCdcLineCoding(SerialConnectionOptions options)
    {
        var method = ConfiguratorType.GetMethod(
            "BuildCdcLineCoding",
            BindingFlags.Static | BindingFlags.NonPublic);

        Assert.That(method, Is.Not.Null, "BuildCdcLineCoding not found via reflection");
        return (byte[])method!.Invoke(null, [options])!;
    }

    /// <summary>Performs the invoke compute ch340 baud registers operation using the supplied arguments.</summary>
    /// <param name="baud">The baud argument.</param>
    /// <returns>The operation result as (int val1, int val2).</returns>
    private static (int val1, int val2) InvokeComputeCh340BaudRegisters(int baud)
    {
        var method = ConfiguratorType.GetMethod(
            "ComputeCh340BaudRegisters",
            BindingFlags.Static | BindingFlags.NonPublic);

        Assert.That(method, Is.Not.Null, "ComputeCh340BaudRegisters not found via reflection");
        return ((int, int))method!.Invoke(null, [baud])!;
    }

    /// <summary>Performs the invoke compute ftdi baud divisor operation using the supplied arguments.</summary>
    /// <param name="baud">The baud argument.</param>
    /// <param name="port">The port argument.</param>
    /// <returns>The operation result as (int wValue, int wIndex).</returns>
    private static (int wValue, int wIndex) InvokeComputeFtdiBaudDivisor(int baud, int port)
    {
        var method = ConfiguratorType.GetMethod(
            "ComputeFtdiBaudDivisor",
            BindingFlags.Static | BindingFlags.NonPublic);

        Assert.That(method, Is.Not.Null, "ComputeFtdiBaudDivisor not found via reflection");
        return ((int, int))method!.Invoke(null, [baud, port])!;
    }

    #endregion
}
