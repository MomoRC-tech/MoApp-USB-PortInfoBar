using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace UsbPortBar
{
    /// <summary>
    /// Colour palette. Two palettes (dark, light), one active. Views read these fields every time they are built,
    /// so after Apply() a full Render() uses the new palette everywhere.
    /// </summary>
    internal static class Th
    {
        static SolidColorBrush B(uint argb)
        {
            SolidColorBrush b = new SolidColorBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
            b.Freeze(); return b;
        }
        public static Brush Window, Cluster, Card, CardBorder, Text, Text2, Muted, Sep, Warn, Error, ComBg, ComFg, Accent, Hover, Pill, OnFill;
        public static readonly Brush Transparent = Brushes.Transparent;
        static Brush[] Speeds;
        public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static bool IsLight { get; private set; }

        static Th() { Apply(false); }

        public static void Apply(bool light)
        {
            IsLight = light;
            if (!light)
            {
                // Bright shades so text on cards reaches WCAG AA (>= 4.5:1); strip digits are dark on these fills
                Window = B(0xF51E1F22); Cluster = B(0xFF2A2B2F); Card = B(0xFF323438); CardBorder = B(0xFF46484E);
                Text = B(0xFFF1F1F1); Text2 = B(0xFFA6A8AD); Muted = B(0xFF9A9DA3); Sep = B(0xFF46484E);
                Warn = B(0xFFF2C94C); Error = B(0xFFF07A73); ComBg = B(0xFF3B3566); ComFg = B(0xFFCBC3FF);
                Accent = B(0xFF5FAEF2); Hover = B(0xFF3A3C41); Pill = B(0xE61E1F22); OnFill = B(0xFF1E1F22);
                Speeds = new Brush[] { B(0xFFB9BCC1), B(0xFFB9BCC1), B(0xFFF2A23A), B(0xFF5FAEF2), B(0xFF3FC495), B(0xFFA99CFF) };
            }
            else
            {
                // Same hues, darker shades where they are used as text on white cards (WCAG AA >= 4.5:1)
                Window = B(0xF5F3F4F6); Cluster = B(0xFFE8EAEE); Card = B(0xFFFFFFFF); CardBorder = B(0xFFC4C8CF);
                Text = B(0xFF1B1C1F); Text2 = B(0xFF4F535A); Muted = B(0xFF62666D); Sep = B(0xFFCDD0D6);
                Warn = B(0xFF866300); Error = B(0xFFC3352C); ComBg = B(0xFFE6E1FF); ComFg = B(0xFF4A3DA6);
                Accent = B(0xFF0F62C2); Hover = B(0xFFDFE2E7); Pill = B(0xEBF7F8FA); OnFill = B(0xFFFFFFFF);
                Speeds = new Brush[] { B(0xFF676B72), B(0xFF676B72), B(0xFFB45E00), B(0xFF1F6FC4), B(0xFF0B7754), B(0xFF6650D4) };
            }
        }

        /// <summary>Windows "app mode": HKCU\...\Themes\Personalize, AppsUseLightTheme (1 = light, missing = dark).</summary>
        public static bool SystemUsesLight()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 1;
                }
            }
            catch (Exception) { return false; }
        }

        public static Brush SpeedBrush(int c) { return c >= 0 && c < 6 ? Speeds[c] : Muted; }
    }

    /// <summary>A port slot as shown on screen.</summary>
    internal sealed class ViewSlot
    {
        public string PortId;             // null for a gap
        public PhysPort Port;             // null when not present in the current scan
        public int Index;                 // index in the user cluster's slot list
    }

    internal sealed class ViewCluster
    {
        public string Title, Sub;
        public ClusterDef Def;            // null for automatic clusters
        public AutoGroup Auto;
        public bool Dashed;
        public int Columns;
        public List<ViewSlot> Slots = new List<ViewSlot>();
    }

    internal sealed class MainWindow : Window
    {
        const double CardW = 146, CardH = 86, Sq = 30;

        readonly LayoutStore store = new LayoutStore();
        internal LayoutStore Store { get { return store; } }
        SettingsWindow settingsWin;
        readonly Border root = new Border();
        ScanResult scan;
        string status = "Scanning…";
        bool scanning, pending;
        readonly DispatcherTimer debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        readonly DispatcherTimer learnPoll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };

        // Learn mode: armed = waiting for a slot click; waiting = slot chosen, waiting for a plug/unplug
        bool learnArmed, learnWaiting;
        ClusterDef learnCluster; int learnIndex;
        Dictionary<string, string> learnSnapshot;
        string flash;

        // Sockets that changed (plug / unplug) blink until the stored time
        const double HighlightSeconds = 5;
        readonly Dictionary<string, DateTime> blinkUntil = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        readonly DispatcherTimer blinkEnd = new DispatcherTimer();
        Dictionary<string, string> lastSignatures;

        public MainWindow()
        {
            Title = "MoUsb-PortInfo";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            FontFamily = Th.Font;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            store.Load();
            ApplyTheme();
            Topmost = store.Data.AlwaysOnTop;
            if (!double.IsNaN(store.Data.Left)) { Left = store.Data.Left; Top = store.Data.Top; }
            else WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Content = root;

            debounce.Tick += delegate { debounce.Stop(); Refresh(); };
            learnPoll.Tick += delegate { Refresh(); };
            blinkEnd.Tick += delegate { blinkEnd.Stop(); PruneBlinks(); Render(); ScheduleBlinkEnd(); };
            SourceInitialized += delegate
            {
                HwndSource src = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
                src.AddHook(WndProc);
            };
            Loaded += delegate { Render(); Refresh(); };
            SizeChanged += delegate { Dispatcher.BeginInvoke(new Action(ClampToScreen), DispatcherPriority.Background); };
            LocationChanged += delegate { store.Data.Left = Left; store.Data.Top = Top; };
            Closing += delegate { store.Save(); };
            KeyDown += OnKey;
        }

        IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x0219) { debounce.Stop(); debounce.Start(); }   // WM_DEVICECHANGE
            else if (msg == 0x001A && lParam != IntPtr.Zero && store.Data.Theme == LayoutData.ThemeSystem   // WM_SETTINGCHANGE
                && Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
                Dispatcher.BeginInvoke(new Action(delegate { bool was = Th.IsLight; ApplyTheme(); if (Th.IsLight != was) Render(); }));
            return IntPtr.Zero;
        }

        // ------------------------------------------------------------------ theme

        /// <summary>Activates the palette for the saved Theme setting ("System" follows Windows' app mode).</summary>
        void ApplyTheme()
        {
            string t = store.Data.Theme;
            Th.Apply(t == LayoutData.ThemeLight || (t != LayoutData.ThemeDark && Th.SystemUsesLight()));
        }

        internal void SetTheme(string theme)
        {
            store.Data.Theme = theme;
            ApplyTheme();
            SaveLayout();
            Render();
        }

        MenuItem ThemeMenu()
        {
            MenuItem m = new MenuItem { Header = "Theme" };
            foreach (string t in new[] { LayoutData.ThemeSystem, LayoutData.ThemeDark, LayoutData.ThemeLight })
            {
                string choice = t;
                MenuItem mi = Item(t == LayoutData.ThemeSystem ? "System (follow Windows)" : t, delegate { SetTheme(choice); });
                mi.IsChecked = store.Data.Theme == t;
                m.Items.Add(mi);
            }
            return m;
        }

        void OnKey(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && (learnArmed || learnWaiting)) { StopLearn(null); e.Handled = true; }
            else if (e.Key == Key.F5) { Refresh(); e.Handled = true; }
        }

        // ------------------------------------------------------------------ scanning

        async void Refresh()
        {
            if (scanning) { pending = true; return; }
            scanning = true;
            try
            {
                ScanResult r = await Task.Run(() => UsbScanner.Scan());
                bool dirty = !store.Data.Initialized;
                store.Initialize(r);
                dirty |= store.RecordSeen(r);
                store.ApplyOverrides(r);
                if (learnWaiting) dirty |= CheckLearn(r);
                // blink the sockets that changed since the last scan (not on the first scan)
                if (lastSignatures != null && store.Data.HighlightChanges)
                    foreach (string id in LayoutStore.ChangedPorts(lastSignatures, r)) blinkUntil[id] = DateTime.Now.AddSeconds(HighlightSeconds);
                lastSignatures = LayoutStore.Signatures(r);
                ScheduleBlinkEnd();
                scan = r;
                status = r.DeviceCount + (r.DeviceCount == 1 ? " device" : " devices") + " · " + r.Time.ToString("HH:mm:ss");
                if (dirty) SaveLayout();
            }
            catch (Exception ex) { status = "Scan failed: " + ex.Message; }
            finally { scanning = false; }
            Render();
            if (pending) { pending = false; Refresh(); }
        }

        // ------------------------------------------------------------------ blinking sockets

        void PruneBlinks()
        {
            DateTime now = DateTime.Now;
            foreach (string id in blinkUntil.Where(kv => kv.Value <= now).Select(kv => kv.Key).ToList()) blinkUntil.Remove(id);
        }

        /// <summary>Re-renders once the earliest blink is over, so the highlight is removed.</summary>
        void ScheduleBlinkEnd()
        {
            PruneBlinks();
            blinkEnd.Stop();
            if (blinkUntil.Count == 0) return;
            TimeSpan wait = blinkUntil.Values.Min() - DateTime.Now + TimeSpan.FromMilliseconds(80);
            blinkEnd.Interval = wait < TimeSpan.FromMilliseconds(50) ? TimeSpan.FromMilliseconds(50) : wait;
            blinkEnd.Start();
        }

        /// <summary>Puts a pulsing ring over a socket's square or card while it is blinking.</summary>
        void AddBlink(Grid host, string portId, double radius)
        {
            DateTime until;
            if (portId == null || !blinkUntil.TryGetValue(portId, out until)) return;
            TimeSpan left = until - DateTime.Now;
            if (left <= TimeSpan.Zero) return;
            Color c = ((SolidColorBrush)Th.Text).Color;
            Border ring = new Border
            {
                BorderBrush = Th.Text, BorderThickness = new Thickness(2.5), CornerRadius = new CornerRadius(radius),
                Background = new SolidColorBrush(Color.FromArgb(0x5A, c.R, c.G, c.B)), IsHitTestVisible = false, Opacity = 0
            };
            host.Children.Add(ring);
            ring.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation
            {
                From = 0.1, To = 1, Duration = TimeSpan.FromMilliseconds(450), AutoReverse = true,
                RepeatBehavior = new RepeatBehavior(left), FillBehavior = FillBehavior.Stop
            });
        }

        internal void ToggleHighlight()
        {
            store.Data.HighlightChanges = !store.Data.HighlightChanges;
            if (!store.Data.HighlightChanges) { blinkUntil.Clear(); blinkEnd.Stop(); }
            SaveLayout(); Render();
        }

        MenuItem HighlightItem()
        {
            MenuItem m = Item("Blink changed sockets", delegate { ToggleHighlight(); });
            m.IsChecked = store.Data.HighlightChanges;
            return m;
        }

        void SaveLayout()
        {
            string err = store.Save();
            if (err != null) flash = "Couldn't save layout: " + err;
        }

        // ------------------------------------------------------------------ learn mode

        void StartLearn()
        {
            if (!store.Data.Expanded) store.Data.Expanded = true;
            learnArmed = true; learnWaiting = false; flash = null;
            Render();
        }

        void ChooseLearnSlot(ClusterDef c, int index)
        {
            learnArmed = false; learnWaiting = true;
            learnCluster = c; learnIndex = index;
            learnSnapshot = scan == null ? new Dictionary<string, string>() : scan.Ports.ToDictionary(p => p.Key, p => p.Value.Signature, StringComparer.OrdinalIgnoreCase);
            learnPoll.Start();
            Render();
        }

        void StopLearn(string message)
        {
            learnArmed = learnWaiting = false; learnPoll.Stop(); flash = message;
            Render();
        }

        bool CheckLearn(ScanResult r)
        {
            PhysPort hit = LayoutStore.FindChanged(learnSnapshot, r);
            if (hit == null) return false;
            store.Assign(hit.Id, learnCluster, learnIndex);
            learnArmed = learnWaiting = false; learnPoll.Stop();
            flash = "Learned: " + LabelOf(hit) + " → " + learnCluster.Name;
            return true;
        }

        // ------------------------------------------------------------------ view model

        string LabelOf(PhysPort p)
        {
            PortMeta m = store.TryMeta(p.Id);
            return m != null && !string.IsNullOrWhiteSpace(m.Label) ? m.Label : "Port " + p.Number;
        }

        string LabelOf(string id)
        {
            PhysPort p;
            if (scan != null && scan.Ports.TryGetValue(id, out p)) return LabelOf(p);
            PortMeta m = store.TryMeta(id);
            return m != null && !string.IsNullOrWhiteSpace(m.Label) ? m.Label : "Port";
        }

        bool IsHidden(string id)
        {
            PortMeta m = store.TryMeta(id);
            return m != null && m.Hidden && !store.Data.ShowHidden;
        }

        List<ViewCluster> BuildView()
        {
            List<ViewCluster> list = new List<ViewCluster>();
            if (scan == null) return list;
            HashSet<string> assigned = new HashSet<string>(store.Data.Clusters.SelectMany(c => c.Slots).Where(s => s != ""), StringComparer.OrdinalIgnoreCase);

            foreach (ClusterDef c in store.Data.Clusters)
            {
                ViewCluster v = new ViewCluster { Title = c.Name, Def = c, Columns = Math.Max(1, c.Columns) };
                for (int i = 0; i < c.Slots.Count; i++)
                {
                    string id = c.Slots[i];
                    ViewSlot s = new ViewSlot { Index = i };
                    if (id != "" && !IsHidden(id))
                    {
                        s.PortId = id;
                        PhysPort p; if (scan.Ports.TryGetValue(id, out p)) s.Port = p;
                    }
                    v.Slots.Add(s);
                }
                list.Add(v);
            }

            foreach (AutoGroup g in scan.Groups.Where(x => x.IsHub))
            {
                List<PhysPort> ports = g.Ports.Where(p => !assigned.Contains(p.Id) && !IsHidden(p.Id)).ToList();
                if (ports.Count == 0) continue;
                ViewCluster v = new ViewCluster { Title = g.Title, Auto = g, Dashed = true, Columns = Math.Min(ports.Count, 4) };
                v.Sub = "on " + LabelOf(g.ParentPortId) + " · " + g.Subtitle;
                foreach (PhysPort p in ports) v.Slots.Add(new ViewSlot { PortId = p.Id, Port = p, Index = -1 });
                list.Add(v);
            }

            foreach (AutoGroup g in scan.Groups.Where(x => !x.IsHub))
            {
                List<PhysPort> ports = g.Ports.Where(p => !assigned.Contains(p.Id) && !IsHidden(p.Id)
                    && (store.Data.ShowHidden || !p.Internal || (p.Occupied && !p.Active.IsHub))).ToList();
                if (ports.Count == 0) continue;
                ViewCluster v = new ViewCluster { Title = "Unsorted · " + g.Title, Auto = g, Dashed = true, Columns = Math.Min(ports.Count, 4) };
                foreach (PhysPort p in ports) v.Slots.Add(new ViewSlot { PortId = p.Id, Port = p, Index = -1 });
                list.Add(v);
            }
            return list;
        }

        // ------------------------------------------------------------------ rendering

        void Render()
        {
            root.Child = store.Data.Expanded ? BuildExpanded() : BuildStrip(store.Data.Mini);
            if (settingsWin != null) settingsWin.Sync();
        }

        static TextBlock T(string text, double size, Brush brush, bool bold)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = brush, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
        }

        // ---------- compact strip (B) with slanted device names; mini = the same without the names, smaller

        FrameworkElement BuildStrip(bool mini)
        {
            StackPanel bar = new StackPanel { Orientation = Orientation.Horizontal };
            List<KeyValuePair<FrameworkElement, string>> labels = new List<KeyValuePair<FrameworkElement, string>>();
            List<ViewCluster> view = BuildView();
            bool first = true;
            foreach (ViewCluster v in view)
            {
                List<ViewSlot> slots = v.Slots.Where(s => s.PortId != null).ToList();
                if (slots.Count == 0) continue;
                if (!first) bar.Children.Add(new Border { Width = 1, Background = Th.Sep, Margin = mini ? new Thickness(6, 2, 6, 2) : new Thickness(10, 3, 10, 3) });
                first = false;
                TextBlock name = T(Abbrev(v), mini ? 10.5 : 12, Th.Text2, false);
                name.VerticalAlignment = VerticalAlignment.Center; name.Margin = new Thickness(2, 0, mini ? 4 : 6, 0);
                name.ToolTip = v.Title;
                bar.Children.Add(name);
                foreach (ViewSlot s in slots)
                {
                    FrameworkElement sq = Square(s, mini);
                    bar.Children.Add(sq);
                    if (!mini && s.Port != null && s.Port.Occupied) labels.Add(new KeyValuePair<FrameworkElement, string>(sq, s.Port.ShortName));
                }
            }
            if (view.Count == 0 || first) bar.Children.Add(T(status, mini ? 10.5 : 12, Th.Text2, false));
            bar.Children.Add(new Border { Width = 1, Background = Th.Sep, Margin = mini ? new Thickness(6, 2, 6, 2) : new Thickness(10, 3, 10, 3) });
            bar.Children.Add(ViewSwitch(mini));
            bar.Children.Add(GearButton(mini));

            Border barBox = new Border
            {
                Background = Th.Window, BorderBrush = Th.Sep, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(mini ? 7 : 9),
                Padding = mini ? new Thickness(7, 4, 7, 4) : new Thickness(10, 6, 10, 6), Child = bar, HorizontalAlignment = HorizontalAlignment.Left,
                ToolTip = mini ? "Hover a square for details · click for device names · drag to move · right-click for options"
                               : "Click to open · drag to move · right-click for options"
            };
            barBox.MouseLeftButtonDown += BarMouseDown;
            barBox.ContextMenu = StripMenu();
            if (mini) return barBox;

            // Slanted names below each occupied square
            Canvas canvas = new Canvas { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left };
            double maxH = 0;
            List<KeyValuePair<FrameworkElement, FrameworkElement>> pairs = new List<KeyValuePair<FrameworkElement, FrameworkElement>>();
            foreach (KeyValuePair<FrameworkElement, string> kv in labels)
            {
                Border pill = new Border
                {
                    Background = Th.Pill, CornerRadius = new CornerRadius(3), Padding = new Thickness(5, 1, 5, 2),
                    Child = T(kv.Value, 11.5, Th.Text, false), RenderTransform = new RotateTransform(45)
                };
                pill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double a = 45 * Math.PI / 180;
                maxH = Math.Max(maxH, pill.DesiredSize.Width * Math.Sin(a) + pill.DesiredSize.Height * Math.Cos(a));
                canvas.Children.Add(pill);
                pairs.Add(new KeyValuePair<FrameworkElement, FrameworkElement>(kv.Key, pill));
            }
            canvas.Height = labels.Count > 0 ? maxH + 6 : 0;

            StackPanel stack = new StackPanel();
            stack.Children.Add(barBox);
            stack.Children.Add(canvas);
            stack.Loaded += delegate
            {
                double right = barBox.ActualWidth;
                foreach (KeyValuePair<FrameworkElement, FrameworkElement> kv in pairs)
                {
                    Point pt = kv.Key.TranslatePoint(new Point(Sq / 2 - 2, 0), canvas);
                    Canvas.SetLeft(kv.Value, pt.X); Canvas.SetTop(kv.Value, 4);
                    double a = 45 * Math.PI / 180;
                    right = Math.Max(right, pt.X + kv.Value.DesiredSize.Width * Math.Cos(a) + 4);
                }
                canvas.Width = right;
            };
            return stack;
        }

        static string Abbrev(ViewCluster v)
        {
            string t = v.Def != null ? v.Def.Name : (v.Auto != null && v.Auto.IsHub ? "Hub" : v.Title.Replace("Unsorted · ", ""));
            t = (t ?? "").Trim();
            if (t.Length > 10 && t.IndexOf(' ') > 1) t = t.Substring(0, t.IndexOf(' '));
            return t.Length > 10 ? t.Substring(0, 9).TrimEnd() + "…" : t;
        }

        FrameworkElement Square(ViewSlot s, bool mini)
        {
            PhysPort p = s.Port;
            double fs = mini ? 10.5 : 12;
            Grid g = new Grid { Width = mini ? 22 : Sq, Height = mini ? 18 : 26, Margin = new Thickness(mini ? 2 : 3, 0, mini ? 2 : 3, 0) };
            string num = p != null ? p.Number.ToString() : "·";
            PortMeta m = store.TryMeta(s.PortId);
            if (m != null && !string.IsNullOrWhiteSpace(m.Label)) num = m.Label.Trim().Length <= 3 ? m.Label.Trim() : num;
            if (p == null || !p.Occupied)
            {
                g.Children.Add(new Rectangle { Stroke = Th.Muted, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 2 }, RadiusX = mini ? 4 : 5, RadiusY = mini ? 4 : 5 });
                TextBlock t = T(num, fs, Th.Muted, false);
                t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
                g.Children.Add(t);
            }
            else
            {
                Brush fill = p.IsError ? Th.Error : Th.SpeedBrush(p.SpeedClass);
                Border b = new Border { Background = fill, CornerRadius = new CornerRadius(mini ? 4 : 5) };
                if (p.ShouldWarn) { b.BorderBrush = Th.Warn; b.BorderThickness = new Thickness(mini ? 1.5 : 2); }
                TextBlock t = T(num, fs, Th.OnFill, true);
                t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
                b.Child = t;
                g.Children.Add(b);
            }
            AddBlink(g, s.PortId, mini ? 4 : 5);
            g.ToolTip = p != null ? UsbScanner.Details(p, LabelOf(p)) : LabelOf(s.PortId) + " — not present";
            ToolTipService.SetInitialShowDelay(g, 150);
            return g;
        }

        void BarMouseDown(object sender, MouseButtonEventArgs e)
        {
            double l = Left, t = Top;
            try { DragMove(); } catch (InvalidOperationException) { }
            if (Math.Abs(Left - l) < 3 && Math.Abs(Top - t) < 3)
            {
                // a click steps up one size: mini -> strip -> cluster view
                if (store.Data.Mini) store.Data.Mini = false; else store.Data.Expanded = true;
                Render(); SaveLayout();
            }
        }

        /// <summary>Sets the widget size: "mini" (squares only), "strip" (squares with names) or "full" (cluster view).</summary>
        internal void SetSize(string size)
        {
            store.Data.Expanded = size == "full";
            store.Data.Mini = size == "mini";
            SaveLayout(); Render();
        }

        /// <summary>Three small buttons (mini, strip, cluster view); the active one is filled.</summary>
        FrameworkElement ViewSwitch(bool compact)
        {
            int cur = store.Data.Expanded ? 2 : store.Data.Mini ? 0 : 1;
            string[] sizes = { "mini", "strip", "full" };
            string[] tips = { "Mini: squares only", "Strip: squares with device names", "Cluster view: one card per socket" };
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < 3; i++)
            {
                int idx = i; bool on = i == cur;
                Border seg = new Border
                {
                    Width = compact ? 22 : 26, Height = compact ? 18 : 22, CornerRadius = new CornerRadius(4), Cursor = Cursors.Hand,
                    Background = on ? Th.Accent : Th.Transparent, ToolTip = tips[i], Child = ViewGlyph(i, on ? Th.OnFill : Th.Text2)
                };
                if (!on)
                {
                    seg.MouseEnter += delegate { seg.Background = Th.Card; };
                    seg.MouseLeave += delegate { seg.Background = Th.Transparent; };
                }
                seg.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
                seg.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (idx != cur) SetSize(sizes[idx]); };
                sp.Children.Add(seg);
            }
            return new Border { Background = Th.Hover, CornerRadius = new CornerRadius(6), Padding = new Thickness(1), Child = sp,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(compact ? 4 : 6, 0, 2, 0) };
        }

        /// <summary>12x12 picture of a size: mini = three small squares, strip = squares over a name line, full = 2x2 cards.</summary>
        static FrameworkElement ViewGlyph(int kind, Brush b)
        {
            Canvas c = new Canvas { Width = 12, Height = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Action<double, double, double, double> box = delegate(double x, double y, double w, double h)
            {
                Rectangle r = new Rectangle { Width = w, Height = h, Fill = b, RadiusX = 0.8, RadiusY = 0.8 };
                Canvas.SetLeft(r, x); Canvas.SetTop(r, y); c.Children.Add(r);
            };
            if (kind == 0) { box(0.5, 4.5, 3, 3); box(4.5, 4.5, 3, 3); box(8.5, 4.5, 3, 3); }
            else if (kind == 1) { box(0.5, 1.5, 3, 3); box(4.5, 1.5, 3, 3); box(8.5, 1.5, 3, 3); box(0.5, 7, 11, 1.6); box(2.5, 9.6, 7, 1.4); }
            else { box(0.5, 0.5, 5, 5); box(6.5, 0.5, 5, 5); box(0.5, 6.5, 5, 5); box(6.5, 6.5, 5, 5); }
            return c;
        }

        /// <summary>Gear button that opens the settings window.</summary>
        FrameworkElement GearButton(bool compact)
        {
            TextBlock t = new TextBlock { Text = "", FontSize = compact ? 12 : 13, Foreground = Th.Text2, VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets") };
            Border b = new Border { Child = t, Width = compact ? 22 : 28, Height = compact ? 18 : 24, CornerRadius = new CornerRadius(5), Background = Th.Transparent,
                ToolTip = "Settings and About", Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 0) };
            b.MouseEnter += delegate { b.Background = Th.Hover; t.Foreground = Th.Text; };
            b.MouseLeave += delegate { b.Background = Th.Transparent; t.Foreground = Th.Text2; };
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; OpenSettings(); };
            return b;
        }

        void OpenSettings()
        {
            if (settingsWin != null) { settingsWin.Activate(); return; }
            SettingsWindow w = new SettingsWindow(this);
            w.Closed += delegate { settingsWin = null; };
            // below the widget (or above it when there is no room), inside the screen
            Rect wa = WorkArea();
            w.Left = Math.Max(wa.Left, Math.Min(Left, wa.Right - 440));
            w.Top = Top + ActualHeight + 8;
            w.Show();
            settingsWin = w;
            w.UpdateLayout();
            if (w.Top + w.ActualHeight > wa.Bottom) w.Top = Math.Max(wa.Top, Top - w.ActualHeight - 8);
            if (w.Top + w.ActualHeight > wa.Bottom) w.Top = Math.Max(wa.Top, wa.Bottom - w.ActualHeight);
        }

        MenuItem SizeMenu()
        {
            MenuItem m = new MenuItem { Header = "Size" };
            bool full = store.Data.Expanded, mini = !full && store.Data.Mini;
            MenuItem a = Item("Mini (squares only)", delegate { SetSize("mini"); }); a.IsChecked = mini; m.Items.Add(a);
            MenuItem b = Item("Strip (with device names)", delegate { SetSize("strip"); }); b.IsChecked = !full && !mini; m.Items.Add(b);
            MenuItem c = Item("Cluster view", delegate { SetSize("full"); }); c.IsChecked = full; m.Items.Add(c);
            return m;
        }

        ContextMenu StripMenu()
        {
            ContextMenu cm = new ContextMenu();
            cm.Items.Add(Item("Settings…", delegate { OpenSettings(); }));
            cm.Items.Add(SizeMenu());
            cm.Items.Add(Item("Refresh", delegate { Refresh(); }));
            MenuItem top = Item("Always on top", delegate { ToggleTopmost(); }); top.IsChecked = Topmost; cm.Items.Add(top);
            cm.Items.Add(AutostartItem());
            cm.Items.Add(HighlightItem());
            cm.Items.Add(new Separator());
            cm.Items.Add(ThemeMenu());
            cm.Items.Add(Item("Exit", delegate { Close(); }));
            return cm;
        }

        // ---------- expanded cluster view (A)

        FrameworkElement BuildExpanded()
        {
            DockPanel dock = new DockPanel { LastChildFill = true };

            // header
            DockPanel head = new DockPanel { Margin = new Thickness(14, 10, 8, 6), Background = Th.Transparent };
            head.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ClickCount == 1) { try { DragMove(); } catch (InvalidOperationException) { } } };
            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal };
            DockPanel.SetDock(buttons, Dock.Right);
            buttons.Children.Add(ToolButton(learnArmed || learnWaiting ? "Cancel learn" : "Learn port", "Teach the app where a socket is", learnArmed || learnWaiting,
                delegate { if (learnArmed || learnWaiting) StopLearn(null); else StartLearn(); }));
            buttons.Children.Add(ToolButton("+ Cluster", "Add a group of sockets", false, delegate { NewCluster(null); }));
            buttons.Children.Add(ToolButton("", store.Data.ShowHidden ? "Hide hidden and internal ports" : "Show hidden and internal ports", store.Data.ShowHidden,
                delegate { store.Data.ShowHidden = !store.Data.ShowHidden; SaveLayout(); Render(); }, true));
            buttons.Children.Add(ToolButton(Topmost ? "✓ On top" : "On top", Topmost ? "Always on top is on: click to let other windows cover the widget" : "Always on top is off: click to keep the widget above other windows", Topmost, delegate { ToggleTopmost(); }));
            buttons.Children.Add(ToolButton("", "Refresh (F5)", false, delegate { Refresh(); }, true));
            buttons.Children.Add(ViewSwitch(false));
            buttons.Children.Add(GearButton(false));
            buttons.Children.Add(ToolButton("", "Close", false, delegate { Close(); }, true));
            head.Children.Add(buttons);
            StackPanel title = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Drag to move · right-click for options" };
            title.Children.Add(T("USB ports", 14, Th.Text, true));
            TextBlock st = T("  ·  " + status, 12, Th.Text2, false); st.VerticalAlignment = VerticalAlignment.Bottom;
            title.Children.Add(st);
            head.Children.Add(title);
            DockPanel.SetDock(head, Dock.Top);
            dock.Children.Add(head);

            // learn / message banner
            string banner = null; Brush bannerBrush = Th.Warn;
            if (learnArmed) banner = "Click the slot to teach: a port box, a gap or + in one of your clusters. Esc cancels.";
            else if (learnWaiting) banner = "Now plug in or unplug a device at that socket on your PC… (" + learnCluster.Name + ", slot " + (learnIndex < 0 || learnIndex >= learnCluster.Slots.Count ? learnCluster.Slots.Count + 1 : learnIndex + 1) + ")";
            else if (flash != null) { banner = flash; bannerBrush = Th.Text2; }
            if (banner != null)
            {
                TextBlock b = T(banner, 12, bannerBrush, false);
                b.Margin = new Thickness(16, 0, 16, 6); b.TextWrapping = TextWrapping.Wrap; b.MaxWidth = 720; b.HorizontalAlignment = HorizontalAlignment.Left;
                DockPanel.SetDock(b, Dock.Top);
                dock.Children.Add(b);
            }

            // legend
            WrapPanel legend = new WrapPanel { Margin = new Thickness(16, 4, 16, 12) };
            string[] names = { "12 Mbps", "480 Mbps", "5 Gbps", "10 Gbps", "20 Gbps" };
            for (int i = 0; i < 5; i++) legend.Children.Add(LegendChip(Th.SpeedBrush(i + 1), names[i]));
            legend.Children.Add(LegendText("~ = max estimated"));
            legend.Children.Add(LegendText("right-click to edit"));
            DockPanel.SetDock(legend, Dock.Bottom);
            dock.Children.Add(legend);

            // clusters
            Rect wa = WorkArea();
            double hardMax = Math.Max(400, wa.Width * 0.92 - 20);
            WrapPanel wrap = new WrapPanel { Margin = new Thickness(10, 0, 10, 0), MaxWidth = hardMax };
            List<ViewCluster> view = BuildView();
            if (view.Count == 0) wrap.Children.Add(T(status, 12, Th.Text2, false));
            List<FrameworkElement> boxes = new List<FrameworkElement>();
            foreach (ViewCluster v in view) { FrameworkElement box = ClusterBox(v); boxes.Add(box); wrap.Children.Add(box); }
            if (boxes.Count > 0)
            {
                // clusters flow into rows; pick the row width that gives a compact window instead of one very wide strip
                double[] bw = new double[boxes.Count], bh = new double[boxes.Count];
                for (int i = 0; i < boxes.Count; i++)
                {
                    boxes[i].Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    bw[i] = boxes[i].DesiredSize.Width; bh[i] = boxes[i].DesiredSize.Height;
                }
                wrap.MaxWidth = Math.Min(hardMax, RowLayout.PickWidth(bw, bh, hardMax, 20, 110, 1.4) + 1);
            }
            ScrollViewer sv = new ScrollViewer { Content = wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Math.Max(200, wa.Height * 0.85 - 90) };
            dock.Children.Add(sv);

            // Right-click the header or an empty spot (cards and cluster titles have their own menus): settings
            ContextMenu viewMenu = new ContextMenu();
            viewMenu.Items.Add(Item("Settings…", delegate { OpenSettings(); }));
            viewMenu.Items.Add(SizeMenu());
            viewMenu.Items.Add(AutostartItem());
            viewMenu.Items.Add(HighlightItem());
            viewMenu.Items.Add(ThemeMenu());
            return new Border { Background = Th.Window, BorderBrush = Th.Sep, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Child = dock, ContextMenu = viewMenu };
        }

        FrameworkElement ToolButton(string text, string tip, bool active, Action click, bool icon = false)
        {
            TextBlock t = new TextBlock { Text = text, FontSize = icon ? 13 : 12, Foreground = active ? Th.Accent : Th.Text,
                FontFamily = icon ? new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets") : Th.Font, VerticalAlignment = VerticalAlignment.Center };
            Border b = new Border { Child = t, Padding = new Thickness(icon ? 8 : 10, 5, icon ? 8 : 10, 5), CornerRadius = new CornerRadius(5),
                Margin = new Thickness(2, 0, 0, 0), Background = Th.Transparent, ToolTip = tip, Cursor = Cursors.Hand };
            b.MouseEnter += delegate { b.Background = Th.Hover; };
            b.MouseLeave += delegate { b.Background = Th.Transparent; };
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; click(); };
            return b;
        }

        static FrameworkElement LegendChip(Brush b, string text)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 0) };
            sp.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = b, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(T(text, 11.5, Th.Text2, false));
            return sp;
        }

        static FrameworkElement LegendText(string text)
        {
            TextBlock t = T(text, 11.5, Th.Muted, false); t.Margin = new Thickness(0, 0, 14, 0); return t;
        }

        FrameworkElement ClusterBox(ViewCluster v)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(10, 8, 10, 10) };
            DockPanel head = new DockPanel { Margin = new Thickness(2, 0, 2, 8), Background = Th.Transparent };
            if (!string.IsNullOrEmpty(v.Sub))
            {
                TextBlock sub = T(v.Sub, 11.5, Th.Muted, false); sub.Margin = new Thickness(12, 0, 0, 0);
                DockPanel.SetDock(sub, Dock.Right); head.Children.Add(sub);
            }
            head.Children.Add(T(v.Title, 12, Th.Text2, false));
            head.ContextMenu = ClusterMenu(v);
            sp.Children.Add(head);

            int cols = Math.Max(1, v.Columns);
            List<FrameworkElement> cells = new List<FrameworkElement>();
            foreach (ViewSlot s in v.Slots) cells.Add(s.PortId == null ? GapCell(v, s) : Card(v, s));
            if (v.Def != null && (learnArmed || v.Slots.Count == 0)) cells.Add(AddCell(v));
            UniformGrid grid = new UniformGrid { Columns = Math.Min(cols, Math.Max(1, cells.Count)), HorizontalAlignment = HorizontalAlignment.Left };
            foreach (FrameworkElement c in cells) grid.Children.Add(c);
            sp.Children.Add(grid);

            Grid box = new Grid { Margin = new Thickness(6) };
            box.Children.Add(new Border { Background = Th.Cluster, CornerRadius = new CornerRadius(10) });
            if (v.Dashed) box.Children.Add(new Rectangle { Stroke = Th.Sep, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, RadiusX = 10, RadiusY = 10 });
            box.Children.Add(sp);
            return box;
        }

        FrameworkElement GapCell(ViewCluster v, ViewSlot s)
        {
            Grid g = new Grid { Width = CardW, Height = CardH, Margin = new Thickness(3), Background = Th.Transparent };
            if (learnArmed)
            {
                g.Children.Add(new Rectangle { Stroke = Th.Warn, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 3 }, RadiusX = 6, RadiusY = 6 });
                g.Cursor = Cursors.Hand;
                g.MouseLeftButtonUp += delegate { ChooseLearnSlot(v.Def, s.Index); };
            }
            if (v.Def != null)
            {
                ContextMenu cm = new ContextMenu();
                cm.Items.Add(Item("Teach this slot…", delegate { ChooseLearnSlot(v.Def, s.Index); }));
                cm.Items.Add(Item("Remove gap", delegate { v.Def.Slots.RemoveAt(s.Index); SaveLayout(); Render(); }));
                g.ContextMenu = cm;
            }
            return g;
        }

        FrameworkElement AddCell(ViewCluster v)
        {
            Grid g = new Grid { Width = CardW, Height = CardH, Margin = new Thickness(3), Background = Th.Transparent, Cursor = Cursors.Hand };
            g.Children.Add(new Rectangle { Stroke = learnArmed ? Th.Warn : Th.Muted, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 3 }, RadiusX = 6, RadiusY = 6 });
            TextBlock t = T("+", 22, learnArmed ? Th.Warn : Th.Muted, false);
            t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            g.ToolTip = "Teach a new socket here";
            g.MouseLeftButtonUp += delegate { ChooseLearnSlot(v.Def, -1); };
            return g;
        }

        FrameworkElement Card(ViewCluster v, ViewSlot s)
        {
            PhysPort p = s.Port;
            bool occupied = p != null && p.Occupied;
            Grid g = new Grid { Width = CardW, Height = CardH, Margin = new Thickness(3) };

            Border frame = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1) };
            if (occupied)
            {
                frame.Background = Th.Card;
                frame.BorderBrush = p.IsError ? Th.Error : p.ShouldWarn ? Th.Warn : Th.CardBorder;
                g.Children.Add(frame);
            }
            else
            {
                g.Children.Add(new Rectangle { Stroke = Th.CardBorder, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 2 }, RadiusX = 6, RadiusY = 6 });
                g.Background = Th.Transparent;
            }
            if (learnArmed && v.Def != null)
                g.Children.Add(new Rectangle { Stroke = Th.Warn, StrokeThickness = 1.5, RadiusX = 6, RadiusY = 6 });

            StackPanel sp = new StackPanel { Margin = new Thickness(9, 6, 9, 6) };
            // row 1: label + COM badge or connector tag
            DockPanel r1 = new DockPanel();
            FrameworkElement tag;
            if (p != null && p.Coms.Length > 0)
                tag = new Border { Background = Th.ComBg, CornerRadius = new CornerRadius(3), Padding = new Thickness(4, 0, 4, 0), Child = T(p.Coms.Split(',')[0], 11, Th.ComFg, false) };
            else tag = T(p != null ? p.Tag + (p.Internal ? " · int" : "") : "", 11, Th.Text2, false);
            DockPanel.SetDock(tag, Dock.Right);
            r1.Children.Add(tag);
            TextBlock lab = T(p != null ? LabelOf(p) : LabelOf(s.PortId), 11, Th.Text2, false);
            lab.TextTrimming = TextTrimming.CharacterEllipsis;
            r1.Children.Add(lab);
            sp.Children.Add(r1);

            // row 2: now / max
            TextBlock r2 = new TextBlock { Margin = new Thickness(0, 1, 0, 0) };
            string maxText = p == null ? "" : (p.MaxExact ? "" : "~") + Speed.Short(p.Max);
            if (occupied && p.SpeedClass >= 0)
            {
                r2.Inlines.Add(new System.Windows.Documents.Run(Speed.Short(p.SpeedClass)) { FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Th.SpeedBrush(p.SpeedClass) });
                r2.Inlines.Add(new System.Windows.Documents.Run(" / " + maxText) { FontSize = 11.5, Foreground = Th.Text2 });
            }
            else if (p != null)
                r2.Inlines.Add(new System.Windows.Documents.Run("max " + maxText) { FontSize = 12.5, Foreground = Th.Text2 });
            else
                r2.Inlines.Add(new System.Windows.Documents.Run("—") { FontSize = 12.5, Foreground = Th.Muted });
            sp.Children.Add(r2);

            // row 3: segment bar
            sp.Children.Add(SegmentBar(p));

            // row 4: device
            string dev; Brush devBrush = Th.Text;
            if (p == null) { dev = "not present"; devBrush = Th.Muted; }
            else if (!occupied) { dev = "empty"; devBrush = Th.Muted; }
            else
            {
                dev = p.DeviceName + (p.Active.IsHub ? " ▸" : "");
                if (p.IsError) devBrush = Th.Error;
                else if (p.ShouldWarn) { dev = "⚠ " + dev; devBrush = Th.Warn; }
            }
            TextBlock r4 = T(dev, 12, devBrush, false);
            r4.TextTrimming = TextTrimming.CharacterEllipsis; r4.Margin = new Thickness(0, 1, 0, 0);
            sp.Children.Add(r4);
            g.Children.Add(sp);

            AddBlink(g, s.PortId, 6);
            g.ToolTip = p != null ? UsbScanner.Details(p, LabelOf(p)) : LabelOf(s.PortId) + " — not present right now (its hub may be unplugged)";
            ToolTipService.SetInitialShowDelay(g, 250);
            ToolTipService.SetShowDuration(g, 30000);
            g.ContextMenu = PortMenu(v, s);
            if (learnArmed && v.Def != null)
            {
                g.Cursor = Cursors.Hand;
                g.MouseLeftButtonUp += delegate { ChooseLearnSlot(v.Def, s.Index); };
            }
            return g;
        }

        static FrameworkElement SegmentBar(PhysPort p)
        {
            Grid bar = new Grid { Height = 5, Margin = new Thickness(0, 4, 0, 4) };
            int maxSeg = p == null ? -1 : Speed.Segment(p.Max);
            int nowSeg = p != null && p.Occupied && p.SpeedClass >= 0 ? Speed.Segment(p.SpeedClass) : -1;
            Brush fill = p != null ? Th.SpeedBrush(p.SpeedClass) : Th.Muted;
            for (int i = 0; i < 5; i++)
            {
                bar.ColumnDefinitions.Add(new ColumnDefinition());
                if (i > maxSeg) continue;
                Border seg = new Border { CornerRadius = new CornerRadius(1.5), Margin = new Thickness(i == 0 ? 0 : 1.5, 0, i == 4 ? 0 : 1.5, 0) };
                if (i <= nowSeg) seg.Background = fill;
                else { seg.BorderBrush = Th.Muted; seg.BorderThickness = new Thickness(1); }
                Grid.SetColumn(seg, i);
                bar.Children.Add(seg);
            }
            return bar;
        }

        // ------------------------------------------------------------------ menus and editing

        static MenuItem Item(string header, RoutedEventHandler click)
        {
            MenuItem m = new MenuItem { Header = header };
            m.Click += click;
            return m;
        }

        ContextMenu PortMenu(ViewCluster v, ViewSlot s)
        {
            string id = s.PortId;
            PhysPort p = s.Port;
            ContextMenu cm = new ContextMenu();
            cm.Items.Add(Item("Rename…", delegate
            {
                string cur = store.TryMeta(id) != null ? store.TryMeta(id).Label : null;
                string n = InputDialog.Ask(this, "Rename port", "Name for this socket (empty = default):", cur ?? (p != null ? LabelOf(p) : ""));
                if (n == null) return;
                store.Meta(id).Label = n.Trim().Length == 0 ? null : n.Trim();
                SaveLayout(); Render();
            }));

            MenuItem max = new MenuItem { Header = "Port max speed" };
            PortMeta meta = store.TryMeta(id);
            int um = meta != null ? meta.UserMax : -1;
            MenuItem auto = Item("Automatic", delegate { store.Meta(id).UserMax = -1; SaveLayout(); Refresh(); });
            auto.IsChecked = um < 0; max.Items.Add(auto);
            for (int c = 1; c <= 5; c++)
            {
                int cls = c;
                MenuItem mi = Item(Speed.Short(c) + "  ·  " + Speed.Gen(c), delegate { store.Meta(id).UserMax = cls; SaveLayout(); Refresh(); });
                mi.IsChecked = um == c; max.Items.Add(mi);
            }
            cm.Items.Add(max);

            MenuItem move = new MenuItem { Header = "Move to cluster" };
            foreach (ClusterDef c in store.Data.Clusters)
            {
                ClusterDef target = c;
                if (v.Def == c) continue;
                move.Items.Add(Item(c.Name, delegate { store.Assign(id, target, -1); SaveLayout(); Render(); }));
            }
            if (move.Items.Count > 0) move.Items.Add(new Separator());
            move.Items.Add(Item("New cluster…", delegate { NewCluster(id); }));
            cm.Items.Add(move);

            if (v.Def != null)
            {
                ClusterDef c = v.Def; int i = s.Index;
                cm.Items.Add(Item("Teach this slot…", delegate { ChooseLearnSlot(c, i); }));
                MenuItem left = Item("Move left", delegate { Swap(c, i, i - 1); }); left.IsEnabled = i > 0; cm.Items.Add(left);
                cm.Items.Add(Item("Move right", delegate { Swap(c, i, i + 1); }));
                cm.Items.Add(Item("Insert gap before", delegate { c.Slots.Insert(i, ""); SaveLayout(); Render(); }));
                cm.Items.Add(Item("Remove from cluster", delegate { store.Unassign(id); SaveLayout(); Render(); }));
            }
            bool hidden = meta != null && meta.Hidden;
            cm.Items.Add(Item(hidden ? "Unhide port" : "Hide port", delegate { store.Meta(id).Hidden = !hidden; SaveLayout(); Render(); }));
            cm.Items.Add(new Separator());
            cm.Items.Add(Item("Copy details", delegate
            {
                try { Clipboard.SetText(p != null ? UsbScanner.Details(p, LabelOf(p)) : id); } catch (Exception) { }
            }));
            return cm;
        }

        void Swap(ClusterDef c, int a, int b)
        {
            if (a < 0 || b < 0) return;
            while (c.Slots.Count <= Math.Max(a, b)) c.Slots.Add("");
            string t = c.Slots[a]; c.Slots[a] = c.Slots[b]; c.Slots[b] = t;
            while (c.Slots.Count > 0 && c.Slots[c.Slots.Count - 1] == "") c.Slots.RemoveAt(c.Slots.Count - 1);
            SaveLayout(); Render();
        }

        void NewCluster(string withPort)
        {
            string n = InputDialog.Ask(this, "New cluster", "Name (e.g. Front panel, Rear I/O, VIA card):", "");
            if (string.IsNullOrWhiteSpace(n)) return;
            ClusterDef c = store.AddCluster(n.Trim());
            if (withPort != null) store.Assign(withPort, c, -1);
            store.Data.Expanded = true;
            SaveLayout(); Render();
        }

        ContextMenu ClusterMenu(ViewCluster v)
        {
            ContextMenu cm = new ContextMenu();
            if (v.Def == null)
            {
                cm.Items.Add(Item("Keep as my cluster", delegate
                {
                    ClusterDef c = store.AddCluster(v.Auto != null && v.Auto.IsHub ? v.Title : v.Title.Replace("Unsorted · ", ""));
                    c.Columns = v.Columns;
                    foreach (ViewSlot s in v.Slots) store.Assign(s.PortId, c, -1);
                    SaveLayout(); Render();
                }));
                return cm;
            }
            ClusterDef d = v.Def;
            cm.Items.Add(Item("Rename…", delegate
            {
                string n = InputDialog.Ask(this, "Rename cluster", "Name:", d.Name);
                if (string.IsNullOrWhiteSpace(n)) return;
                d.Name = n.Trim(); SaveLayout(); Render();
            }));
            MenuItem cols = new MenuItem { Header = "Columns" };
            for (int i = 1; i <= 8; i++)
            {
                int n = i;
                MenuItem mi = Item(i.ToString(), delegate { d.Columns = n; SaveLayout(); Render(); });
                mi.IsChecked = d.Columns == i; cols.Items.Add(mi);
            }
            cm.Items.Add(cols);
            int idx = store.Data.Clusters.IndexOf(d);
            MenuItem ml = Item("Move cluster left", delegate { MoveCluster(d, -1); }); ml.IsEnabled = idx > 0; cm.Items.Add(ml);
            MenuItem mr = Item("Move cluster right", delegate { MoveCluster(d, 1); }); mr.IsEnabled = idx < store.Data.Clusters.Count - 1; cm.Items.Add(mr);
            cm.Items.Add(Item("Add gap", delegate { d.Slots.Add(""); SaveLayout(); Render(); }));
            cm.Items.Add(new Separator());
            cm.Items.Add(Item("Delete cluster (ports go to Unsorted)", delegate
            {
                store.Data.Clusters.Remove(d); SaveLayout(); Render();
            }));
            return cm;
        }

        void MoveCluster(ClusterDef d, int dir)
        {
            List<ClusterDef> l = store.Data.Clusters;
            int i = l.IndexOf(d), j = i + dir;
            if (j < 0 || j >= l.Count) return;
            l[i] = l[j]; l[j] = d;
            SaveLayout(); Render();
        }

        internal void ToggleTopmost()
        {
            Topmost = !Topmost; store.Data.AlwaysOnTop = Topmost; SaveLayout(); Render();
        }

        /// <summary>Checkable "Start with Windows" item; the state is read from the registry each time the menu is built.</summary>
        MenuItem AutostartItem()
        {
            MenuItem m = Item("Start with Windows", delegate { ToggleAutostart(); });
            m.IsChecked = Autostart.IsEnabled;
            return m;
        }

        void ToggleAutostart()
        {
            // An entry for another copy of the exe shows as off, so turning it on rewrites the path
            string err = Autostart.SetEnabled(!Autostart.IsEnabled);
            if (err != null) flash = "Couldn't change start with Windows: " + err;
            Render();
        }

        // ------------------------------------------------------------------ screen placement

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);

        Rect WorkArea()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                PresentationSource src = PresentationSource.FromVisual(this);
                if (hwnd == IntPtr.Zero || src == null || src.CompositionTarget == null) return SystemParameters.WorkArea;
                MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (!GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref mi)) return SystemParameters.WorkArea;
                Matrix m = src.CompositionTarget.TransformFromDevice;
                Point a = m.Transform(new Point(mi.rcWork.L, mi.rcWork.T)), b = m.Transform(new Point(mi.rcWork.R, mi.rcWork.B));
                return new Rect(a, b);
            }
            catch (Exception) { return SystemParameters.WorkArea; }
        }

        void ClampToScreen()
        {
            Rect wa = WorkArea();
            double w = ActualWidth, h = ActualHeight;
            double l = Left, t = Top;
            if (l + w > wa.Right) l = wa.Right - w;
            if (t + h > wa.Bottom) t = wa.Bottom - h;
            if (l < wa.Left) l = wa.Left;
            if (t < wa.Top) t = wa.Top;
            if (l != Left) Left = l;
            if (t != Top) Top = t;
        }
    }

    /// <summary>Small text prompt.</summary>
    internal static class InputDialog
    {
        public static string Ask(Window owner, string title, string prompt, string value)
        {
            Window w = new Window
            {
                Title = title, Owner = owner, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.ToolWindow,
                Topmost = owner.Topmost, FontFamily = Th.Font, ShowInTaskbar = false
            };
            StackPanel sp = new StackPanel { Margin = new Thickness(14), Width = 320 };
            sp.Children.Add(new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 6) });
            TextBox tb = new TextBox { Text = value ?? "", Padding = new Thickness(3) };
            sp.Children.Add(tb);
            StackPanel bp = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            Button ok = new Button { Content = "OK", Width = 76, IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
            Button cancel = new Button { Content = "Cancel", Width = 76, IsCancel = true };
            ok.Click += delegate { w.DialogResult = true; };
            bp.Children.Add(ok); bp.Children.Add(cancel);
            sp.Children.Add(bp);
            w.Content = sp;
            w.Loaded += delegate { tb.Focus(); tb.SelectAll(); };
            return w.ShowDialog() == true ? tb.Text : null;
        }
    }
}
