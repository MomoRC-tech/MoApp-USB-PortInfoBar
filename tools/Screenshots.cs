// Renders the README screenshots (mini, strip, cluster view, and a hero image with all three) for both themes.
// Uses a synthetic scan, so no real devices appear; it never shows or closes the app window and never saves your layout.
// Run:  powershell -ExecutionPolicy Bypass -File .\tools\make-screenshots.ps1
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace UsbPortBar
{
    static class Screenshots
    {
        const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

        static PhysPort P(string id, int num, int status, string name, int raw, int flags, double ssp, int max, bool exact)
        {
            UsbPort u = new UsbPort { Key = id, Number = num, Status = status, RawSpeed = raw, HasV2 = flags >= 0, V2Flags = Math.Max(flags, 0), SspGbps = ssp, Protocols = max >= 3 ? 4 : 2 };
            if (name != null) u.Dev = new Native.DevInfo { InstanceId = "USB\\" + id, BusReported = name };
            PhysPort p = new PhysPort { Id = id, Number = num, Max = max, MaxExact = exact, MaxNote = exact ? "known" : "estimated", GroupTitle = "test" };
            p.Members.Add(u); p.Active = u;
            return p;
        }

        static ScanResult Synthetic()
        {
            ScanResult r = new ScanResult();
            AutoGroup amd = new AutoGroup { Id = "G1", Title = "AMD USB 3.10 xHCI" };
            PhysPort p1 = P("A1", 1, 1, "Logitech USB Receiver", 1, 0, 0, 3, false);
            PhysPort p2 = P("A2", 2, 1, "CP2102 USB to UART Bridge Controller", 2, 0, 0, 2, true); p2.Active.Coms.Add("COM5");
            PhysPort p3 = P("A3", 3, 1, "SanDisk Extreme Pro", 3, 1 | 2, 0, 4, false);
            PhysPort p4 = P("A4", 4, 1, "Samsung Portable SSD T7", 3, 1 | 2 | 4 | 8, 10, 4, true);
            p4.Active.HasConnectorInfo = true; p4.Active.PortProps = 1 | 8;
            PhysPort p5 = P("A5", 5, 1, "WD_BLACK P40 Game Drive", 3, 1 | 2 | 4 | 8, 20, 5, true);
            PhysPort p6 = P("A6", 6, 1, "Kingston DataTraveler", 3, 1 | 2 | 8, 0, 4, true);     // warn
            PhysPort p7 = P("A7", 7, 5, null, 0, 0, 0, 3, false);                                // not enough power
            PhysPort p8 = P("A8", 8, 0, null, 0, 0, 0, 3, false);                                // empty
            PhysPort p9 = P("A9", 9, 1, "Generic USB2.0 Hub", 2, 0, 0, 2, true); p9.Active.IsHub = true;
            amd.Ports.AddRange(new[] { p1, p2, p3, p4, p5, p6, p7, p8, p9 });
            AutoGroup via = new AutoGroup { Id = "G2", Title = "VIA VL805 USB 3.0" };
            PhysPort v1 = P("V1", 1, 1, "Logitech BRIO Webcam", 2, 0, 0, 3, true);
            PhysPort v2 = P("V2", 2, 0, null, 0, 0, 0, 3, true);
            via.Ports.AddRange(new[] { v1, v2 });
            AutoGroup hub = new AutoGroup { Id = "H1", Title = "Generic USB Hub", Subtitle = "4 ports Â· 480 Mbps", IsHub = true, ParentPortId = "A9" };
            PhysPort h1 = P("H1", 1, 1, "USB Keyboard", 1, 0, 0, 2, true);
            PhysPort h2 = P("H2", 2, 0, null, 0, 0, 0, 2, true);
            hub.Ports.AddRange(new[] { h1, h2 });
            r.Groups.Add(amd); r.Groups.Add(via); r.Groups.Add(hub);
            foreach (AutoGroup g in r.Groups) foreach (PhysPort p in g.Ports) { p.Home = g; r.Ports[p.Id] = p; }
            return r;
        }

        static void Pump()
        {
            for (int i = 0; i < 5; i++)
                Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
        }

        static void Snap(FrameworkElement e, Brush desk, string file, int delayMs = 0)
        {
            Border host = new Border { Background = desk, Padding = new Thickness(16), Child = e };
            Window w = new Window { WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Left = -30000, Top = -30000,
                SizeToContent = SizeToContent.WidthAndHeight, Content = host, FontFamily = Th.Font, UseLayoutRounding = true };
            TextOptions.SetTextFormattingMode(w, TextFormattingMode.Display);
            w.Show(); Pump();
            double s = 1.5;
            RenderTargetBitmap bmp = new RenderTargetBitmap((int)Math.Ceiling(host.ActualWidth * s), (int)Math.Ceiling(host.ActualHeight * s), 96 * s, 96 * s, PixelFormats.Pbgra32);
            bmp.Render(host);
            PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
            using (FileStream fs = File.Create(file)) enc.Save(fs);
            w.Close();
            Console.WriteLine(file + " " + bmp.PixelWidth + "x" + bmp.PixelHeight);
        }


        /// <summary>Renders a window's content offscreen (the window itself has transparent corners and its own background).</summary>
        static void SnapWindow(Window w, string file)
        {
            w.Left = -30000; w.Top = -30000; w.ShowActivated = false;
            w.Show(); Pump();
            FrameworkElement c = (FrameworkElement)w.Content;
            double s = 1.5;
            RenderTargetBitmap bmp = new RenderTargetBitmap((int)Math.Ceiling(c.ActualWidth * s), (int)Math.Ceiling(c.ActualHeight * s), 96 * s, 96 * s, PixelFormats.Pbgra32);
            bmp.Render(c);
            PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
            using (FileStream fs = File.Create(file)) enc.Save(fs);
            w.Close();
            Console.WriteLine(file + " " + bmp.PixelWidth + "x" + bmp.PixelHeight);
        }
        [STAThread]
        static void Main(string[] args)
        {
            string outDir = args[0];
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            MainWindow mw = new MainWindow();   // never shown or closed, so it never saves
            LayoutStore ls = new LayoutStore();
            typeof(LayoutStore).GetField("path", NP).SetValue(ls, Path.Combine(outDir, "layout.json"));
            typeof(MainWindow).GetField("store", NP).SetValue(mw, ls);
            ScanResult r = Synthetic();
            ls.Initialize(r); ls.ApplyOverrides(r);
            ls.Data.Clusters[0].Name = "Front panel";
            ls.Data.Clusters[0].Slots.Insert(4, "");
            typeof(MainWindow).GetField("scan", NP).SetValue(mw, r);
            typeof(MainWindow).GetField("status", NP).SetValue(mw, "9 devices Â· 12:34:56");
            MethodInfo apply = typeof(MainWindow).GetMethod("ApplyTheme", NP);
            MethodInfo strip = typeof(MainWindow).GetMethod("BuildStrip", NP);
            MethodInfo exp = typeof(MainWindow).GetMethod("BuildExpanded", NP);
            FieldInfo flash = typeof(MainWindow).GetField("flash", NP), armed = typeof(MainWindow).GetField("learnArmed", NP);
            Brush desk = new SolidColorBrush(Color.FromRgb(0x4A, 0x5D, 0x75));
            foreach (string theme in new[] { "Dark", "Light" })
            {
                ls.Data.Theme = theme; apply.Invoke(mw, null);
                string t = theme.ToLowerInvariant();
                Snap((FrameworkElement)strip.Invoke(mw, new object[] { true }), desk, Path.Combine(outDir, "mini-" + t + ".png"));
                Snap((FrameworkElement)strip.Invoke(mw, new object[] { false }), desk, Path.Combine(outDir, "strip-" + t + ".png"));
                flash.SetValue(mw, "Learned: Port 3 â†’ Front panel");
                Snap((FrameworkElement)exp.Invoke(mw, null), desk, Path.Combine(outDir, "expanded-" + t + ".png"));
                // hero: all three sizes under each other
                StackPanel hero = new StackPanel();
                hero.Children.Add((FrameworkElement)strip.Invoke(mw, new object[] { true }));
                FrameworkElement s2 = (FrameworkElement)strip.Invoke(mw, new object[] { false }); s2.Margin = new Thickness(0, 14, 0, 0); hero.Children.Add(s2);
                FrameworkElement e2 = (FrameworkElement)exp.Invoke(mw, null); e2.Margin = new Thickness(0, 14, 0, 0); e2.HorizontalAlignment = HorizontalAlignment.Left; hero.Children.Add(e2);
                Snap(hero, desk, Path.Combine(outDir, "hero-" + t + ".png"));
                // blink: two sockets changed just now; the ring pulses, so wait for the first peak (450 ms)
                Dictionary<string, DateTime> blink = (Dictionary<string, DateTime>)typeof(MainWindow).GetField("blinkUntil", NP).GetValue(mw);
                blink["A3"] = DateTime.Now.AddSeconds(5); blink["V2"] = DateTime.Now.AddSeconds(5);
                StackPanel bl = new StackPanel();
                bl.Children.Add((FrameworkElement)strip.Invoke(mw, new object[] { true }));
                FrameworkElement e3 = (FrameworkElement)exp.Invoke(mw, null); e3.Margin = new Thickness(0, 14, 0, 0); e3.HorizontalAlignment = HorizontalAlignment.Left; bl.Children.Add(e3);
                Snap(bl, desk, Path.Combine(outDir, "blink-" + t + ".png"), 450);
                blink.Clear();
                // settings window, one image per tab
                foreach (string tabName in new[] { "General", "Appearance", "About" })
                {
                    SettingsWindow.PathLabel = @"%APPDATA%\MoUsb-PortInfo\layout.json";
                    SettingsWindow sw = new SettingsWindow(mw);
                    typeof(SettingsWindow).GetField("tab", NP).SetValue(sw, tabName);
                    typeof(SettingsWindow).GetMethod("Rebuild").Invoke(sw, null);
                    SnapWindow(sw, Path.Combine(outDir, "settings-" + tabName.ToLowerInvariant() + "-" + t + ".png"));
                }
                flash.SetValue(mw, null); armed.SetValue(mw, true);
                Snap((FrameworkElement)exp.Invoke(mw, null), desk, Path.Combine(outDir, "learn-" + t + ".png"));
                armed.SetValue(mw, false);
            }
            // System mode resolves from the registry
            ls.Data.Theme = "System"; apply.Invoke(mw, null);
            Console.WriteLine("System -> light=" + Th.IsLight + " (registry AppsUseLightTheme)");
        }
    }
}
