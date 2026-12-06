using System;
using System.Reflection;
using System.Threading;
using System.Windows;

// Targeting 4.8 turns on WPF's per-monitor DPI scaling (needs the manifest's PerMonitorV2 too)
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyTitle("MoUsb-PortInfo")]
[assembly: AssemblyProduct("MoUsb-PortInfo")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]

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
