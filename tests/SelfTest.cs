// Self-tests with synthetic data for the parts that need hardware we don't have (10/20 Gbps links)
// or a person at the PC (learn mode). Run:  powershell -ExecutionPolicy Bypass -File .\test.ps1
using System;
using System.Collections.Generic;
using System.Linq;

namespace UsbPortBar
{
    static class SelfTest
    {
        static int failed, passed;

        static void Check(string name, object got, object want)
        {
            if (Equals(got, want)) { passed++; return; }
            failed++;
            Console.WriteLine("FAIL " + name + ": got " + (got ?? "null") + ", want " + (want ?? "null"));
        }

        // Sublink speed attribute as Windows reports it: exponent in bits 4-5, mantissa in bits 16-31
        static uint Attr(int mantissa, int exponent) { return (uint)(mantissa << 16) | (uint)(exponent << 4); }

        /// <summary>A socket with one logical port. flags &lt; 0 = no EX_V2 data.</summary>
        static PhysPort Port(string id, int status, string inst, int raw, int flags, double ssp)
        {
            UsbPort u = new UsbPort { Key = id, Number = 1, Status = status, RawSpeed = raw, HasV2 = flags >= 0, V2Flags = Math.Max(flags, 0), SspGbps = ssp };
            if (inst != null) u.Dev = new Native.DevInfo { InstanceId = inst };
            PhysPort p = new PhysPort { Id = id, Number = 1 };
            p.Members.Add(u);
            p.Active = u;
            return p;
        }

        static ScanResult Scan(params PhysPort[] ports)
        {
            ScanResult r = new ScanResult();
            foreach (PhysPort p in ports) r.Ports[p.Id] = p;
            return r;
        }

        static Dictionary<string, string> Snapshot(ScanResult r)
        {
            return r.Ports.ToDictionary(p => p.Key, p => p.Value.Signature, StringComparer.OrdinalIgnoreCase);
        }

        static string Id(PhysPort p) { return p == null ? null : p.Id; }

        static int Main()
        {
            // --- SuperSpeedPlus link rate ---
            Check("Gen 2x1 (10 Gb/s, 1 lane)", Speed.SspGbps(Attr(10, 3), 1), 10.0);
            Check("Gen 2x2 (10 Gb/s, 2 lanes)", Speed.SspGbps(Attr(10, 3), 2), 20.0);
            Check("Gen 1x2 (5 Gb/s, 2 lanes)", Speed.SspGbps(Attr(5, 3), 2), 10.0);
            Check("mantissa in Mb/s", Speed.SspGbps(Attr(10000, 2), 1), 10.0);
            Check("lane count 0 rejected", Speed.SspGbps(Attr(10, 3), 0), 0.0);
            Check("absurd rate rejected", Speed.SspGbps(Attr(500, 3), 1), 0.0);
            Check("empty attribute", Speed.SspGbps(0, 1), 0.0);
            Check("other bits ignored", Speed.SspGbps(Attr(10, 3) | 0x0000C0CF, 2), 20.0);

            // --- speed class from the hub driver flags (bit 0 at SS, 1 SS capable, 2 at SS+, 3 SS+ capable) ---
            Check("20 Gbps link", Port("a", 1, "X", 3, 1 | 2 | 4 | 8, 20).SpeedClass, 5);
            Check("10 Gbps link", Port("a", 1, "X", 3, 1 | 2 | 4 | 8, 10).SpeedClass, 4);
            Check("SS+ without lane info", Port("a", 1, "X", 3, 1 | 2 | 4 | 8, 0).SpeedClass, 4);
            Check("5 Gbps link", Port("a", 1, "X", 3, 1 | 2, 0).SpeedClass, 3);
            Check("480 Mbps", Port("a", 1, "X", 2, 0, 0).SpeedClass, 2);
            Check("12 Mbps, no V2 data", Port("a", 1, "X", 1, -1, 0).SpeedClass, 1);
            Check("empty socket", Port("a", 0, null, 0, 0, 0).SpeedClass, -1);
            Check("bar segment 20G", Speed.Segment(5), 4);
            Check("label 20G", Speed.Short(5), "20 Gbps");

            // --- warning: device and socket could both go faster ---
            PhysPort w = Port("a", 1, "X", 3, 1 | 2 | 8, 0);     // 10G-capable device running at 5G
            w.Max = 3; Check("no warning when the 5G socket is the limit", w.ShouldWarn, false);
            w.Max = 4; Check("warning on a 10G socket", w.ShouldWarn, true);
            PhysPort ok = Port("a", 1, "X", 3, 1 | 2 | 4 | 8, 10);
            ok.Max = 4; Check("no warning at full speed", ok.ShouldWarn, false);

            // --- fastest speed seen refines an estimated maximum ---
            LayoutStore st = new LayoutStore();
            PhysPort est = Port("p1", 1, "X", 3, 1 | 2 | 4 | 8, 20); est.Max = 4; est.MaxExact = false;
            PhysPort slow = Port("p2", 1, "Y", 2, 0, 0);
            ScanResult s1 = Scan(est, slow);
            Check("20G sighting recorded", st.RecordSeen(s1), true);
            Check("recording again changes nothing", st.RecordSeen(s1), false);
            Check("USB 2 sightings ignored", st.TryMeta("p2"), null);
            st.ApplyOverrides(s1);
            Check("max raised to 20G", est.Max, 5);
            Check("max now exact", est.MaxExact, true);
            Check("max note", est.MaxNote, "seen on this port");

            PhysPort chip = Port("p1", 1, "X", 3, 1 | 2, 0); chip.Max = 4; chip.MaxExact = true;   // device now at 5G
            ScanResult s2 = Scan(chip);
            st.RecordSeen(s2); st.ApplyOverrides(s2);
            Check("seen 20G kept after a slower device", chip.Max, 5);

            st.Meta("p1").UserMax = 4;
            PhysPort user = Port("p1", 1, "X", 3, 1 | 2, 0); user.Max = 3;
            ScanResult s3 = Scan(user);
            st.ApplyOverrides(s3);
            Check("value set by user wins", user.Max, 4);
            Check("user note", user.MaxNote, "set by you");

            // --- learn mode: which socket changed ---
            ScanResult before = Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV1", 2, 0, 0), Port("C", 0, null, 0, 0, 0));
            Dictionary<string, string> snap = Snapshot(before);
            Check("nothing changed", Id(LayoutStore.FindChanged(snap, before)), null);
            Check("device plugged into C",
                Id(LayoutStore.FindChanged(snap, Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV1", 2, 0, 0), Port("C", 1, "DEV2", 3, 1, 0)))), "C");
            Check("device unplugged from B",
                Id(LayoutStore.FindChanged(snap, Scan(Port("A", 0, null, 0, 0, 0), Port("B", 0, null, 0, 0, 0), Port("C", 0, null, 0, 0, 0)))), "B");
            Check("device swapped on B",
                Id(LayoutStore.FindChanged(snap, Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV9", 2, 0, 0), Port("C", 0, null, 0, 0, 0)))), "B");
            // A hub plugged into A also brings its own (new) sockets, one of them already in use
            Check("hub plugged into A: A wins over the hub's sockets",
                Id(LayoutStore.FindChanged(snap, Scan(Port("H1", 1, "DEV3", 2, 0, 0), Port("H2", 0, null, 0, 0, 0),
                    Port("A", 1, "HUB", 2, 0, 0), Port("B", 1, "DEV1", 2, 0, 0), Port("C", 0, null, 0, 0, 0)))), "A");
            Check("device plugged into a socket that is new",
                Id(LayoutStore.FindChanged(snap, Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV1", 2, 0, 0), Port("C", 0, null, 0, 0, 0),
                    Port("N1", 0, null, 0, 0, 0), Port("N2", 1, "DEV4", 2, 0, 0)))), "N2");
            Check("only new empty sockets: nothing to learn",
                Id(LayoutStore.FindChanged(snap, Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV1", 2, 0, 0), Port("C", 0, null, 0, 0, 0),
                    Port("N1", 0, null, 0, 0, 0)))), null);
            Check("ids match regardless of case",
                Id(LayoutStore.FindChanged(snap, Scan(Port("a", 0, null, 0, 0, 0), Port("b", 1, "DEV1", 2, 0, 0), Port("c", 0, null, 0, 0, 0)))), null);

            // --- theme setting: older layout files have none, unknown values fall back to following Windows ---
            Check("new layout follows Windows", new LayoutData().Theme, "System");
            Check("old layout file without Theme", LayoutStore.Parse("{\"Expanded\":true}").Theme, "System");
            Check("Theme Light kept", LayoutStore.Parse("{\"Theme\":\"Light\"}").Theme, "Light");
            Check("Theme any case", LayoutStore.Parse("{\"Theme\":\"dark\"}").Theme, "Dark");
            Check("unknown Theme", LayoutStore.Parse("{\"Theme\":\"Purple\"}").Theme, "System");
            Check("null Theme", LayoutStore.Parse("{\"Theme\":null}").Theme, "System");

            // --- mini size: old files stay on the strip ---
            Check("old layout file is not mini", LayoutStore.Parse("{\"Expanded\":false}").Mini, false);
            Check("Mini saved and read back", LayoutStore.Parse("{\"Mini\":true}").Mini, true);
            Check("Mini survives a save round trip",
                LayoutStore.Parse(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new LayoutData { Mini = true })).Mini, true);

            // --- blinking: which sockets changed between two scans ---
            Func<ScanResult, string> changed = delegate(ScanResult s) { return string.Join(",", LayoutStore.ChangedPorts(snap, s).OrderBy(x => x)); };
            Check("blink: nothing changed", changed(before), "");
            Check("blink: plugged into C", changed(Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV1", 2, 0, 0), Port("C", 1, "DEV2", 3, 1, 0))), "C");
            Check("blink: unplugged from B", changed(Scan(Port("A", 0, null, 0, 0, 0), Port("B", 0, null, 0, 0, 0), Port("C", 0, null, 0, 0, 0))), "B");
            Check("blink: two changes", changed(Scan(Port("A", 1, "DEV7", 2, 0, 0), Port("B", 0, null, 0, 0, 0), Port("C", 0, null, 0, 0, 0))), "A,B");
            Check("blink: hub plugged into A: A and the hub's busy socket, not its empty ones",
                changed(Scan(Port("H1", 1, "DEV3", 2, 0, 0), Port("H2", 0, null, 0, 0, 0), Port("A", 1, "HUB", 2, 0, 0), Port("B", 1, "DEV1", 2, 0, 0), Port("C", 0, null, 0, 0, 0))), "A,H1");
            Check("blink: sockets that vanish are not flagged", changed(Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV1", 2, 0, 0))), "");
            Check("blink: speed change of the same device is not a plug", changed(Scan(Port("A", 0, null, 0, 0, 0), Port("B", 1, "DEV1", 3, 1, 0), Port("C", 0, null, 0, 0, 0))), "");
            Check("blink: on by default, old files too", LayoutStore.Parse("{\"Expanded\":true}").HighlightChanges, true);
            Check("blink: can be switched off", LayoutStore.Parse("{\"HighlightChanges\":false}").HighlightChanges, false);

            // --- cluster view: rows of clusters ---
            double[] cw = { 930, 490, 490 }, ch = { 430, 300, 300 };
            Check("rows: flow into two rows", string.Join(",", RowLayout.Flow(cw, ch, 980)), "980,730");
            Check("rows: one long row when allowed", string.Join(",", RowLayout.Flow(cw, ch, 5000)), "1910,430");
            Check("rows: a cluster wider than the limit still gets its own row", string.Join(",", RowLayout.Flow(cw, ch, 500)), "930,1030");
            Check("rows: three clusters wrap into two rows on a wide screen", RowLayout.PickWidth(cw, ch, 3000, 20, 110, 1.4), 980.0);
            Check("rows: same on a laptop screen", RowLayout.PickWidth(cw, ch, 1257, 20, 110, 1.4), 980.0);
            Check("rows: small clusters stay in one row", RowLayout.PickWidth(new double[] { 200, 200 }, new double[] { 100, 100 }, 1000, 20, 110, 1.4), 400.0);
            Check("rows: never wider than the screen", RowLayout.PickWidth(new double[] { 930 }, new double[] { 430 }, 700, 20, 110, 1.4), 700.0);
            Check("rows: no clusters", RowLayout.PickWidth(new double[0], new double[0], 800, 20, 110, 1.4), 800.0);
            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }
    }
}
