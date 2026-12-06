using System;
using System.IO;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UsbPortBar
{
    // The app logo (256 px PNG, embedded by build.ps1 as resource "logo.png").
    internal static class Logo
    {
        private static ImageSource cached;

        // Returns the frozen logo image, or null when the resource is missing or unreadable. Never throws.
        public static ImageSource Load()
        {
            if (cached != null) return cached;
            try
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
                if (s == null) return null;
                using (s)
                {
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;   // read everything now, so the stream can be closed
                    bi.StreamSource = s;
                    bi.EndInit();
                    bi.Freeze();
                    cached = bi;
                    return cached;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
