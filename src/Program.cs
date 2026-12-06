using System;
using System.Reflection;
using System.Threading;
using System.Windows;

// Targeting 4.8 turns on WPF's per-monitor DPI scaling (needs the manifest's PerMonitorV2 too)

namespace UsbPortBar
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex m = new Mutex(true, "MoUsb-PortInfo.SingleInstance", out created))
            {
                if (!created) return;   // already running
                Application app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                app.Run(new MainWindow());
            }
        }
    }
}
