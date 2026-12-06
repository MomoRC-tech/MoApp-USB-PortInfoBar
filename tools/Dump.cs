using System;
using System.Linq;
namespace UsbPortBar {
  static class DumpMain {
    static void Main() {
      var sw = System.Diagnostics.Stopwatch.StartNew();
      ScanResult r = UsbScanner.Scan();
      Console.WriteLine("scan ms: " + sw.ElapsedMilliseconds);
      foreach (var c in r.Controllers) Console.WriteLine("CTL " + c.Name + " | " + c.InstanceId + " | maxGuess " + c.MaxGuess + (c.MaxExact?" exact":" est") + " " + c.Error);
      foreach (var g in r.Groups) {
        Console.WriteLine("== " + g.Id + " | " + g.Title + " | " + g.Subtitle);
        foreach (var p in g.Ports) {
          Console.WriteLine(string.Format("  [{0}] {1,-6} now={2,-8} max={3}{4,-8} int={5} {6} {7} | {8}",
            string.Join("+", p.Members.Select(m => m.Number + "(st" + m.Status + " sp" + m.RawSpeed + " pr" + m.Protocols + " fl" + m.V2Flags + " pp" + m.PortProps + " c" + m.CompanionPort + ")")),
            p.Tag + " #" + p.Number + " [" + p.ShortName + "]", p.SpeedClass < 0 ? "-" : Speed.Short(p.SpeedClass), p.MaxExact ? "" : "~", Speed.Short(p.Max), p.Internal, p.DeviceName, p.Coms, p.MaxNote));
        }
      }
    }
  }
}

