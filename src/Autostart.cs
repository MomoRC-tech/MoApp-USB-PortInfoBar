using System;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace UsbPortBar
{
    /// <summary>
    /// "Start with Windows": a value in the per-user Run key, so no admin rights are needed.
    /// The registry is the only record of this setting.
    /// </summary>
    internal static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "MoUsb-PortInfo";
        const string LegacyValueName = "UsbPortBar";   // written by versions before the rename

        /// <summary>Full path of the running exe.</summary>
        public static string ExePath { get { return Assembly.GetEntryAssembly().Location; } }

        /// <summary>The command stored in the Run key, or null when there is none.</summary>
        public static string Registered
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k == null ? null : k.GetValue(ValueName) as string;
            }
        }

        /// <summary>On only when the Run value points at this exe. A value for another copy counts as off.</summary>
        public static bool IsEnabled
        {
            get
            {
                try { return PointsHere(Registered); }
                catch (Exception) { return false; }
            }
        }

        /// <summary>True when the registered command is this exe (quotes, case and relative parts ignored).</summary>
        public static bool PointsHere(string registered)
        {
            if (string.IsNullOrWhiteSpace(registered)) return false;
            string p = registered.Trim().Trim('"');
            try { return string.Equals(Path.GetFullPath(p), Path.GetFullPath(ExePath), StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }

        /// <summary>Writes the quoted exe path to the Run key, or removes the value. Returns null or the error message.</summary>
        public static string SetEnabled(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue(ValueName, "\"" + ExePath + "\"", RegistryValueKind.String);
                    else k.DeleteValue(ValueName, false);
                    k.DeleteValue(LegacyValueName, false);
                }
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
