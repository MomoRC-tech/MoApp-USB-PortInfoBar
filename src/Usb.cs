using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace UsbPortBar
{
    /// <summary>Speed classes: 0 = 1.5 Mbps, 1 = 12 Mbps, 2 = 480 Mbps, 3 = 5 Gbps, 4 = 10 Gbps, 5 = 20 Gbps; -1 = none.</summary>
    internal static class Speed
    {
        static readonly string[] ShortTxt = { "1.5 Mbps", "12 Mbps", "480 Mbps", "5 Gbps", "10 Gbps", "20 Gbps" };
        static readonly string[] MiniTxt = { "1.5M", "12M", "480M", "5G", "10G", "20G" };
        static readonly string[] GenTxt = { "USB 1.x Low Speed", "USB 1.1 Full Speed", "USB 2.0 High Speed",
            "USB 3.2 Gen 1 (SuperSpeed)", "USB 3.2 Gen 2 (SuperSpeed+)", "USB 3.2 Gen 2x2 (SuperSpeed+)" };

        public static string Short(int c) { return c >= 0 && c < 6 ? ShortTxt[c] : "?"; }
        public static string Mini(int c) { return c >= 0 && c < 6 ? MiniTxt[c] : "?"; }
        public static string Gen(int c) { return c >= 0 && c < 6 ? GenTxt[c] : "unknown"; }
        /// <summary>Bar segment (0..4) for a class: 1.5 and 12 Mbps share the first segment.</summary>
        public static int Segment(int c) { return c <= 1 ? 0 : c - 1; }

        /// <summary>
        /// Total link rate in Gbps from a SuperSpeedPlus sublink speed attribute (USB_DEVICE_CAPABILITY_SUPERSPEEDPLUS_SPEED:
        /// exponent in bits 4-5 = b/s, Kb/s, Mb/s, Gb/s; mantissa in bits 16-31) and the lane count. 0 when implausible.
        /// </summary>
        public static double SspGbps(uint attr, int lanes)
        {
            int exp = (int)((attr >> 4) & 3);
            double mant = (attr >> 16) & 0xFFFF;
            double gbps = mant * Math.Pow(1000, exp) / 1e9;
            if (lanes < 1 || lanes > 4 || gbps <= 0 || gbps > 40) return 0;
            return gbps * lanes;
        }
    }

    internal sealed class UsbController
    {
        public string Name, InstanceId, Error;
        public UsbHub RootHub;
        public int MaxGuess = 3;          // speed class guessed for USB 3 root ports
        public bool MaxExact;             // true when known from the controller chip
    }

    internal sealed class UsbHub
    {
        public string Name, InstanceId, Error;
        public int HubType;               // 1 root, 2 USB 2 hub, 3 USB 3 hub (0 unknown)
        public bool IsRoot;
        public UsbController Controller;
        public UsbPort ParentPort;
        public List<UsbPort> Ports = new List<UsbPort>();
    }

    internal sealed class UsbPort
    {
        public UsbHub Hub;
        public int Number;
        public string Key;                // HUBINSTANCEID|n (upper case)
        public bool HasConnectorInfo; public int PortProps; public int CompanionPort; public string CompanionHubId;
        public bool HasV2; public int Protocols; public int V2Flags;
        public int Status = -1; public int RawSpeed = -1; public bool IsHub;
        public ushort Vid, Pid, BcdUsb;
        public Native.DevInfo Dev;
        public UsbHub ChildHub;
        public double SspGbps; public int SspLanes;
        public List<string> Coms = new List<string>();

        public bool UserConnectable { get { return !HasConnectorInfo || (PortProps & 1) != 0; } }
        public bool TypeC { get { return (PortProps & 8) != 0; } }
        public bool SupportsUsb3 { get { return HasV2 && (Protocols & 4) != 0; } }
        public bool Occupied { get { return Status > 0; } }

        public int SpeedClass
        {
            get
            {
                if (Status != 1) return -1;
                if (HasV2 && (V2Flags & 4) != 0) return SspGbps >= 19 ? 5 : 4;
                if (HasV2 && (V2Flags & 1) != 0) return 3;
                if (RawSpeed == 3) return 3;
                if (RawSpeed >= 0 && RawSpeed <= 2) return RawSpeed;
                return -1;
            }
        }

        /// <summary>Highest speed the device says it supports (only known for SuperSpeed-capable devices).</summary>
        public int CapableClass
        {
            get
            {
                int s = SpeedClass;
                if (HasV2 && (V2Flags & 8) != 0) return Math.Max(s, 4);
                if (HasV2 && (V2Flags & 2) != 0) return Math.Max(s, 3);
                return s;
            }
        }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case 0: return "empty";
                    case 1: return "connected";
                    case 2: return "enumeration failed";
                    case 3: return "general failure";
                    case 4: return "overcurrent";
                    case 5: return "not enough power";
                    case 6: return "not enough bandwidth";
                    case 7: return "hubs nested too deep";
                    case 8: return "in legacy hub";
                    case 9: return "enumerating";
                    case 10: return "resetting";
                    default: return "unknown";
                }
            }
        }
    }

    /// <summary>One physical socket: the USB 2 and USB 3 logical ports of a connector merged.</summary>
    internal sealed class PhysPort
    {
        public string Id;
        public List<UsbPort> Members = new List<UsbPort>();
        public UsbPort Active;
        public string GroupId;            // auto group (controller or hub) it belongs to
        public string GroupTitle;
        public AutoGroup Home;
        public int Number;                // port number on its home hub
        public int Max = 2; public bool MaxExact; public string MaxNote = "";
        public bool Internal;             // ACPI says not user-connectable
        public List<UsbHub> ChildHubs = new List<UsbHub>();

        public int SpeedClass { get { return Active == null ? -1 : Active.SpeedClass; } }
        public bool Occupied { get { return Members.Any(m => m.Occupied); } }
        public bool IsError { get { return Active != null && Active.Status > 1; } }

        public string Tag
        {
            get
            {
                if (Members.Any(m => m.TypeC)) return "USB-C";
                if (Members.Any(m => m.SupportsUsb3) || Max >= 3) return "USB 3";
                return "USB 2";
            }
        }

        public string Coms
        {
            get { return Active == null ? "" : string.Join(", ", Active.Coms); }
        }

        public string DeviceName
        {
            get
            {
                if (Active == null || !Active.Occupied) return "";
                if (Active.Status != 1) return Active.StatusText;
                string n = Active.Dev != null ? Active.Dev.BestName : string.Format("Device {0:X4}:{1:X4}", Active.Vid, Active.Pid);
                return n;
            }
        }

        /// <summary>Short device name for the compact strip, COM port first for serial adapters.</summary>
        public string ShortName
        {
            get
            {
                string n = DeviceName;
                if (n.Length == 0) return "";
                if (Active.Status == 1)
                {
                    int dash = n.IndexOf(" - ", StringComparison.Ordinal);
                    if (dash > 3) n = n.Substring(0, dash);
                    string s = Regex.Replace(n, @"\((R|TM|C)\)|\b(USB|Adapter|Device|Composite|Controller|Interface)\b", "", RegexOptions.IgnoreCase);
                    s = Regex.Replace(s, @"\s{2,}", " ").Trim(' ', '-', '·', ',');
                    if (s.Length >= 3) n = s;
                }
                if (Active.Coms.Count > 0) n = Active.Coms[0] + " " + n;
                return n.Length > 18 ? n.Substring(0, 17).TrimEnd() + "…" : n;
            }
        }

        /// <summary>The device could run faster than it does now.</summary>
        public bool SlowerThanCapable
        {
            get { return Active != null && Active.Status == 1 && Active.CapableClass > Active.SpeedClass; }
        }

        /// <summary>Device runs slower than both it and the port could: usually a cable, adapter or hub problem.</summary>
        public bool ShouldWarn
        {
            get { return SlowerThanCapable && Max >= Active.CapableClass; }
        }

        /// <summary>Identity of what is plugged in, for learn mode change detection.</summary>
        public string Signature
        {
            get
            {
                if (Active == null || !Active.Occupied) return "";
                return Active.Status + ":" + (Active.Dev != null ? Active.Dev.InstanceId : Active.Vid + ":" + Active.Pid);
            }
        }
    }

    internal sealed class AutoGroup
    {
        public string Id, Title, Subtitle;
        public bool IsHub;
        public string ParentPortId;
        public int LinkClass = -1;        // hub uplink speed class
        public List<PhysPort> Ports = new List<PhysPort>();
        public List<UsbHub> Hubs = new List<UsbHub>();
        public PhysPort ParentPP;
        public UsbController Controller;
    }

    internal sealed class ScanResult
    {
        public List<UsbController> Controllers = new List<UsbController>();
        public List<AutoGroup> Groups = new List<AutoGroup>();
        public Dictionary<string, PhysPort> Ports = new Dictionary<string, PhysPort>(StringComparer.OrdinalIgnoreCase);
        public DateTime Time = DateTime.Now;
        public int DeviceCount { get { return Ports.Values.Count(p => p.Active != null && p.Active.Status == 1 && !p.Active.IsHub); } }
    }

    internal static class UsbScanner
    {
        static readonly Regex ComRx = new Regex(@"\((COM\d+)\)", RegexOptions.IgnoreCase);

        public static ScanResult Scan()
        {
            ScanResult r = new ScanResult();
            List<Native.DevInfo> all = Native.AllDevices();
            Dictionary<string, Native.DevInfo> byDriver = new Dictionary<string, Native.DevInfo>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Native.DevInfo> byInst = new Dictionary<string, Native.DevInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (Native.DevInfo d in all)
            {
                if (!string.IsNullOrEmpty(d.DriverKey)) byDriver[d.DriverKey] = d;
                if (!string.IsNullOrEmpty(d.InstanceId)) byInst[d.InstanceId] = d;
            }

            // COM ports: attach "COMx" to every ancestor of the serial port node (USB device, composite parent, ...)
            Dictionary<string, List<string>> coms = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (Native.DevInfo d in all)
            {
                Match m = ComRx.Match(d.FriendlyName ?? "");
                if (!m.Success) continue;
                string com = m.Groups[1].Value.ToUpperInvariant();
                string cur = d.InstanceId;
                for (int i = 0; i < 6 && !string.IsNullOrEmpty(cur); i++)
                {
                    List<string> l;
                    if (!coms.TryGetValue(cur, out l)) coms[cur] = l = new List<string>();
                    if (!l.Contains(com)) l.Add(com);
                    Native.DevInfo p;
                    cur = byInst.TryGetValue(cur, out p) ? p.Parent : null;
                }
            }

            foreach (Native.DevInfo hc in Native.Interfaces(Native.GUID_DEVINTERFACE_USB_HOST_CONTROLLER))
            {
                UsbController c = new UsbController();
                c.InstanceId = hc.InstanceId;
                c.Name = ControllerName(hc);
                GuessControllerMax(c, hc);
                using (SafeFileHandle h = Native.Open(hc.InterfacePath))
                {
                    if (h.IsInvalid) { c.Error = "cannot open controller"; r.Controllers.Add(c); continue; }
                    byte[] b = new byte[1024];
                    if (Native.Ioctl(h, Native.IOCTL_USB_GET_ROOT_HUB_NAME, b, false) < 0) { c.Error = "no root hub"; r.Controllers.Add(c); continue; }
                    string rootName = Native.WStr(b, 4, b.Length - 4);
                    c.RootHub = ScanHub(rootName, null, c, byDriver, byInst, coms, 0);
                    c.RootHub.IsRoot = true;
                }
                r.Controllers.Add(c);
            }

            BuildPhysical(r);
            return r;
        }

        static string ControllerName(Native.DevInfo hc)
        {
            string vendor = VendorOf(hc.InstanceId);
            string n = !string.IsNullOrWhiteSpace(hc.FriendlyName) ? hc.FriendlyName : (hc.Description ?? "USB controller");
            n = n.Replace("(Microsoft)", "").Replace("eXtensible Host Controller", "xHCI").Replace("Extensible Host Controller", "xHCI");
            n = Regex.Replace(n, @"\s+-\s+\d+\.\d+\s*", " ").Trim();
            if (n.IndexOf("Compliant", StringComparison.OrdinalIgnoreCase) >= 0 && vendor != null) n = vendor + " xHCI";
            string chip = ChipOf(hc.InstanceId);
            if (chip != null && n.IndexOf(chip, StringComparison.OrdinalIgnoreCase) < 0) n += " · " + chip;
            return n;
        }

        static string VenDev(string inst)
        {
            Match m = Regex.Match(inst ?? "", @"VEN_([0-9A-F]{4})&DEV_([0-9A-F]{4})", RegexOptions.IgnoreCase);
            return m.Success ? (m.Groups[1].Value + ":" + m.Groups[2].Value).ToUpperInvariant() : null;
        }

        static string VendorOf(string inst)
        {
            string vd = VenDev(inst); if (vd == null) return null;
            switch (vd.Substring(0, 4))
            {
                case "8086": return "Intel";
                case "1022": return "AMD";
                case "1106": return "VIA";
                case "1912": return "Renesas";
                case "1B21": return "ASMedia";
                case "1B73": return "Fresco";
                case "104C": return "TI";
                case "1033": return "NEC";
                case "10DE": return "NVIDIA";
                default: return null;
            }
        }

        // Discrete controller chips whose maximum speed is known: VEN:DEV -> (class, name)
        static readonly Dictionary<string, KeyValuePair<int, string>> Chips = new Dictionary<string, KeyValuePair<int, string>>
        {
            { "1106:3483", new KeyValuePair<int, string>(3, "VL805/806") },
            { "1912:0014", new KeyValuePair<int, string>(3, "uPD720201") },
            { "1912:0015", new KeyValuePair<int, string>(3, "uPD720202") },
            { "1033:0194", new KeyValuePair<int, string>(3, "uPD720200") },
            { "1B21:1042", new KeyValuePair<int, string>(3, "ASM1042") },
            { "1B21:1142", new KeyValuePair<int, string>(3, "ASM1042A") },
            { "1B21:1242", new KeyValuePair<int, string>(4, "ASM1142") },
            { "1B21:2142", new KeyValuePair<int, string>(4, "ASM2142/3142") },
            { "1B21:3241", new KeyValuePair<int, string>(5, "ASM3242") },
            { "1B73:1100", new KeyValuePair<int, string>(3, "FL1100") },
            { "1B73:1009", new KeyValuePair<int, string>(3, "FL1009") },
            { "104C:8241", new KeyValuePair<int, string>(3, "TUSB7340") },
        };

        static string ChipOf(string inst)
        {
            string vd = VenDev(inst); KeyValuePair<int, string> k;
            return vd != null && Chips.TryGetValue(vd, out k) ? k.Value : null;
        }

        static void GuessControllerMax(UsbController c, Native.DevInfo hc)
        {
            string vd = VenDev(hc.InstanceId); KeyValuePair<int, string> k;
            if (vd != null && Chips.TryGetValue(vd, out k)) { c.MaxGuess = k.Key; c.MaxExact = true; return; }
            string n = (hc.FriendlyName ?? "") + " " + (hc.Description ?? "");
            if (Regex.IsMatch(n, @"USB\s*3\.(1|2)")) c.MaxGuess = 4;   // e.g. "USB 3.10/3.20 eXtensible Host Controller": most ports 10 Gbps
            else c.MaxGuess = 3;
            c.MaxExact = false;
        }

        static string InstanceFromName(string name)
        {
            string s = name ?? "";
            if (s.StartsWith(@"\\?\") || s.StartsWith(@"\\.\") || s.StartsWith(@"\??\")) s = s.Substring(4);
            int i = s.LastIndexOf("#{", StringComparison.Ordinal);
            if (i > 0) s = s.Substring(0, i);
            return s.Replace('#', '\\').ToUpperInvariant();
        }

        static string ConnName(SafeFileHandle h, uint code, int port)
        {
            byte[] b = new byte[1024];
            BitConverter.GetBytes(port).CopyTo(b, 0);
            if (Native.Ioctl(h, code, b, true) < 0) return null;
            return Native.WStr(b, 8, b.Length - 8);
        }

        static UsbHub ScanHub(string name, UsbPort parent, UsbController ctl,
            Dictionary<string, Native.DevInfo> byDriver, Dictionary<string, Native.DevInfo> byInst,
            Dictionary<string, List<string>> coms, int depth)
        {
            UsbHub hub = new UsbHub { ParentPort = parent, Controller = ctl, InstanceId = InstanceFromName(name) };
            Native.DevInfo hi;
            hub.Name = byInst.TryGetValue(hub.InstanceId, out hi) ? hi.BestName : "USB hub";
            using (SafeFileHandle h = Native.Open(@"\\.\" + name))
            {
                if (h.IsInvalid) { hub.Error = "cannot open hub"; return hub; }
                int ports = 0;
                byte[] b = new byte[512];
                if (Native.Ioctl(h, Native.IOCTL_USB_GET_HUB_INFORMATION_EX, b, false) >= 0)
                {
                    hub.HubType = BitConverter.ToInt32(b, 0);
                    ports = BitConverter.ToUInt16(b, 4);
                }
                if (ports == 0)
                {
                    b = new byte[512];
                    if (Native.Ioctl(h, Native.IOCTL_USB_GET_NODE_INFORMATION, b, true) >= 0) ports = b[6];
                }
                for (int i = 1; i <= ports && i <= 127; i++)
                    hub.Ports.Add(ScanPort(h, hub, i, ctl, byDriver, byInst, coms, depth));
            }
            return hub;
        }

        static UsbPort ScanPort(SafeFileHandle h, UsbHub hub, int i, UsbController ctl,
            Dictionary<string, Native.DevInfo> byDriver, Dictionary<string, Native.DevInfo> byInst,
            Dictionary<string, List<string>> coms, int depth)
        {
            UsbPort p = new UsbPort { Hub = hub, Number = i, Key = hub.InstanceId + "|" + i };

            byte[] b = new byte[1024];
            BitConverter.GetBytes(i).CopyTo(b, 0);
            if (Native.Ioctl(h, Native.IOCTL_USB_GET_PORT_CONNECTOR_PROPERTIES, b, true) >= 0)
            {
                p.HasConnectorInfo = true;
                p.PortProps = BitConverter.ToInt32(b, 8);
                p.CompanionPort = BitConverter.ToUInt16(b, 14);
                string comp = Native.WStr(b, 16, b.Length - 16);
                if (p.CompanionPort != 0 && comp.Length > 0) p.CompanionHubId = InstanceFromName(comp);
            }

            b = new byte[16];
            BitConverter.GetBytes(i).CopyTo(b, 0);
            BitConverter.GetBytes(16).CopyTo(b, 4);
            BitConverter.GetBytes(7).CopyTo(b, 8);        // we understand USB 1.1, 2.0 and 3.x
            if (Native.Ioctl(h, Native.IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX_V2, b, true) >= 0)
            {
                p.HasV2 = true;
                p.Protocols = BitConverter.ToInt32(b, 8);
                p.V2Flags = BitConverter.ToInt32(b, 12);
            }

            b = new byte[35 + 32 * 11];
            BitConverter.GetBytes(i).CopyTo(b, 0);
            if (Native.Ioctl(h, Native.IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX, b, true) >= 0)
            {
                p.BcdUsb = BitConverter.ToUInt16(b, 6);
                p.Vid = BitConverter.ToUInt16(b, 12);
                p.Pid = BitConverter.ToUInt16(b, 14);
                p.RawSpeed = b[23];
                p.IsHub = b[24] != 0;
                p.Status = BitConverter.ToInt32(b, 31);
            }

            if (p.Status == 1)
            {
                string dk = ConnName(h, Native.IOCTL_USB_GET_NODE_CONNECTION_DRIVERKEY_NAME, i);
                Native.DevInfo d;
                if (dk != null && byDriver.TryGetValue(dk, out d))
                {
                    p.Dev = d;
                    List<string> l;
                    if (!p.IsHub && d.InstanceId != null && coms.TryGetValue(d.InstanceId, out l)) p.Coms.AddRange(l);
                }

                if (p.HasV2 && (p.V2Flags & 4) != 0)
                {
                    // USB_NODE_CONNECTION_SUPERSPEEDPLUS_INFORMATION: index, length, rx speed, rx lanes, tx speed, tx lanes
                    b = new byte[24];
                    BitConverter.GetBytes(i).CopyTo(b, 0);
                    BitConverter.GetBytes(24).CopyTo(b, 4);
                    if (Native.Ioctl(h, Native.IOCTL_USB_GET_NODE_CONNECTION_SUPERSPEEDPLUS_INFORMATION, b, true) >= 0)
                    {
                        int lanes = BitConverter.ToInt32(b, 12);
                        double total = Speed.SspGbps(BitConverter.ToUInt32(b, 8), lanes);
                        if (total > 0) { p.SspLanes = lanes; p.SspGbps = total; }
                    }
                }

                if (p.IsHub && depth < 7)
                {
                    string child = ConnName(h, Native.IOCTL_USB_GET_NODE_CONNECTION_NAME, i);
                    if (!string.IsNullOrEmpty(child)) p.ChildHub = ScanHub(child, p, ctl, byDriver, byInst, coms, depth + 1);
                }
            }
            return p;
        }

        // ---------- merge logical ports into physical sockets ----------

        static Dictionary<UsbPort, UsbPort> uf;
        static UsbPort Find(UsbPort p) { UsbPort q = uf[p]; if (q == p) return p; q = Find(q); uf[p] = q; return q; }
        static void Union(UsbPort a, UsbPort b) { UsbPort x = Find(a), y = Find(b); if (x != y) uf[y] = x; }

        static IEnumerable<UsbHub> AllHubs(UsbHub h)
        {
            yield return h;
            foreach (UsbPort p in h.Ports)
                if (p.ChildHub != null) foreach (UsbHub c in AllHubs(p.ChildHub)) yield return c;
        }

        static void BuildPhysical(ScanResult r)
        {
            uf = new Dictionary<UsbPort, UsbPort>();
            Dictionary<string, UsbPort> byKey = new Dictionary<string, UsbPort>(StringComparer.OrdinalIgnoreCase);
            foreach (UsbController c in r.Controllers)
                if (c.RootHub != null)
                    foreach (UsbHub h in AllHubs(c.RootHub))
                        foreach (UsbPort p in h.Ports) { uf[p] = p; byKey[p.Key] = p; }

            // USB 2 and USB 3 halves of a socket name each other as companions (possibly across hubs,
            // e.g. VIA VL805 cards route USB 2 through an on-card hub)
            foreach (UsbPort p in uf.Keys.ToList())
            {
                if (p.CompanionPort == 0 || p.CompanionHubId == null) continue;
                UsbPort q;
                if (byKey.TryGetValue(p.CompanionHubId + "|" + p.CompanionPort, out q)) Union(p, q);
            }

            // Walk the hub tree level by level so the port closest to the controller owns the socket
            Dictionary<UsbPort, PhysPort> phys = new Dictionary<UsbPort, PhysPort>();
            Dictionary<UsbPort, PhysPort> portToPhys = new Dictionary<UsbPort, PhysPort>();
            Dictionary<PhysPort, AutoGroup> hubGroups = new Dictionary<PhysPort, AutoGroup>();
            List<AutoGroup> allGroups = new List<AutoGroup>();
            List<UsbHub> level = r.Controllers.Where(c => c.RootHub != null).Select(c => c.RootHub).ToList();

            while (level.Count > 0)
            {
                List<AutoGroup> levelGroups = new List<AutoGroup>();
                Dictionary<AutoGroup, List<UsbHub>> setHubs = new Dictionary<AutoGroup, List<UsbHub>>();
                foreach (UsbHub hub in level)
                {
                    AutoGroup g;
                    if (hub.ParentPort == null) g = new AutoGroup { Title = hub.Controller.Name, Controller = hub.Controller };
                    else
                    {
                        PhysPort par = portToPhys[hub.ParentPort];
                        if (!hubGroups.TryGetValue(par, out g)) { g = new AutoGroup { IsHub = true, ParentPP = par }; hubGroups[par] = g; }
                    }
                    if (!setHubs.ContainsKey(g)) { setHubs[g] = new List<UsbHub>(); levelGroups.Add(g); }
                    setHubs[g].Add(hub);
                }

                List<UsbHub> next = new List<UsbHub>();
                foreach (AutoGroup g in levelGroups)
                {
                    List<UsbHub> hubs = setHubs[g].OrderByDescending(h => h.HubType == 3 ? 1 : 0).ToList();
                    g.Hubs = hubs;
                    if (g.IsHub)
                    {
                        g.Title = string.Join(" + ", hubs.Select(h => h.Name).Distinct());
                        g.LinkClass = hubs.Max(h => h.ParentPort.SpeedClass);
                    }

                    // Two halves of one external USB 3 hub without companion data: pair ports by number
                    if (hubs.Count == 2 && !hubs[0].Ports.Any(p => hubs[1].Ports.Any(q => Find(p) == Find(q))))
                        foreach (UsbPort p in hubs[0].Ports)
                        {
                            UsbPort q = hubs[1].Ports.FirstOrDefault(x => x.Number == p.Number);
                            if (q != null && !portToPhys.ContainsKey(q)) Union(p, q);
                        }

                    foreach (UsbHub h in hubs)
                        foreach (UsbPort p in h.Ports)
                        {
                            UsbPort root = Find(p);
                            PhysPort pp;
                            if (!phys.TryGetValue(root, out pp)) { pp = new PhysPort { Home = g }; phys[root] = pp; g.Ports.Add(pp); }
                            pp.Members.Add(p);
                            portToPhys[p] = pp;
                            if (p.ChildHub != null) next.Add(p.ChildHub);
                        }
                    allGroups.Add(g);
                }
                level = next;
            }

            foreach (PhysPort pp in phys.Values)
            {
                pp.Id = pp.Members.Select(m => m.Key).OrderBy(k => k, StringComparer.Ordinal).First();
                pp.Active = pp.Members.Where(m => m.Status == 1).OrderByDescending(m => m.SpeedClass).FirstOrDefault()
                         ?? pp.Members.FirstOrDefault(m => m.Status > 1) ?? pp.Members[0];
                pp.Internal = pp.Members.All(m => !m.UserConnectable);
                foreach (UsbPort m in pp.Members) if (m.ChildHub != null) pp.ChildHubs.Add(m.ChildHub);
                List<UsbHub> home = pp.Home.Hubs;
                pp.Number = pp.Members.Where(m => home.Contains(m.Hub)).Select(m => m.Number).DefaultIfEmpty(pp.Members[0].Number).Min();
            }

            foreach (AutoGroup g in allGroups)
            {
                if (g.IsHub)
                {
                    g.Id = "hub:" + g.ParentPP.Id;
                    g.ParentPortId = g.ParentPP.Id;
                    g.Subtitle = Speed.Short(g.LinkClass) + " uplink";
                }
                else g.Id = "ctl:" + g.Controller.InstanceId;
                if (g.Ports.Count == 0) continue;     // e.g. an on-card hub whose ports all belong to root sockets
                r.Groups.Add(g);
                foreach (PhysPort pp in g.Ports)
                {
                    pp.GroupId = g.Id; pp.GroupTitle = g.Title;
                    EstimateMax(pp, g.Hubs, g.ParentPP, g.LinkClass);
                    r.Ports[pp.Id] = pp;
                }
            }
            uf = null;
        }

        static void EstimateMax(PhysPort pp, List<UsbHub> hubs, PhysPort parent, int link)
        {
            bool anyV2 = pp.Members.Any(m => m.HasV2);
            bool usb3 = pp.Members.Any(m => m.SupportsUsb3) || (!anyV2 && pp.Members.Any(m => m.Hub.HubType == 3));
            UsbHub hub = pp.Members[0].Hub;

            if (!usb3)
            {
                bool usb2 = !anyV2 || pp.Members.Any(m => (m.Protocols & 2) != 0);
                pp.Max = usb2 ? 2 : 1; pp.MaxExact = anyV2;
                pp.MaxNote = anyV2 ? "port supports USB 2.0 only" : "no protocol info, assumed USB 2.0";
            }
            else if (parent == null)
            {
                UsbController c = hub.Controller;
                pp.Max = c.MaxGuess; pp.MaxExact = c.MaxExact;
                pp.MaxNote = c.MaxExact ? "from controller chip" : "estimated from controller name";
            }
            else
            {
                // External hub: what the hub itself can do (SuperSpeed / SuperSpeedPlus capable flags on its uplink port)
                int cap = 3;
                foreach (UsbHub h in hubs)
                    if (h.ParentPort != null && h.ParentPort.HasV2 && (h.ParentPort.V2Flags & 8) != 0) cap = 4;
                pp.Max = cap; pp.MaxExact = true; pp.MaxNote = "from hub capabilities";
            }

            if (parent != null && link >= 0 && link < pp.Max)
            {
                pp.Max = link; pp.MaxExact = true;
                pp.MaxNote = "limited by the hub's uplink (" + Speed.Short(link) + ")";
            }

            int now = pp.SpeedClass;
            if (now > pp.Max) { pp.Max = now; pp.MaxExact = true; pp.MaxNote = "seen on this port"; }
        }

        // ---------- details text ----------

        public static string Details(PhysPort pp, string label)
        {
            StringBuilder sb = new StringBuilder();
            UsbPort a = pp.Active;
            sb.AppendLine(label + " · " + pp.Tag + (pp.Internal ? " · internal" : ""));
            if (a != null && a.Occupied)
            {
                sb.AppendLine(pp.DeviceName);
                if (a.Status == 1)
                {
                    sb.AppendLine("Now: " + Speed.Short(a.SpeedClass) + " — " + Speed.Gen(a.SpeedClass));
                    if (pp.SlowerThanCapable) sb.AppendLine("Device can do " + Speed.Short(a.CapableClass) + (pp.Max >= a.CapableClass ? " — check the cable or adapter" : " — this port is slower"));
                }
                else sb.AppendLine("Status: " + a.StatusText);
            }
            else sb.AppendLine("Nothing connected");
            sb.AppendLine("Port max: " + (pp.MaxExact ? "" : "~") + Speed.Short(pp.Max) + " (" + pp.MaxNote + ")");
            if (pp.Coms.Length > 0) sb.AppendLine("Serial: " + pp.Coms);
            if (a != null && a.Status == 1)
            {
                sb.AppendLine(string.Format("VID:PID {0:X4}:{1:X4} · USB {2:X}.{3:X2}", a.Vid, a.Pid, a.BcdUsb >> 8, a.BcdUsb & 0xFF));
                if (a.Dev != null) sb.AppendLine(a.Dev.InstanceId);
            }
            sb.AppendLine("Logical ports: " + string.Join(", ", pp.Members.Select(m =>
                m.Number + (m.HasV2 ? ((m.Protocols & 4) != 0 ? " (USB 3)" : " (USB 2)") : ""))) + " on " + pp.GroupTitle);
            return sb.ToString().TrimEnd();
        }
    }
}
