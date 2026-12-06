using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace UsbPortBar
{
    /// <summary>
    /// Settings window opened from the gear button: General (switches), Appearance (theme, size) and About.
    /// Looks like the widget itself (same palette, borderless) and changes apply at once.
    /// </summary>
    internal sealed class SettingsWindow : Window
    {
        public const string AppName = "MoUsb-PortInfo";
        public const string Creator = "MomoRC";
        public const string Year = "2026";
        public const string GitHubUser = "https://github.com/MomoRC-tech";
        public const string Repo = "https://github.com/MomoRC-tech/MoApp-USB-PortInfoBar";

        readonly MainWindow main;
        readonly Border root = new Border { Width = 440 };
        string tab = "General";
        string stateKey;
        string note;

        public SettingsWindow(MainWindow owner)
        {
            main = owner;
            if (owner.IsVisible) Owner = owner;   // (not when the owner was never shown, e.g. offscreen screenshots)
            Title = AppName + " settings";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            ShowInTaskbar = false;
            FontFamily = Th.Font;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Content = root;
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
            Rebuild();
        }

        // ------------------------------------------------------------------ state

        string StateKey()
        {
            LayoutData d = main.Store.Data;
            return Th.IsLight + "|" + d.Theme + "|" + d.Expanded + "|" + d.Mini + "|" + main.Topmost + "|" + d.HighlightChanges + "|" + Autostart.IsEnabled;
        }

        /// <summary>Called by the main window after every render: rebuilds only when a setting was changed elsewhere (menu, theme switch).</summary>
        public void Sync()
        {
            if (StateKey() != stateKey) Rebuild();
        }

        public void Rebuild()
        {
            stateKey = StateKey();
            Topmost = main.Topmost;

            DockPanel dock = new DockPanel { LastChildFill = true };

            // header: title, close
            DockPanel head = new DockPanel { Margin = new Thickness(16, 12, 10, 8), Background = Brushes.Transparent };
            head.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ClickCount == 1) { try { DragMove(); } catch (InvalidOperationException) { } } };
            Border close = IconButton("", "Close (Esc)", delegate { Close(); });
            DockPanel.SetDock(close, Dock.Right);
            head.Children.Add(close);
            head.Children.Add(T("Settings", 15, Th.Text, true));
            DockPanel.SetDock(head, Dock.Top);
            dock.Children.Add(head);

            // tabs
            string[] tabs = { "General", "Appearance", "About" };
            int sel = Array.IndexOf(tabs, tab);
            FrameworkElement seg = Segmented(tabs, sel, delegate(int i) { tab = tabs[i]; note = null; Rebuild(); });
            seg.Margin = new Thickness(16, 0, 16, 10);
            seg.HorizontalAlignment = HorizontalAlignment.Left;
            DockPanel.SetDock(seg, Dock.Top);
            dock.Children.Add(seg);

            StackPanel body = new StackPanel { Margin = new Thickness(16, 0, 16, 16), MinHeight = 300 };
            if (tab == "General") BuildGeneral(body);
            else if (tab == "Appearance") BuildAppearance(body);
            else BuildAbout(body);
            dock.Children.Add(body);

            root.Background = Th.Window;
            root.BorderBrush = Th.Sep;
            root.BorderThickness = new Thickness(1);
            root.CornerRadius = new CornerRadius(10);
            root.Child = dock;
        }

        // ------------------------------------------------------------------ tabs

        void BuildGeneral(StackPanel body)
        {
            LayoutData d = main.Store.Data;
            body.Children.Add(SwitchRow("Always on top", "Keep the widget above other windows.", main.Topmost,
                delegate { main.ToggleTopmost(); Rebuild(); }));
            body.Children.Add(SwitchRow("Start with Windows", "Start " + AppName + " when you sign in. Needs no admin rights.", Autostart.IsEnabled,
                delegate
                {
                    string err = Autostart.SetEnabled(!Autostart.IsEnabled);
                    note = err == null ? null : "Couldn't change start with Windows: " + err;
                    Rebuild();
                }));
            body.Children.Add(SwitchRow("Blink changed sockets", "Highlight a socket for 5 seconds when something is plugged in or removed there.", d.HighlightChanges,
                delegate { main.ToggleHighlight(); Rebuild(); }));
            if (note != null) body.Children.Add(Note(note));
        }

        void BuildAppearance(StackPanel body)
        {
            LayoutData d = main.Store.Data;

            body.Children.Add(Label("Theme"));
            string[] themes = { LayoutData.ThemeSystem, LayoutData.ThemeDark, LayoutData.ThemeLight };
            string[] themeNames = { "System", "Dark", "Light" };
            FrameworkElement ts = Segmented(themeNames, Array.IndexOf(themes, d.Theme), delegate(int i) { main.SetTheme(themes[i]); Rebuild(); });
            ts.HorizontalAlignment = HorizontalAlignment.Left;
            body.Children.Add(ts);
            body.Children.Add(Hint("System follows the Windows light or dark mode and switches live."));

            body.Children.Add(Label("Size"));
            string[] sizes = { "mini", "strip", "full" };
            string[] sizeNames = { "Mini", "Strip", "Cluster view" };
            int cur = d.Expanded ? 2 : d.Mini ? 0 : 1;
            FrameworkElement ss = Segmented(sizeNames, cur, delegate(int i) { main.SetSize(sizes[i]); Rebuild(); });
            ss.HorizontalAlignment = HorizontalAlignment.Left;
            body.Children.Add(ss);
            body.Children.Add(Hint("Mini shows squares only, Strip adds the device names, Cluster view shows one card per socket. You can also switch with the three buttons on the bar."));
        }

        void BuildAbout(StackPanel body)
        {
            StackPanel top = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 14) };
            ImageSource logo = Logo.Load();
            if (logo != null) top.Children.Add(new Image { Source = logo, Width = 88, Height = 88, HorizontalAlignment = HorizontalAlignment.Center });
            TextBlock name = T(AppName, 20, Th.Text, true);
            name.HorizontalAlignment = HorizontalAlignment.Center; name.Margin = new Thickness(0, 8, 0, 2);
            top.Children.Add(name);
            TextBlock tag = T("Which USB device sits in which socket, and how fast.", 12, Th.Text2, false);
            tag.HorizontalAlignment = HorizontalAlignment.Center;
            top.Children.Add(tag);
            body.Children.Add(top);

            body.Children.Add(InfoRow("Version", T(VersionText(), 12.5, Th.Text, false)));
            body.Children.Add(InfoRow("Creator", Link(Creator, GitHubUser)));
            body.Children.Add(InfoRow("Copyright", T("© " + Year + " " + Creator, 12.5, Th.Text, false)));
            body.Children.Add(InfoRow("Website", Link("github.com/MomoRC-tech/MoApp-USB-PortInfoBar", Repo)));
            body.Children.Add(InfoRow("Problems", Link("Report on GitHub", Repo + "/issues")));
            StackPanel file = new StackPanel();
            TextBlock path = T(ShownPath(), 11.5, Th.Text, false); path.TextWrapping = TextWrapping.Wrap;
            file.Children.Add(path);
            file.Children.Add(Link("Open folder", null, delegate { OpenFolder(); }));
            body.Children.Add(InfoRow("Settings file", file));
            TextBlock sys = T(SystemText(), 12, Th.Text2, false); sys.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(InfoRow("System", sys));

            Border copy = TextButton("Copy info", "Copy the version and system details, for a bug report", delegate
            {
                try { Clipboard.SetText(InfoText()); note = "Copied to the clipboard."; }
                catch (Exception ex) { note = "Couldn't copy: " + ex.Message; }
                Rebuild();
            });
            copy.HorizontalAlignment = HorizontalAlignment.Left; copy.Margin = new Thickness(0, 10, 0, 0);
            body.Children.Add(copy);
            if (note != null) body.Children.Add(Note(note));
        }

        // ------------------------------------------------------------------ about data

        static string VersionText()
        {
            Version v = Assembly.GetExecutingAssembly().GetName().Version;
            return v == null ? "unknown" : v.Major + "." + v.Minor + "." + v.Build;
        }

        /// <summary>"Windows 11 25H2 (build 26300)" from the registry; Environment.OSVersion lies without a compatibility manifest.</summary>
        static string SystemText()
        {
            string fx;
            try { fx = RuntimeInformation.FrameworkDescription; } catch (Exception) { fx = ".NET Framework " + Environment.Version; }
            string os = "Windows";
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    int build; int.TryParse(Convert.ToString(k.GetValue("CurrentBuildNumber")), out build);
                    string disp = Convert.ToString(k.GetValue("DisplayVersion"));
                    os = build >= 22000 ? "Windows 11" : "Windows 10";
                    if (!string.IsNullOrEmpty(disp)) os += " " + disp;
                    os += " (build " + build + ")";
                }
            }
            catch (Exception) { os = "Windows " + Environment.OSVersion.Version; }
            return os + " · " + fx;
        }

        /// <summary>Settings path for display: %APPDATA% instead of the user's folder name.</summary>
        internal static string PathLabel;
        string ShownPath()
        {
            if (PathLabel != null) return PathLabel;
            string full = main.Store.FilePath;
            string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return full.StartsWith(appdata, StringComparison.OrdinalIgnoreCase) ? "%APPDATA%" + full.Substring(appdata.Length) : full;
        }
        string InfoText()
        {
            return AppName + " " + VersionText() + Environment.NewLine + SystemText() + Environment.NewLine
                + "Settings: " + main.Store.FilePath + Environment.NewLine + Repo;
        }

        void OpenFolder()
        {
            try { Process.Start("explorer.exe", "\"" + System.IO.Path.GetDirectoryName(main.Store.FilePath) + "\""); }
            catch (Exception ex) { note = "Couldn't open the folder: " + ex.Message; Rebuild(); }
        }

        static void OpenUrl(string url)
        {
            try { Process.Start(url); } catch (Exception) { /* no browser: nothing to do */ }
        }

        // ------------------------------------------------------------------ building blocks

        static TextBlock T(string text, double size, Brush brush, bool bold)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = brush, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
        }

        static TextBlock Label(string text)
        {
            TextBlock t = T(text, 12, Th.Text2, false);
            t.Margin = new Thickness(0, 6, 0, 6);
            return t;
        }

        static TextBlock Hint(string text)
        {
            TextBlock t = T(text, 11.5, Th.Muted, false);
            t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 6, 0, 10);
            return t;
        }

        static TextBlock Note(string text)
        {
            TextBlock t = T(text, 12, Th.Warn, false);
            t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 10, 0, 0);
            return t;
        }

        static FrameworkElement InfoRow(string label, FrameworkElement value)
        {
            Grid g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock l = T(label, 12, Th.Text2, false);
            g.Children.Add(l);
            Grid.SetColumn(value, 1);
            g.Children.Add(value);
            return g;
        }

        /// <summary>A link-looking text; opens the url, or runs the action when there is no url.</summary>
        static TextBlock Link(string text, string url, Action action = null)
        {
            TextBlock t = T(text, 12.5, Th.Accent, false);
            t.Cursor = Cursors.Hand;
            if (url != null) t.ToolTip = url;
            t.MouseEnter += delegate { t.TextDecorations = TextDecorations.Underline; };
            t.MouseLeave += delegate { t.TextDecorations = null; };
            t.MouseLeftButtonUp += delegate { if (url != null) OpenUrl(url); else if (action != null) action(); };
            return t;
        }

        /// <summary>Title and description on the left, an on/off switch on the right; the whole row is clickable.</summary>
        static FrameworkElement SwitchRow(string title, string desc, bool on, Action toggle)
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 14), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel left = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
            left.Children.Add(T(title, 13.5, Th.Text, false));
            TextBlock d = T(desc, 11.5, Th.Text2, false); d.TextWrapping = TextWrapping.Wrap; d.Margin = new Thickness(0, 2, 0, 0);
            left.Children.Add(d);
            g.Children.Add(left);
            FrameworkElement sw = Switch(on);
            sw.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(sw, 1);
            g.Children.Add(sw);
            g.MouseLeftButtonUp += delegate { toggle(); };
            return g;
        }

        static FrameworkElement Switch(bool on)
        {
            Border track = new Border
            {
                Width = 38, Height = 20, CornerRadius = new CornerRadius(10),
                Background = on ? Th.Accent : Th.CardBorder
            };
            track.Child = new Ellipse
            {
                Width = 14, Height = 14, Margin = new Thickness(3), Fill = on ? Th.OnFill : Th.Text2,
                HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center
            };
            return track;
        }

        /// <summary>A row of exclusive choices; the selected one is filled.</summary>
        static FrameworkElement Segmented(string[] labels, int selected, Action<int> pick)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i; bool on = i == selected;
                TextBlock t = T(labels[i], 12.5, on ? Th.OnFill : Th.Text, false);
                Border b = new Border { Child = t, Padding = new Thickness(13, 5, 13, 5), CornerRadius = new CornerRadius(5),
                    Background = on ? Th.Accent : Brushes.Transparent, Cursor = Cursors.Hand };
                if (!on)
                {
                    b.MouseEnter += delegate { b.Background = Th.Card; };
                    b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
                }
                b.MouseLeftButtonUp += delegate { if (!on) pick(idx); };
                sp.Children.Add(b);
            }
            return new Border { Background = Th.Hover, CornerRadius = new CornerRadius(7), Padding = new Thickness(2), Child = sp };
        }

        static Border IconButton(string glyph, string tip, Action click)
        {
            TextBlock t = new TextBlock { Text = glyph, FontSize = 13, Foreground = Th.Text, VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets") };
            Border b = new Border { Child = t, Padding = new Thickness(8, 5, 8, 5), CornerRadius = new CornerRadius(5), Background = Brushes.Transparent, ToolTip = tip, Cursor = Cursors.Hand };
            b.MouseEnter += delegate { b.Background = Th.Hover; };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            b.MouseLeftButtonUp += delegate { click(); };
            return b;
        }

        static Border TextButton(string text, string tip, Action click)
        {
            Border b = new Border { Child = T(text, 12.5, Th.Text, false), Padding = new Thickness(14, 6, 14, 6), CornerRadius = new CornerRadius(6),
                Background = Th.Hover, BorderBrush = Th.Sep, BorderThickness = new Thickness(1), ToolTip = tip, Cursor = Cursors.Hand };
            b.MouseEnter += delegate { b.Background = Th.Card; };
            b.MouseLeave += delegate { b.Background = Th.Hover; };
            b.MouseLeftButtonUp += delegate { click(); };
            return b;
        }
    }
}
