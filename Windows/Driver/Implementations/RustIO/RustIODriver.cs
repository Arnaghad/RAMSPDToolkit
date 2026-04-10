using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using RAMSPDToolkit.Windows.Driver.Interfaces;

namespace RAMSPDToolkit.Windows.Driver.Implementations.RustIO
{
    internal sealed class RustIODriver : IGenericDriver, IDisposable
    {
        private SafeFileHandle _handle;
        private bool _disposed;

        private const uint FILE_DEVICE_UNKNOWN = 0x00000022;
        private const uint METHOD_BUFFERED = 0;
        private const uint FILE_ANY_ACCESS = 0;

        private static uint CtlCode(uint deviceType, uint function, uint method, uint access)
        {
            return (deviceType << 16) | (access << 14) | (function << 2) | method;
        }

        private static readonly uint IOCTL_READ_MSR = CtlCode(FILE_DEVICE_UNKNOWN, 0x800, METHOD_BUFFERED, FILE_ANY_ACCESS);
        private static readonly uint IOCTL_WRITE_MSR = CtlCode(FILE_DEVICE_UNKNOWN, 0x801, METHOD_BUFFERED, FILE_ANY_ACCESS);
        private static readonly uint IOCTL_READ_PORT_U8 = CtlCode(FILE_DEVICE_UNKNOWN, 0x802, METHOD_BUFFERED, FILE_ANY_ACCESS);
        private static readonly uint IOCTL_WRITE_PORT_U8 = CtlCode(FILE_DEVICE_UNKNOWN, 0x803, METHOD_BUFFERED, FILE_ANY_ACCESS);
        private static readonly uint IOCTL_READ_PORT_U16 = CtlCode(FILE_DEVICE_UNKNOWN, 0x804, METHOD_BUFFERED, FILE_ANY_ACCESS);
        private static readonly uint IOCTL_WRITE_PORT_U16 = CtlCode(FILE_DEVICE_UNKNOWN, 0x805, METHOD_BUFFERED, FILE_ANY_ACCESS);
        private static readonly uint IOCTL_READ_PORT_U32 = CtlCode(FILE_DEVICE_UNKNOWN, 0x806, METHOD_BUFFERED, FILE_ANY_ACCESS);
        private static readonly uint IOCTL_WRITE_PORT_U32 = CtlCode(FILE_DEVICE_UNKNOWN, 0x807, METHOD_BUFFERED, FILE_ANY_ACCESS);

        [StructLayout(LayoutKind.Sequential)]
        private struct PortReqU8
        {
            public ushort Port;
            public byte Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PortReqU16
        {
            public ushort Port;
            public ushort Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PortReqU32
        {
            public ushort Port;
            public uint Value;
        }

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool DeviceIoControl(IntPtr hDevice, uint dwIoControlCode, ref PortReqU8 lpInBuffer, uint nInBufferSize, ref PortReqU8 lpOutBuffer, uint nOutBufferSize, out uint lpBytesReturned, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool DeviceIoControl(IntPtr hDevice, uint dwIoControlCode, ref PortReqU16 lpInBuffer, uint nInBufferSize, ref PortReqU16 lpOutBuffer, uint nOutBufferSize, out uint lpBytesReturned, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool DeviceIoControl(IntPtr hDevice, uint dwIoControlCode, ref PortReqU32 lpInBuffer, uint nInBufferSize, ref PortReqU32 lpOutBuffer, uint nOutBufferSize, out uint lpBytesReturned, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern SafeFileHandle CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr SecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint FILE_SHARE_READ = 1;
        private const uint FILE_SHARE_WRITE = 2;
        private const uint OPEN_EXISTING = 3;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x80;

        public RustIODriver()
        {
        }

        public bool IsOpen => _handle != null && !_handle.IsInvalid && !_handle.IsClosed;

        public bool Load()
        {
            _handle = CreateFile(@"\\?\GLOBALROOT\Device\RustIO", GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, IntPtr.Zero);
            return IsOpen;
        }

        public void Unload()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                if (_handle != null && !_handle.IsClosed)
                {
                    _handle.Close();
                }
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }

        ~RustIODriver()
        {
            Dispose();
        }

        // IGenericDriver IO Ports
        public byte ReadIoPortByte(ushort port)
        {
            PortReqU8 req = new PortReqU8 { Port = port, Value = 0 };
            if (DeviceIoControl(_handle.DangerousGetHandle(), IOCTL_READ_PORT_U8, ref req, 3, ref req, 3, out uint _, IntPtr.Zero))
                return req.Value;
            return 0;
        }

        public ushort ReadIoPortWord(ushort port)
        {
            PortReqU16 req = new PortReqU16 { Port = port, Value = 0 };
            if (DeviceIoControl(_handle.DangerousGetHandle(), IOCTL_READ_PORT_U16, ref req, 4, ref req, 4, out uint _, IntPtr.Zero))
                return req.Value;
            return 0;
        }

        public uint ReadIoPortDword(ushort port)
        {
            PortReqU32 req = new PortReqU32 { Port = port, Value = 0 };
            if (DeviceIoControl(_handle.DangerousGetHandle(), IOCTL_READ_PORT_U32, ref req, 6, ref req, 6, out uint _, IntPtr.Zero))
                return req.Value;
            return 0;
        }

        public bool ReadIoPortByteEx(ushort port, ref byte value) { value = ReadIoPortByte(port); return true; }
        public bool ReadIoPortWordEx(ushort port, ref ushort value) { value = ReadIoPortWord(port); return true; }
        public bool ReadIoPortDwordEx(ushort port, ref uint value) { value = ReadIoPortDword(port); return true; }

        public void WriteIoPortByte(ushort port, byte value)
        {
            PortReqU8 req = new PortReqU8 { Port = port, Value = value };
            DeviceIoControl(_handle.DangerousGetHandle(), IOCTL_WRITE_PORT_U8, ref req, 3, ref req, 0, out uint _, IntPtr.Zero);
        }

        public void WriteIoPortWord(ushort port, ushort value)
        {
            PortReqU16 req = new PortReqU16 { Port = port, Value = value };
            DeviceIoControl(_handle.DangerousGetHandle(), IOCTL_WRITE_PORT_U16, ref req, 4, ref req, 0, out uint _, IntPtr.Zero);
        }

        public void WriteIoPortDword(ushort port, uint value)
        {
            PortReqU32 req = new PortReqU32 { Port = port, Value = value };
            DeviceIoControl(_handle.DangerousGetHandle(), IOCTL_WRITE_PORT_U32, ref req, 6, ref req, 0, out uint _, IntPtr.Zero);
        }

        public bool WriteIoPortByteEx(ushort port, byte value) { WriteIoPortByte(port, value); return true; }
        public bool WriteIoPortWordEx(ushort port, ushort value) { WriteIoPortWord(port, value); return true; }
        public bool WriteIoPortDwordEx(ushort port, uint value) { WriteIoPortDword(port, value); return true; }

        // IGenericDriver PCI
        public byte ReadPciConfigByte(uint pciAddress, byte regAddress)
        {
            uint dw = ReadPciConfigDword(pciAddress, (byte)(regAddress & 0xFC));
            return (byte)(dw >> ((regAddress & 3) * 8));
        }

        public ushort ReadPciConfigWord(uint pciAddress, byte regAddress)
        {
            uint dw = ReadPciConfigDword(pciAddress, (byte)(regAddress & 0xFC));
            return (ushort)(dw >> ((regAddress & 2) * 8));
        }

        public uint ReadPciConfigDword(uint pciAddress, byte regAddress)
        {
            uint addr = 0x80000000 | pciAddress | (regAddress & 0xFCu);
            WriteIoPortDword(0xCF8, addr);
            return ReadIoPortDword(0xCFC);
        }

        public bool ReadPciConfigByteEx(uint pciAddress, uint regAddress, ref byte value) { value = ReadPciConfigByte(pciAddress, (byte)regAddress); return true; }
        public bool ReadPciConfigWordEx(uint pciAddress, uint regAddress, ref ushort value) { value = ReadPciConfigWord(pciAddress, (byte)regAddress); return true; }
        public bool ReadPciConfigDwordEx(uint pciAddress, uint regAddress, ref uint value) { value = ReadPciConfigDword(pciAddress, (byte)regAddress); return true; }

        public void WritePciConfigByte(uint pciAddress, byte regAddress, byte value)
        {
            uint addr = 0x80000000 | pciAddress | (regAddress & 0xFCu);
            uint dw = ReadPciConfigDword(pciAddress, (byte)(regAddress & 0xFCu));
            int shift = (regAddress & 3) * 8;
            dw = (dw & ~(0xFFu << shift)) | ((uint)value << shift);
            WriteIoPortDword(0xCF8, addr);
            WriteIoPortDword(0xCFC, dw);
        }

        public void WritePciConfigWord(uint pciAddress, byte regAddress, ushort value)
        {
            uint addr = 0x80000000 | pciAddress | (regAddress & 0xFCu);
            uint dw = ReadPciConfigDword(pciAddress, (byte)(regAddress & 0xFCu));
            int shift = (regAddress & 2) * 8;
            dw = (dw & ~(0xFFFFu << shift)) | ((uint)value << shift);
            WriteIoPortDword(0xCF8, addr);
            WriteIoPortDword(0xCFC, dw);
        }

        public void WritePciConfigDword(uint pciAddress, byte regAddress, uint value)
        {
            uint addr = 0x80000000 | pciAddress | (regAddress & 0xFCu);
            WriteIoPortDword(0xCF8, addr);
            WriteIoPortDword(0xCFC, value);
        }

        public bool WritePciConfigByteEx(uint pciAddress, uint regAddress, byte value) { WritePciConfigByte(pciAddress, (byte)regAddress, value); return true; }
        public bool WritePciConfigWordEx(uint pciAddress, uint regAddress, ushort value) { WritePciConfigWord(pciAddress, (byte)regAddress, value); return true; }
        public bool WritePciConfigDwordEx(uint pciAddress, uint regAddress, uint value) { WritePciConfigDword(pciAddress, (byte)regAddress, value); return true; }

        public uint FindPciDeviceById(ushort vendorId, ushort deviceId, byte index)
        {
            byte currentIndex = 0;
            for (uint bus = 0; bus <= 255; bus++)
            {
                for (uint dev = 0; dev <= 31; dev++)
                {
                    for (uint func = 0; func <= 7; func++)
                    {
                        uint pciAddress = ((bus & 0xFF) << 8) | ((dev & 0x1F) << 3) | (func & 7);
                        uint id = ReadPciConfigDword(pciAddress, 0x00);
                        if (id == 0xFFFFFFFF)
                            continue;

                        ushort currentVendor = (ushort)(id & 0xFFFF);
                        ushort currentDevice = (ushort)(id >> 16);

                        if (currentVendor == vendorId && currentDevice == deviceId)
                        {
                            if (currentIndex == index)
                                return pciAddress;
                            currentIndex++;
                        }
                    }
                }
            }
            return 0xFFFFFFFF; // PCI_DEVICE_INVALID
        }

        public uint FindPciDeviceByClass(byte baseClass, byte subClass, byte programIf, byte index)
        {
            byte currentIndex = 0;
            for (uint bus = 0; bus <= 255; bus++)
            {
                for (uint dev = 0; dev <= 31; dev++)
                {
                    for (uint func = 0; func <= 7; func++)
                    {
                        uint pciAddress = ((bus & 0xFF) << 8) | ((dev & 0x1F) << 3) | (func & 7);
                        uint id = ReadPciConfigDword(pciAddress, 0x00);
                        if (id == 0xFFFFFFFF)
                            continue;

                        uint classReg = ReadPciConfigDword(pciAddress, 0x08);
                        byte pProgramIf = (byte)((classReg >> 8) & 0xFF);
                        byte pSubClass = (byte)((classReg >> 16) & 0xFF);
                        byte pBaseClass = (byte)((classReg >> 24) & 0xFF);

                        if (pBaseClass == baseClass && pSubClass == subClass && pProgramIf == programIf)
                        {
                            if (currentIndex == index)
                                return pciAddress;
                            currentIndex++;
                        }
                    }
                }
            }
            return 0xFFFFFFFF;
        }

#if _PHYSICAL_MEMORY_SUPPORT
        public unsafe uint ReadPhysicalMemory(UIntPtr address, byte* buffer, uint count, uint unitSize)
        {
            throw new NotImplementedException();
        }
#endif
    }
}
