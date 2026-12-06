using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace UsbPortBar
{
    /// <summary>Win32 / SetupAPI / USB hub IOCTL plumbing (same calls Microsoft's USBView uses).</summary>
    internal static class Native
    {
        // ---- USB IOCTL codes: CTL_CODE(FILE_DEVICE_USB=0x22, fn, METHOD_BUFFERED, FILE_ANY_ACCESS)
        public const uint IOCTL_USB_GET_ROOT_HUB_NAME = 0x220408;                        // fn 258 (on HC handle)
        public const uint IOCTL_USB_GET_NODE_INFORMATION = 0x220408;                     // fn 258 (on hub handle)
        public const uint IOCTL_USB_GET_NODE_CONNECTION_NAME = 0x220414;                 // fn 261
        public const uint IOCTL_USB_GET_NODE_CONNECTION_DRIVERKEY_NAME = 0x220420;       // fn 264
        public const uint IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX = 0x220448;       // fn 274
        public const uint IOCTL_USB_GET_HUB_INFORMATION_EX = 0x220454;                   // fn 277
        public const uint IOCTL_USB_GET_PORT_CONNECTOR_PROPERTIES = 0x220458;            // fn 278
        public const uint IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX_V2 = 0x22045C;    // fn 279
        public const uint IOCTL_USB_GET_NODE_CONNECTION_SUPERSPEEDPLUS_INFORMATION = 0x220460; // fn 280

        public static readonly Guid GUID_DEVINTERFACE_USB_HOST_CONTROLLER = new Guid("3ABF6F2D-71C4-462A-8A92-1E6861E6AF27");

        const uint GENERIC_WRITE = 0x40000000;
        const int FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, OPEN_EXISTING = 3;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string name, uint access, int share, IntPtr sec, int disposition, int flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(SafeFileHandle h, uint code, byte[] inBuf, int inSize, byte[] outBuf, int outSize, out int returned, IntPtr overlapped);

        public static SafeFileHandle Open(string path)
        {
            SafeFileHandle h = CreateFile(path, GENERIC_WRITE, FILE_SHARE_WRITE | FILE_SHARE_READ, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            if (h.IsInvalid)
            {
                h.Dispose();
                h = CreateFile(path, 0, FILE_SHARE_WRITE | FILE_SHARE_READ, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            }
            return h;
        }

        /// <summary>Sends buf as input and receives into the same buffer. Returns bytes returned, or -1.</summary>
        public static int Ioctl(SafeFileHandle h, uint code, byte[] buf, bool sendInput)
        {
            int ret;
            bool ok = sendInput
                ? DeviceIoControl(h, code, buf, buf.Length, buf, buf.Length, out ret, IntPtr.Zero)
                : DeviceIoControl(h, code, null, 0, buf, buf.Length, out ret, IntPtr.Zero);
            return ok ? ret : -1;
        }

        public static string WStr(byte[] buf, int offset, int maxBytes)
        {
            if (offset >= buf.Length) return "";
            int len = Math.Min(maxBytes, buf.Length - offset);
            if (len <= 0) return "";
            string s = Encoding.Unicode.GetString(buf, offset, len);
            int z = s.IndexOf('\0');
            return z >= 0 ? s.Substring(0, z) : s;
        }

        // ---- DWM (dark title bar)
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        // ---- SetupAPI
        const int DIGCF_PRESENT = 0x2, DIGCF_ALLCLASSES = 0x4, DIGCF_DEVICEINTERFACE = 0x10;
        const int SPDRP_DEVICEDESC = 0x0, SPDRP_DRIVER = 0x9, SPDRP_MFG = 0xB, SPDRP_FRIENDLYNAME = 0xC;
        static readonly IntPtr INVALID = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVINFO_DATA { public int cbSize; public Guid ClassGuid; public int DevInst; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid InterfaceClassGuid; public int Flags; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        struct DEVPROPKEY { public Guid fmtid; public int pid; }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetClassDevsW")]
        static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, string enumerator, IntPtr hwnd, int flags);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetClassDevsW")]
        static extern IntPtr SetupDiGetClassDevsAll(IntPtr classGuid, string enumerator, IntPtr hwnd, int flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiEnumDeviceInfo(IntPtr set, int index, ref SP_DEVINFO_DATA data);
        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr devInfo, ref Guid g, int index, ref SP_DEVICE_INTERFACE_DATA data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDeviceInterfaceDetailW")]
        static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, int size, out int required, ref SP_DEVINFO_DATA devInfo);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDeviceRegistryPropertyW")]
        static extern bool SetupDiGetDeviceRegistryProperty(IntPtr set, ref SP_DEVINFO_DATA data, int prop, out int regType, byte[] buf, int size, out int required);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDeviceInstanceIdW")]
        static extern bool SetupDiGetDeviceInstanceId(IntPtr set, ref SP_DEVINFO_DATA data, StringBuilder sb, int size, out int required);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDevicePropertyW")]
        static extern bool SetupDiGetDeviceProperty(IntPtr set, ref SP_DEVINFO_DATA data, ref DEVPROPKEY key, out int propType, byte[] buf, int size, out int required, int flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

        // DEVPKEY_Device_BusReportedDeviceDesc: the product string the device reported (cached by Windows, no device wake-up)
        static readonly Guid BusReportedFmt = new Guid("540B947E-8B40-45BC-A8A2-6A0B894CBDA2");
        // DEVPKEY_Device_Parent
        static readonly Guid ParentFmt = new Guid("4340A6C5-93FA-4706-972C-7B648008A5A7");

        public sealed class DevInfo
        {
            public string InstanceId, DriverKey, Description, FriendlyName, BusReported, Manufacturer, InterfacePath, Parent;
            public string BestName
            {
                get
                {
                    if (!string.IsNullOrWhiteSpace(BusReported)) return BusReported.Trim();
                    if (!string.IsNullOrWhiteSpace(FriendlyName)) return FriendlyName.Trim();
                    if (!string.IsNullOrWhiteSpace(Description)) return Description.Trim();
                    return "Unknown device";
                }
            }
        }

        static string RegString(IntPtr set, ref SP_DEVINFO_DATA d, int prop)
        {
            byte[] buf = new byte[1024]; int t, req;
            if (!SetupDiGetDeviceRegistryProperty(set, ref d, prop, out t, buf, buf.Length, out req)) return null;
            return WStr(buf, 0, Math.Min(req, buf.Length));
        }

        static DevInfo Read(IntPtr set, ref SP_DEVINFO_DATA d)
        {
            DevInfo info = new DevInfo();
            StringBuilder sb = new StringBuilder(512); int req;
            if (SetupDiGetDeviceInstanceId(set, ref d, sb, sb.Capacity, out req)) info.InstanceId = sb.ToString();
            info.DriverKey = RegString(set, ref d, SPDRP_DRIVER);
            info.Description = RegString(set, ref d, SPDRP_DEVICEDESC);
            info.FriendlyName = RegString(set, ref d, SPDRP_FRIENDLYNAME);
            info.Manufacturer = RegString(set, ref d, SPDRP_MFG);
            info.BusReported = PropString(set, ref d, BusReportedFmt, 4);
            info.Parent = PropString(set, ref d, ParentFmt, 8);
            return info;
        }

        static string PropString(IntPtr set, ref SP_DEVINFO_DATA d, Guid fmt, int pid)
        {
            DEVPROPKEY key = new DEVPROPKEY { fmtid = fmt, pid = pid };
            byte[] buf = new byte[1024]; int type, req;
            if (!SetupDiGetDeviceProperty(set, ref d, ref key, out type, buf, buf.Length, out req, 0)) return null;
            return WStr(buf, 0, Math.Min(req, buf.Length));
        }

        /// <summary>All present devices (any class).</summary>
        public static List<DevInfo> AllDevices()
        {
            List<DevInfo> list = new List<DevInfo>();
            IntPtr set = SetupDiGetClassDevsAll(IntPtr.Zero, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_ALLCLASSES);
            if (set == INVALID) return list;
            try
            {
                SP_DEVINFO_DATA d = new SP_DEVINFO_DATA(); d.cbSize = Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                for (int i = 0; SetupDiEnumDeviceInfo(set, i, ref d); i++) list.Add(Read(set, ref d));
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return list;
        }

        /// <summary>Present devices exposing a device interface, with the interface path filled in.</summary>
        public static List<DevInfo> Interfaces(Guid iface)
        {
            List<DevInfo> list = new List<DevInfo>();
            IntPtr set = SetupDiGetClassDevs(ref iface, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (set == INVALID) return list;
            try
            {
                SP_DEVICE_INTERFACE_DATA ifd = new SP_DEVICE_INTERFACE_DATA(); ifd.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref iface, i, ref ifd); i++)
                {
                    SP_DEVINFO_DATA d = new SP_DEVINFO_DATA(); d.cbSize = Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                    int req;
                    SetupDiGetDeviceInterfaceDetail(set, ref ifd, IntPtr.Zero, 0, out req, ref d);
                    if (req <= 0) continue;
                    IntPtr mem = Marshal.AllocHGlobal(req);
                    try
                    {
                        Marshal.WriteInt32(mem, IntPtr.Size == 8 ? 8 : 6); // cbSize of SP_DEVICE_INTERFACE_DETAIL_DATA_W
                        if (!SetupDiGetDeviceInterfaceDetail(set, ref ifd, mem, req, out req, ref d)) continue;
                        DevInfo info = Read(set, ref d);
                        info.InterfacePath = Marshal.PtrToStringUni(new IntPtr(mem.ToInt64() + 4));
                        list.Add(info);
                    }
                    finally { Marshal.FreeHGlobal(mem); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return list;
        }
    }
}
