// -----------------------------------------------------------------------------
// File:        UsbUartConfigurator.cs
// Author:      Piergiorgio Vagnozzi
// Description: Applies UART parameters to supported USB-serial chips.
// Created:     2026-07-15
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Runtime.Versioning;
using Android.Hardware.Usb;
using Chishiki.Serial.Abstractions;

namespace Chishiki.Serial.Android;

/// <summary>
/// Applies UART parameters (baud rate, data bits, parity, stop bits, and modem
/// control lines) to a claimed USB serial interface via vendor- or class-specific
/// USB control transfers.
/// </summary>
/// <remarks>
/// <para>
/// Supported chips and detection method:
/// <list type="bullet">
///   <item><description>
///     <b>CDC ACM</b> — detected by USB Communications Device Class (0x02) on any interface;
///     covers Arduino, Teensy, and any CDC-compliant adapter.
///     Uses the standard <c>SET_LINE_CODING</c> and <c>SET_CONTROL_LINE_STATE</c> requests.
///   </description></item>
///   <item><description>
///     <b>Silicon Labs CP210x</b> — detected by VID <c>0x10C4</c>;
///     used in many ESP32/ESP8266 development boards.
///   </description></item>
///   <item><description>
///     <b>WCH CH340/CH341</b> — detected by VID <c>0x1A86</c>;
///     used in inexpensive Arduino clones.
///   </description></item>
///   <item><description>
///     <b>FTDI FT232</b> — detected by VID <c>0x0403</c>;
///     uses a 3 MHz base clock with fractional baud rate divisor.
///   </description></item>
/// </list>
/// Unrecognised chips are not configured; raw bulk I/O proceeds with the
/// device's power-on UART defaults.
/// </para>
/// </remarks>
[SupportedOSPlatform("android21.0")]
internal static class UsbUartConfigurator
{
    #region Constants

    /// <summary>Stores vid ftdi for this type's operations.</summary>
    private const int VidFtdi = 0x0403;
    /// <summary>Stores vid cp210x for this type's operations.</summary>
    private const int VidCp210x = 0x10C4;
    /// <summary>Stores vid ch340 for this type's operations.</summary>
    private const int VidCh340 = 0x1A86;

    /// <summary>Stores timeout ms for this type's operations.</summary>
    private const int TimeoutMs = 1000;

    // bmRequestType values
    /// <summary>Stores host to device vendor device for this type's operations.</summary>
    private const UsbAddressing HostToDeviceVendorDevice = (UsbAddressing)0x40;
    /// <summary>Stores device to host vendor device for this type's operations.</summary>
    private const UsbAddressing DeviceToHostVendorDevice = (UsbAddressing)0xC0;
    /// <summary>Stores host to device class iface for this type's operations.</summary>
    private const UsbAddressing HostToDeviceClassIface = (UsbAddressing)0x21;
    /// <summary>Stores host to device vendor iface for this type's operations.</summary>
    private const UsbAddressing HostToDeviceVendorIface = (UsbAddressing)0x41;

    #endregion

    #region Public Entry Point

    /// <summary>
    /// Detects the USB-serial chip type and applies the UART parameters from
    /// <paramref name="options"/> via the appropriate USB control requests.
    /// </summary>
    /// <param name="connection">The open <see cref="UsbDeviceConnection"/>.</param>
    /// <param name="device">The <see cref="UsbDevice"/> whose chip is to be configured.</param>
    /// <param name="claimedInterface">The interface that was claimed for bulk I/O.</param>
    /// <param name="options">Serial connection options containing UART parameters.</param>
    internal static void Configure(
        UsbDeviceConnection connection,
        UsbDevice device,
        UsbInterface claimedInterface,
        SerialConnectionOptions options)
    {
        if (TryConfigureCdcAcm(connection, device, claimedInterface, options))
        {
            return;
        }

        switch (device.VendorId)
        {
            case VidCp210x:
                ConfigureCp210x(connection, claimedInterface, options);
                break;
            case VidCh340:
                ConfigureCh340(connection, options);
                break;
            case VidFtdi:
                ConfigureFtdi(connection, claimedInterface, options);
                break;
            // Unrecognised chip: raw bulk I/O proceeds with device power-on defaults.
        }
    }

    #endregion

    #region CDC ACM

    /// <summary>Performs the try configure cdc acm operation using the supplied arguments.</summary>
    /// <param name="connection">The connection argument.</param>
    /// <param name="device">The device argument.</param>
    /// <param name="claimedInterface">The claimed interface argument.</param>
    /// <param name="options">The options argument.</param>
    /// <returns>The operation result as bool.</returns>
    private static bool TryConfigureCdcAcm(
        UsbDeviceConnection connection,
        UsbDevice device,
        UsbInterface claimedInterface,
        SerialConnectionOptions options)
    {
        // Detect CDC ACM by the presence of a Communications Device Class (0x02) interface.
        var hasCdc = false;
        for (var i = 0; i < device.InterfaceCount; i++)
        {
            var iface = device.GetInterface(i);
            if (iface is not null && iface.InterfaceClass == UsbClass.Comm)
            {
                hasCdc = true;
                break;
            }
        }

        if (!hasCdc)
        {
            return false;
        }

        // SET_LINE_CODING (0x20): 7-byte structure configures baud rate, stop bits,
        // parity, and data bits in one request.
        var lineCoding = BuildCdcLineCoding(options);
        connection.ControlTransfer(
            HostToDeviceClassIface, 0x20, 0, claimedInterface.Id,
            lineCoding, lineCoding.Length, TimeoutMs);

        // SET_CONTROL_LINE_STATE (0x22): bit 0 = DTR, bit 1 = RTS.
        var lineState = (options.DtrEnable ? 1 : 0) | (options.RtsEnable ? 2 : 0);
        connection.ControlTransfer(
            HostToDeviceClassIface, 0x22, lineState, claimedInterface.Id,
            null, 0, TimeoutMs);

        return true;
    }

    /// <summary>Builds the 7-byte CDC SET_LINE_CODING payload.</summary>
    private static byte[] BuildCdcLineCoding(SerialConnectionOptions options)
    {
        var buf = new byte[7];
        // dwDTERate: 32-bit little-endian baud rate.
        buf[0] = (byte)(options.BaudRate & 0xFF);
        buf[1] = (byte)((options.BaudRate >> 8) & 0xFF);
        buf[2] = (byte)((options.BaudRate >> 16) & 0xFF);
        buf[3] = (byte)((options.BaudRate >> 24) & 0xFF);
        // bCharFormat: 0=1 stop, 1=1.5 stop, 2=2 stop.
        buf[4] = options.StopBits switch
        {
            SerialStopBits.One          => 0,
            SerialStopBits.OnePointFive => 1,
            SerialStopBits.Two          => 2,
            _                           => 0
        };
        // bParityType: 0=None, 1=Odd, 2=Even, 3=Mark, 4=Space.
        buf[5] = options.Parity switch
        {
            SerialParity.None  => 0,
            SerialParity.Odd   => 1,
            SerialParity.Even  => 2,
            SerialParity.Mark  => 3,
            SerialParity.Space => 4,
            _                  => 0
        };
        // bDataBits.
        buf[6] = (byte)options.DataBits;
        return buf;
    }

    #endregion

    #region CP210x (Silicon Labs)

    /// <summary>Performs the configure cp210x operation using the supplied arguments.</summary>
    /// <param name="connection">The connection argument.</param>
    /// <param name="claimedInterface">The claimed interface argument.</param>
    /// <param name="options">The options argument.</param>
    private static void ConfigureCp210x(
        UsbDeviceConnection connection,
        UsbInterface claimedInterface,
        SerialConnectionOptions options)
    {
        var id = claimedInterface.Id;

        // IFC_ENABLE (0x00): wValue=1 enables the UART interface.
        connection.ControlTransfer(HostToDeviceVendorIface, 0x00, 0x0001, id, null, 0, TimeoutMs);

        // SET_BAUDRATE (0x1E): 4-byte little-endian baud rate in the data payload.
        var baudBytes = ToLeBytes32(options.BaudRate);
        connection.ControlTransfer(HostToDeviceVendorIface, 0x1E, 0, id, baudBytes, 4, TimeoutMs);

        // SET_LINE_CTL (0x03): wValue = (data_bits << 8) | (parity << 4) | stop_bits.
        var dataBits = options.DataBits << 8;
        var parity = options.Parity switch
        {
            SerialParity.None  => 0x0000,
            SerialParity.Odd   => 0x0010,
            SerialParity.Even  => 0x0020,
            SerialParity.Mark  => 0x0030,
            SerialParity.Space => 0x0040,
            _                  => 0x0000
        };
        var stop = options.StopBits switch
        {
            SerialStopBits.One          => 0x0000,
            SerialStopBits.OnePointFive => 0x0001,
            SerialStopBits.Two          => 0x0002,
            _                           => 0x0000
        };
        connection.ControlTransfer(
            HostToDeviceVendorIface, 0x03, dataBits | parity | stop, id,
            null, 0, TimeoutMs);

        // SET_MHS (0x07): bits [9:8] = enable mask for RTS/DTR; bits [1:0] = RTS/DTR state.
        var mhs = 0x0300
                  | (options.DtrEnable ? 0x0001 : 0)
                  | (options.RtsEnable ? 0x0002 : 0);
        connection.ControlTransfer(HostToDeviceVendorIface, 0x07, mhs, id, null, 0, TimeoutMs);
    }

    #endregion

    #region CH340 / CH341 (WCH)

    /// <summary>Performs the configure ch340 operation using the supplied arguments.</summary>
    /// <param name="connection">The connection argument.</param>
    /// <param name="options">The options argument.</param>
    private static void ConfigureCh340(
        UsbDeviceConnection connection,
        SerialConnectionOptions options)
    {
        // Handshake: read version then issue a serial-init reset.
        var versionBuf = new byte[2];
        connection.ControlTransfer(DeviceToHostVendorDevice, 0x5F, 0, 0, versionBuf, 2, TimeoutMs);
        connection.ControlTransfer(HostToDeviceVendorDevice, 0xA1, 0, 0, null, 0, TimeoutMs);

        // Set baud rate: write to registers 0x1312 (factor) and 0x0F2C (sub-divisor).
        // Request 0x9A = WRITE_REG: wValue = register address, wIndex = value to write.
        var (val1, val2) = ComputeCh340BaudRegisters(options.BaudRate);
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x9A, 0x1312, val1, null, 0, TimeoutMs);
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x9A, 0x0F2C, val2, null, 0, TimeoutMs);

        // Set line control register 0x2518: data bits, stop bits, parity.
        var lcr = ComputeCh340Lcr(options);
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x9A, 0x2518, lcr, null, 0, TimeoutMs);

        // Set modem control (request 0xA4): CH340 uses inverted DTR/RTS bits.
        // bit 5 = DTR control, bit 6 = RTS control (0 = asserted in CH340 logic).
        var modemCtrl = (~((options.DtrEnable ? 0x20 : 0) | (options.RtsEnable ? 0x40 : 0))) & 0xFF;
        connection.ControlTransfer(HostToDeviceVendorDevice, 0xA4, modemCtrl, 0, null, 0, TimeoutMs);
    }

    /// <summary>
    /// Computes the CH340/CH341 baud rate register values for registers 0x1312 and 0x0F2C.
    /// </summary>
    /// <remarks>
    /// Formula: factor_raw = 1843200 / baud; right-shifted while &gt; 0xFFF (up to 3 shifts of 4 bits),
    /// decrementing the sub-divisor each time. The two-byte register values encode the
    /// pre-loaded timer counter (0x10000 – factor_raw) and the sub-divisor.
    /// </remarks>
    private static (int val1, int val2) ComputeCh340BaudRegisters(int baud)
    {
        const long BaudBase = 1_843_200L;
        var divisor = 3L;
        var factor = BaudBase / Math.Max(1, baud);

        while (factor > 0xFFFL && divisor > 0L)
        {
            factor >>= 4;
            divisor--;
        }

        factor = Math.Clamp(factor, 2L, 0xFFFFL);
        factor = 0x10000L - factor;

        var val1 = (int)((factor & 0xFF00L) | divisor);
        var val2 = (int)((factor & 0x00FFL) << 8);
        return (val1, val2);
    }

    /// <summary>Builds the CH340 line-control register byte for register 0x18 (via 0x2518).</summary>
    private static int ComputeCh340Lcr(SerialConnectionOptions options)
    {
        // Bits [1:0] = word length: 0=5, 1=6, 2=7, 3=8.
        // Bit  [2]   = stop bits: 0=1, 1=2 (or 1.5).
        // Bit  [3]   = parity enable.
        // Bits [5:4] = parity type (when bit 3 is set): 00=odd, 01=even, 10=mark, 11=space.
        var lcr = (options.DataBits - 5) & 0x03;

        if (options.StopBits is SerialStopBits.Two or SerialStopBits.OnePointFive)
        {
            lcr |= 0x04;
        }

        lcr |= options.Parity switch
        {
            SerialParity.Odd   => 0x08,
            SerialParity.Even  => 0x18,
            SerialParity.Mark  => 0x28,
            SerialParity.Space => 0x38,
            _                  => 0x00
        };

        return lcr;
    }

    #endregion

    #region FTDI FT232

    /// <summary>Performs the configure ftdi operation using the supplied arguments.</summary>
    /// <param name="connection">The connection argument.</param>
    /// <param name="claimedInterface">The claimed interface argument.</param>
    /// <param name="options">The options argument.</param>
    private static void ConfigureFtdi(
        UsbDeviceConnection connection,
        UsbInterface claimedInterface,
        SerialConnectionOptions options)
    {
        // FTDI wIndex uses 1-based port number.
        var port = claimedInterface.Id + 1;

        // RESET (request 0x00, wValue=0): purge TX and RX buffers.
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x00, 0x0000, port, null, 0, TimeoutMs);

        // SET_BAUD_RATE (request 0x03): wValue/wIndex encode the fractional baud divisor.
        var (baudWValue, baudWIndex) = ComputeFtdiBaudDivisor(options.BaudRate, port);
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x03, baudWValue, baudWIndex, null, 0, TimeoutMs);

        // SET_DATA (request 0x04): wValue = (stop_bits << 11) | (parity << 8) | data_bits.
        var stop = options.StopBits switch
        {
            SerialStopBits.One          => 0,
            SerialStopBits.OnePointFive => 1,
            SerialStopBits.Two          => 2,
            _                           => 0
        };
        var par = options.Parity switch
        {
            SerialParity.None  => 0,
            SerialParity.Odd   => 1,
            SerialParity.Even  => 2,
            SerialParity.Mark  => 3,
            SerialParity.Space => 4,
            _                  => 0
        };
        var dataWord = (stop << 11) | (par << 8) | options.DataBits;
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x04, dataWord, port, null, 0, TimeoutMs);

        // SET_FLOW_CTRL (request 0x02): bit 0 in wIndex high byte = RTS/CTS enable.
        var flowCtrl = options.Handshake == SerialHandshake.RequestToSend ? 0x01 : 0x00;
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x02, 0x0000, (flowCtrl << 8) | port, null, 0, TimeoutMs);

        // MODEM_CTRL (request 0x01): bits [9:8] = enable mask; bits [1:0] = DTR/RTS state.
        var modem = 0x0300
                    | (options.DtrEnable ? 0x0001 : 0)
                    | (options.RtsEnable ? 0x0002 : 0);
        connection.ControlTransfer(HostToDeviceVendorDevice, 0x01, modem, port, null, 0, TimeoutMs);
    }

    /// <summary>
    /// Computes the FTDI FT232BM fractional baud rate divisor for <paramref name="baud"/>.
    /// </summary>
    /// <remarks>
    /// FT232BM base clock = 3 MHz. The divisor is split across wValue and wIndex:
    /// <list type="bullet">
    ///   <item><description>wValue bits [13:0] = integer divisor.</description></item>
    ///   <item><description>wValue bits [15:14] = fraction code bits [1:0].</description></item>
    ///   <item><description>wIndex bit 8 = fraction code bit [2].</description></item>
    /// </list>
    /// Fraction codes map eighths-of-a-unit to the FTDI encoding table.
    /// </remarks>
    private static (int wValue, int wIndex) ComputeFtdiBaudDivisor(int baud, int port)
    {
        const int BaseClock = 3_000_000;
        // Maps fraction-in-eighths (0–7) → FTDI fractional code.
        ReadOnlySpan<byte> fracEncode = [0, 3, 2, 4, 1, 5, 6, 7];

        var divFull = (double)BaseClock / Math.Max(1, baud);
        var divInt = Math.Max(1, (int)divFull);
        var fracEighths = Math.Clamp((int)Math.Round((divFull - divInt) * 8), 0, 7);

        if (fracEighths == 8) { divInt++; fracEighths = 0; }

        var fracCode = fracEncode[fracEighths];

        // wValue: [15:14] = fracCode[1:0], [13:0] = integer divisor.
        var wValue = ((fracCode & 0x3) << 14) | (divInt & 0x3FFF);

        // wIndex: bit 8 = fracCode[2], bits [7:0] = port.
        var wIndex = ((fracCode >> 2) << 8) | (port & 0xFF);

        return (wValue, wIndex);
    }

    #endregion

    #region Helpers

    /// <summary>Performs the to le bytes32 operation using the supplied arguments.</summary>
    /// <param name="value">The value argument.</param>
    /// <returns>The operation result as byte[].</returns>
    private static byte[] ToLeBytes32(int value) =>
    [
        (byte)(value & 0xFF),
        (byte)((value >> 8) & 0xFF),
        (byte)((value >> 16) & 0xFF),
        (byte)((value >> 24) & 0xFF)
    ];

    #endregion
}
