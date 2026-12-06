using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace UsbPortBar
{
    public class ClusterDef
    {
        public ClusterDef() { Slots = new List<string>(); Columns = 4; }
        public string Id { get; set; }
        public string Name { get; set; }
        public int Columns { get; set; }
        /// <summary>Physical port ids in grid order; "" is an empty gap.</summary>
        public List<string> Slots { get; set; }
    }

    public class PortMeta
    {
        public PortMeta() { UserMax = -1; SeenMax = -1; }
        public string Label { get; set; }
        public int UserMax { get; set; }     // -1 = automatic
        public int SeenMax { get; set; }     // fastest speed class ever seen on this socket
        public bool Hidden { get; set; }
    }

    public class LayoutData
    {
        public LayoutData()
        {
            Clusters = new List<ClusterDef>();
            Ports = new Dictionary<string, PortMeta>(StringComparer.OrdinalIgnoreCase);
            Left = double.NaN; Top = double.NaN;
            Theme = ThemeSystem;
            HighlightChanges = true;
        }
        public const string ThemeSystem = "System", ThemeDark = "Dark", ThemeLight = "Light";
        public List<ClusterDef> Clusters { get; set; }
        public Dictionary<string, PortMeta> Ports { get; set; }
        public bool Initialized { get; set; }
        public bool Expanded { get; set; }
        /// <summary>When not expanded: true = mini (squares only), false = strip (squares with device names).</summary>
        public bool Mini { get; set; }
        /// <summary>Keep the widget above other windows (off by default; toggle in the header or the strip menu).</summary>
        public bool AlwaysOnTop { get; set; }
        public bool ShowHidden { get; set; }
        /// <summary>Blink a socket for 5 seconds when something is plugged in or removed there (on by default).</summary>
        public bool HighlightChanges { get; set; }
        /// <summary>"System" (follow Windows, default), "Dark" or "Light".</summary>
        public string Theme { get; set; }
        public double Left { get; set; }
        public double Top { get; set; }
    }

    /// <summary>Saved in %APPDATA%\MoUsb-PortInfo\layout.json (copied once from the old %APPDATA%\UsbPortBar folder).</summary>
    internal sealed class LayoutStore
    {
        public LayoutData Data = new LayoutData();
        readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MoUsb-PortInfo", "layout.json");
        public string FilePath { get { return path; } }

        public void Load()
        {
            try
            {
                MigrateOldFolder();
                if (!File.Exists(path)) return;
                LayoutData d = Parse(File.ReadAllText(path));
                if (d != null) Data = d;
            }
            catch { /* corrupt file: start fresh, it is rewritten on the next save */ }
        }

        /// <summary>Versions before the rename saved in %APPDATA%\UsbPortBar; copy that layout over once.</summary>
        void MigrateOldFolder()
        {
            string old = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(path)), "MoUsb-PortInfo", "layout.json");
            if (File.Exists(path) || !File.Exists(old)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.Copy(old, path);
        }

        /// <summary>Reads a saved layout and fills in what older files lack. Null for an empty document.</summary>
        public static LayoutData Parse(string json)
        {
            LayoutData d = new JavaScriptSerializer().Deserialize<LayoutData>(json);
            if (d == null) return null;
            if (d.Clusters == null) d.Clusters = new List<ClusterDef>();
            Dictionary<string, PortMeta> ports = new Dictionary<string, PortMeta>(StringComparer.OrdinalIgnoreCase);
            if (d.Ports != null) foreach (KeyValuePair<string, PortMeta> kv in d.Ports) ports[kv.Key] = kv.Value;
            d.Ports = ports;
            foreach (ClusterDef c in d.Clusters) { if (c.Slots == null) c.Slots = new List<string>(); if (c.Columns < 1) c.Columns = 1; }
            d.Theme = NormalizeTheme(d.Theme);
            return d;
        }

        /// <summary>"Dark" or "Light" (any case); everything else, including missing, is "System".</summary>
        public static string NormalizeTheme(string t)
        {
            if (string.Equals(t, LayoutData.ThemeDark, StringComparison.OrdinalIgnoreCase)) return LayoutData.ThemeDark;
            if (string.Equals(t, LayoutData.ThemeLight, StringComparison.OrdinalIgnoreCase)) return LayoutData.ThemeLight;
            return LayoutData.ThemeSystem;
        }

        public string Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(Data));
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        public PortMeta Meta(string id)
        {
            PortMeta m;
            if (!Data.Ports.TryGetValue(id, out m)) { m = new PortMeta(); Data.Ports[id] = m; }
            return m;
        }

        public PortMeta TryMeta(string id)
        {
            PortMeta m;
            return Data.Ports.TryGetValue(id, out m) ? m : null;
        }

        public ClusterDef ClusterOf(string portId)
        {
            return Data.Clusters.FirstOrDefault(c => c.Slots.Any(s => string.Equals(s, portId, StringComparison.OrdinalIgnoreCase)));
        }

        public ClusterDef AddCluster(string name)
        {
            ClusterDef c = new ClusterDef { Id = Guid.NewGuid().ToString("N"), Name = name };
            Data.Clusters.Add(c);
            return c;
        }

        /// <summary>Removes a port from every cluster, leaving a gap so the other ports keep their place.</summary>
        public void Unassign(string portId)
        {
            foreach (ClusterDef c in Data.Clusters)
            {
                for (int i = 0; i < c.Slots.Count; i++)
                    if (string.Equals(c.Slots[i], portId, StringComparison.OrdinalIgnoreCase)) c.Slots[i] = "";
                while (c.Slots.Count > 0 && c.Slots[c.Slots.Count - 1] == "") c.Slots.RemoveAt(c.Slots.Count - 1);
            }
        }

        /// <summary>Puts a port into a cluster slot (index past the end appends).</summary>
        public void Assign(string portId, ClusterDef c, int index)
        {
            Unassign(portId);
            if (index < 0 || index >= c.Slots.Count) c.Slots.Add(portId);
            else c.Slots[index] = portId;
        }

        /// <summary>First run: one cluster per controller with its connectable sockets.</summary>
        public void Initialize(ScanResult r)
        {
            if (Data.Initialized) return;
            foreach (AutoGroup g in r.Groups.Where(x => !x.IsHub))
            {
                List<PhysPort> ports = g.Ports.Where(p => !p.Internal || p.Occupied && !p.Active.IsHub).ToList();
                if (ports.Count == 0) continue;
                string name = g.Title;
                for (int n = 2; Data.Clusters.Any(x => x.Name == name); n++) name = g.Title + " (" + n + ")";
                ClusterDef c = AddCluster(name);
                c.Columns = Math.Min(ports.Count, 4);
                c.Slots.AddRange(ports.Select(p => p.Id));
            }
            Data.Initialized = true;
        }

        /// <summary>Remembers the fastest speed seen per socket; returns true when something changed.</summary>
        public bool RecordSeen(ScanResult r)
        {
            bool changed = false;
            foreach (PhysPort p in r.Ports.Values)
            {
                int s = p.SpeedClass;
                if (s < 3) continue;     // only SuperSpeed sightings refine the estimate
                PortMeta m = Meta(p.Id);
                if (s > m.SeenMax) { m.SeenMax = s; changed = true; }
            }
            return changed;
        }

        /// <summary>
        /// Learn mode: the socket where something was plugged in or removed since the snapshot (port id → signature).
        /// Sockets that already existed win, because a newly plugged hub also brings new, empty sockets. Null when nothing changed.
        /// </summary>
        public static PhysPort FindChanged(Dictionary<string, string> snapshot, ScanResult r)
        {
            foreach (PhysPort p in r.Ports.Values)
            {
                string old;
                if (snapshot.TryGetValue(p.Id, out old) && old != p.Signature) return p;
            }
            return r.Ports.Values.FirstOrDefault(p => !snapshot.ContainsKey(p.Id) && p.Signature != "");
        }

        /// <summary>
        /// Sockets whose content changed since the snapshot (port id → signature): something plugged in, removed or swapped.
        /// A socket that is new since the snapshot counts only when it has a device (a newly plugged hub brings empty sockets).
        /// </summary>
        public static List<string> ChangedPorts(Dictionary<string, string> snapshot, ScanResult r)
        {
            List<string> ids = new List<string>();
            foreach (PhysPort p in r.Ports.Values)
            {
                string old;
                if (snapshot.TryGetValue(p.Id, out old)) { if (old != p.Signature) ids.Add(p.Id); }
                else if (p.Signature != "") ids.Add(p.Id);
            }
            return ids;
        }

        /// <summary>Port id → signature for every socket of a scan, the input of ChangedPorts and FindChanged.</summary>
        public static Dictionary<string, string> Signatures(ScanResult r)
        {
            return r.Ports.ToDictionary(p => p.Key, p => p.Value.Signature, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Applies remembered and user-set maximums to the scan.</summary>
        public void ApplyOverrides(ScanResult r)
        {
            foreach (PhysPort p in r.Ports.Values)
            {
                PortMeta m = TryMeta(p.Id);
                if (m == null) continue;
                if (m.UserMax >= 0) { p.Max = m.UserMax; p.MaxExact = true; p.MaxNote = "set by you"; continue; }
                if (m.SeenMax > p.Max || (m.SeenMax == p.Max && !p.MaxExact))
                {
                    p.Max = m.SeenMax; p.MaxExact = true; p.MaxNote = "seen on this port";
                }
            }
        }
    }

    /// <summary>
    /// Cluster view: how wide the rows of clusters may be. The clusters flow left to right and wrap into rows;
    /// this picks the row width that gives the most "window-like" shape (not one very long strip), within the screen.
    /// </summary>
    internal static class RowLayout
    {
        /// <summary>Total size (width, height) when boxes flow in order into rows no wider than rowWidth.</summary>
        public static double[] Flow(double[] w, double[] h, double rowWidth)
        {
            double cur = 0, rowH = 0, maxW = 0, total = 0;
            for (int i = 0; i < w.Length; i++)
            {
                if (cur > 0 && cur + w[i] > rowWidth) { maxW = Math.Max(maxW, cur); total += rowH; cur = 0; rowH = 0; }
                cur += w[i]; rowH = Math.Max(rowH, h[i]);
            }
            maxW = Math.Max(maxW, cur); total += rowH;
            return new double[] { maxW, total };
        }

        /// <summary>
        /// Row width (in the same units as the box widths) for the best shape. maxWidth is the hard limit (the screen);
        /// extraW/extraH are the fixed header, legend and margins around the clusters; aspect is the wanted width:height.
        /// Never narrower than the widest box unless maxWidth is smaller; the narrowest good shape wins a tie.
        /// </summary>
        public static double PickWidth(double[] w, double[] h, double maxWidth, double extraW, double extraH, double aspect)
        {
            if (w.Length == 0) return maxWidth;
            double widest = w.Max();
            double lo = Math.Min(widest, maxWidth);
            List<double> cands = new List<double>();
            for (int i = 0; i < w.Length; i++)
            {
                double s = 0;
                for (int j = i; j < w.Length; j++)
                {
                    s += w[j];
                    if (s >= lo && s <= maxWidth) cands.Add(s);
                }
            }
            if (cands.Count == 0) return Math.Max(lo, Math.Min(maxWidth, w.Sum()));
            cands.Sort();
            double best = cands[0], bestCost = double.MaxValue;
            foreach (double c in cands)
            {
                double[] sz = Flow(w, h, c);
                double cost = Math.Abs(Math.Log((sz[0] + extraW) / (sz[1] + extraH)) - Math.Log(aspect));
                if (cost < bestCost - 1e-9) { bestCost = cost; best = c; }
            }
            return best;
        }
    }
}
