using System;
using System.Reflection;
using System.Threading;
using System.Windows;

// Targeting 4.8 turns on WPF's per-monitor DPI scaling (needs the manifest's PerMonitorV2 too)
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyTitle("USB Port Bar")]
[assembly: AssemblyProduct("USB Port Bar")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]

namespace UsbPortBar
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex m = new Mutex(true, "UsbPortBar.SingleInstance", out created))
            {
                if (!created) return;   // already running
                Application app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                app.Run(new MainWindow());
            }
        }
    }
}
