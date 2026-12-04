// Stay Hydrated for Windows – subtle water drops run down your screen until you've had a drink.
// Lives in the notification area. Build with build.bat (uses the C# compiler that ships with Windows).
// UI texts live in Strings.cs (generated from i18n/strings.json).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StayHydrated
{
    // ------------------------------------------------------------------ Win32
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr hObject);
        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage,
            out IntPtr ppvBits, IntPtr hSection, uint dwOffset);
        [DllImport("gdi32.dll")] public static extern bool GdiFlush();
        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize; public int biWidth, biHeight; public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage; public int biXPelsPerMeter, biYPelsPerMeter;
            public uint biClrUsed, biClrImportant;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public uint bmiColors; }

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
    }

    // ------------------------------------------------------------------ Drops
    static class DropArt
    {
        /// 0 = almost transparent/whitish, 1 = deep blue (slider in the menu)
        public static float Intensity = 0.6f;

        static int L(float a, float b) { return (int)(a + (b - a) * Intensity); }

        /// Drop shape: tip on top, round belly at the bottom. (left, top) = top-left corner, height = 2.7 r
        public static GraphicsPath DropPath(float left, float top, float r)
        {
            float h = r * 2.7f, k = 0.5523f;
            var p = new GraphicsPath();
            Func<float, float, PointF> P = (x, y) => new PointF(left + x, top + y);
            p.AddBezier(P(r, 0), P(r * 1.15f, h * 0.22f), P(2 * r, h - 1.75f * r), P(2 * r, h - r));
            p.AddBezier(P(2 * r, h - r), P(2 * r, h - r + k * r), P(r + k * r, h), P(r, h));
            p.AddBezier(P(r, h), P(r - k * r, h), P(0, h - r + k * r), P(0, h - r));
            p.AddBezier(P(0, h - r), P(0, h - 1.75f * r), P(r * 0.85f, h * 0.22f), P(r, 0));
            p.CloseFigure();
            return p;
        }

        static Color A(int a, int r, int g, int b, float op)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(a * op))), r, g, b);
        }

        /// (cx, cy) = center of the round part
        public static void Draw(Graphics g, float cx, float cy, float r, bool round, float op)
        {
            float h = round ? 2 * r : r * 2.7f;
            float left = cx - r, top = cy - (h - r);

            using (GraphicsPath path = round ? Circle(left, top, r) : DropPath(left, top, r))
            {
                // soft shadow at the bottom = light refraction
                using (var m = new Matrix()) { m.Translate(0, 1); path.Transform(m); }
                using (var b = new SolidBrush(A(30, 0, 0, 0, op))) g.FillPath(b, path);
                using (var m = new Matrix()) { m.Translate(0, -1); path.Transform(m); }

                using (var b = new SolidBrush(A(L(26, 140), L(215, 50), L(235, 128), 255, op))) g.FillPath(b, path);
                using (var pen = new Pen(A(L(77, 190), L(255, 100), L(255, 180), 255, op), 0.9f)) g.DrawPath(pen, path);
            }
            using (var b = new SolidBrush(A(140, 255, 255, 255, op)))
                g.FillEllipse(b, left + r * 0.45f, top + h - 1.7f * r, r * 0.55f, r * 0.75f);
            using (var b = new SolidBrush(A(56, 255, 255, 255, op)))
                g.FillEllipse(b, left + r * 0.95f, top + h - 0.52f * r, r * 0.6f, r * 0.3f);
        }

        static GraphicsPath Circle(float left, float top, float r)
        {
            var p = new GraphicsPath();
            p.AddEllipse(left, top, 2 * r, 2 * r);
            return p;
        }
    }

    class Drop
    {
        public float X, Y, R;
        public bool Done;
        bool sliding;
        double pauseLeft, slideT, slideDur;
        float x0, x1, y0, y1;

        public Drop(float x, float y, float r, Random rnd)
        {
            X = x; Y = y; R = r;
            pauseLeft = rnd.NextDouble() * 1.2;
        }

        public void Update(double dt, Random rnd, float endY, float scale)
        {
            if (!sliding)
            {
                pauseLeft -= dt;
                if (pauseLeft > 0) return;
                // … then slide a bit further
                sliding = true; slideT = 0;
                x0 = X; y0 = Y;
                y1 = Math.Min(endY, Y + (float)(30 + rnd.NextDouble() * 170) * scale);
                x1 = X + (float)(rnd.NextDouble() * 12 - 6) * scale;
                double speed = (35 + rnd.NextDouble() * 65) * (R / scale / 7.0) * scale; // bigger drops are faster
                slideDur = Math.Max(0.05, (y1 - y0) / speed);
            }
            else
            {
                slideT += dt;
                double p = Math.Min(1.0, slideT / slideDur);
                double e = p < 0.5 ? 2 * p * p : 1 - Math.Pow(-2 * p + 2, 2) / 2;   // ease-in-out
                X = x0 + (float)((x1 - x0) * e);
                Y = y0 + (float)((y1 - y0) * e);
                if (p >= 1)
                {
                    sliding = false;
                    pauseLeft = 0.4 + rnd.NextDouble() * 2.4;   // get stuck for a moment
                    if (Y >= endY) Done = true;
                }
            }
        }
    }

    class Bead
    {
        public float X, Y, R;
        public double Age, Life;
        public bool Done { get { return Age >= Life; } }
        public float Opacity
        {
            get
            {
                double t = Age / Life;
                if (t < 0.1) return (float)(t / 0.1 * 0.85);
                if (t < 0.8) return 0.85f;
                return (float)Math.Max(0, (1 - t) / 0.2 * 0.85);
            }
        }
    }

    // ------------------------------------------------------------------ Overlay window (one per screen)
    class OverlayForm : Form
    {
        readonly Rectangle area;
        readonly Random rnd;
        readonly float scale;
        readonly List<Drop> drops = new List<Drop>();
        readonly List<Bead> beads = new List<Bead>();
        IntPtr screenDC, memDC, hBmp, oldBmp;
        Bitmap canvas;
        DateTime started = DateTime.Now;
        double nextSpawn = 0.8;
        float alpha = 255;
        public bool Fading;
        public bool Finished;

        public OverlayForm(Rectangle area, int seed, bool preview)
        {
            this.area = area;
            rnd = new Random(seed);
            scale = Math.Max(1f, Math.Min(2.5f, area.Height / 1080f));
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = area;
            TopMost = true;
            CreateBuffer();
            if (preview)
            {
                // Preview: show a few drops in the middle of the screen right away
                for (int i = 0; i < 6; i++) SpawnDrop((float)rnd.NextDouble() * area.Height * 0.7f);
                for (int i = 0; i < 4; i++) SpawnBead();
                nextSpawn = 2;
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // LAYERED | TRANSPARENT (click-through) | TOOLWINDOW | NOACTIVATE | TOPMOST
                cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        void CreateBuffer()
        {
            screenDC = Native.GetDC(IntPtr.Zero);
            memDC = Native.CreateCompatibleDC(screenDC);
            var bi = new Native.BITMAPINFO();
            bi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bi.bmiHeader.biWidth = area.Width;
            bi.bmiHeader.biHeight = -area.Height;   // top-down
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            IntPtr bits;
            hBmp = Native.CreateDIBSection(memDC, ref bi, 0, out bits, IntPtr.Zero, 0);
            oldBmp = Native.SelectObject(memDC, hBmp);
            canvas = new Bitmap(area.Width, area.Height, area.Width * 4, PixelFormat.Format32bppPArgb, bits);
        }

        double Progress { get { return Math.Min(1.0, (DateTime.Now - started).TotalSeconds / 900.0); } }

        public void Step(double dt)
        {
            if (Fading)
            {
                alpha -= (float)(dt / 1.2 * 255);
                if (alpha <= 0) { alpha = 0; Finished = true; }
            }
            else
            {
                nextSpawn -= dt;
                if (nextSpawn <= 0)
                {
                    SpawnDrop(null);
                    if (rnd.NextDouble() < 0.45) SpawnBead();
                    double baseDelay = 9.0 - 5.5 * Progress;           // ~9 s → ~3.5 s
                    nextSpawn = baseDelay * (0.6 + rnd.NextDouble() * 0.8);
                }
            }

            float endY = area.Height + 30 * scale;
            foreach (Drop d in drops) d.Update(dt, rnd, endY, scale);
            drops.RemoveAll(d => d.Done);
            foreach (Bead b in beads) b.Age += dt;
            beads.RemoveAll(b => b.Done);

            Render();
        }

        void SpawnDrop(float? startY)
        {
            int maxDrops = (int)(5 + 13 * Progress);
            if (!startY.HasValue && drops.Count >= maxDrops) return;
            float r = (float)(4.5 + rnd.NextDouble() * 5.5) * scale;
            float x = 20 + (float)rnd.NextDouble() * Math.Max(1, area.Width - 40);
            drops.Add(new Drop(x, startY.HasValue ? startY.Value : -r * 2, r, rnd));
        }

        void SpawnBead()
        {
            if (beads.Count >= 25) return;
            var b = new Bead();
            b.R = (float)(1.5 + rnd.NextDouble() * 1.7) * scale;
            b.X = 10 + (float)rnd.NextDouble() * Math.Max(1, area.Width - 20);
            b.Y = 10 + (float)rnd.NextDouble() * Math.Max(1, area.Height - 20);
            b.Life = 15 + rnd.NextDouble() * 15;
            beads.Add(b);
        }

        void Render()
        {
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                foreach (Bead b in beads) DropArt.Draw(g, b.X, b.Y, b.R, true, b.Opacity);
                foreach (Drop d in drops) DropArt.Draw(g, d.X, d.Y, d.R, false, 0.9f);
            }
            Native.GdiFlush();

            var dst = new Native.POINT { x = area.X, y = area.Y };
            var size = new Native.SIZE { cx = area.Width, cy = area.Height };
            var src = new Native.POINT();
            var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = (byte)alpha, AlphaFormat = 1 };
            Native.UpdateLayeredWindow(Handle, screenDC, ref dst, ref size, memDC, ref src, 0, ref blend, 2);
        }

        public void KeepOnTop()
        {
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && canvas != null) { canvas.Dispose(); canvas = null; }
            if (memDC != IntPtr.Zero)
            {
                Native.SelectObject(memDC, oldBmp);
                Native.DeleteObject(hBmp);
                Native.DeleteDC(memDC);
                Native.ReleaseDC(IntPtr.Zero, screenDC);
                memDC = IntPtr.Zero;
            }
            base.Dispose(disposing);
        }
    }

    // ------------------------------------------------------------------ Global hotkey
    class HotkeyWindow : NativeWindow, IDisposable
    {
        public event EventHandler Pressed;
        public bool Registered;

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams());
            // Ctrl + Alt + Shift + W  (MOD_ALT 1 | MOD_CONTROL 2 | MOD_SHIFT 4 | MOD_NOREPEAT 0x4000)
            Registered = Native.RegisterHotKey(Handle, 1, 0x1 | 0x2 | 0x4 | 0x4000, 0x57);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && Pressed != null) Pressed(this, EventArgs.Empty);
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            Native.UnregisterHotKey(Handle, 1);
            DestroyHandle();
        }
    }

    // ------------------------------------------------------------------ Settings
    class Settings
    {
        readonly string file;
        public int IntervalMinutes = 30;
        public string CountDate = "";
        public int Count;
        public float Intensity = 0.6f;
        public string Language = "en";

        public Settings()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StayHydrated");
            Directory.CreateDirectory(dir);
            file = Path.Combine(dir, "settings.txt");
            try
            {
                if (!File.Exists(file)) return;
                foreach (string line in File.ReadAllLines(file))
                {
                    int i = line.IndexOf('=');
                    if (i < 0) continue;
                    string k = line.Substring(0, i), v = line.Substring(i + 1);
                    int n;
                    if (k == "interval" && int.TryParse(v, out n) && n > 0) IntervalMinutes = n;
                    if (k == "date") CountDate = v;
                    if (k == "count" && int.TryParse(v, out n)) Count = n;
                    float f;
                    if (k == "intensity" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f))
                        Intensity = Math.Max(0, Math.Min(1, f));
                    if (k == "language" && I18n.IsKnown(v)) Language = v;
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                File.WriteAllLines(file, new[] {
                    "interval=" + IntervalMinutes, "date=" + CountDate, "count=" + Count,
                    "intensity=" + Intensity.ToString(CultureInfo.InvariantCulture), "language=" + Language });
            }
            catch { }
        }

        static string Today { get { return DateTime.Now.ToString("yyyy-MM-dd"); } }
        public int TodayCount { get { return CountDate == Today ? Count : 0; } }
        public void Increment() { Count = TodayCount + 1; CountDate = Today; Save(); }
    }

    // ------------------------------------------------------------------ App
    class App : ApplicationContext
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        readonly Settings settings = new Settings();
        readonly NotifyIcon tray = new NotifyIcon();
        ContextMenuStrip menu;
        ToolStripMenuItem statusItem;
        ToolStripMenuItem countItem;
        ToolStripMenuItem pauseItem;
        ToolStripMenuItem loginItem;
        ToolStripMenuItem intervalItem;
        readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer anim = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = new Stopwatch();
        readonly List<OverlayForm> overlays = new List<OverlayForm>();
        readonly Control invoker = new Control();
        readonly HotkeyWindow hotkey;
        TrackBar intensityBar;
        readonly System.Windows.Forms.Timer previewHide = new System.Windows.Forms.Timer();

        DateTime nextDue;
        bool reminding;
        bool previewing;
        bool updatingBar;
        DateTime? sleepStart;
        string lastIconText;
        Icon currentIcon;
        double topmostTimer;
        double lastTime;

        public App()
        {
            IntPtr force = invoker.Handle;   // create the window handle so BeginInvoke works

            I18n.Current = settings.Language;
            DropArt.Intensity = settings.Intensity;
            previewHide.Interval = 5000;
            previewHide.Tick += (s, e) => EndPreview();
            BuildMenu();

            tray.MouseUp += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                // a left click opens the menu as well
                MethodInfo mi = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                if (mi != null) mi.Invoke(tray, null);
            };
            tray.Visible = true;

            tick.Interval = 5000;
            tick.Tick += (s, e) => Tick();
            tick.Start();

            anim.Interval = 40;   // ~25 frames per second
            anim.Tick += (s, e) => Animate();

            hotkey = new HotkeyWindow();
            hotkey.Pressed += (s, e) => Drank();

            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

            RestartCountdown();
        }

        /// Builds the tray menu – called again when the language changes
        void BuildMenu()
        {
            var old = menu;
            menu = new ContextMenuStrip();
            statusItem = new ToolStripMenuItem();
            countItem = new ToolStripMenuItem();
            statusItem.Enabled = false;
            countItem.Enabled = false;
            menu.Items.Add(statusItem);
            menu.Items.Add(countItem);
            menu.Items.Add(new ToolStripSeparator());

            var drink = new ToolStripMenuItem(I18n.L("drank"), null, (s, e) => Drank());
            drink.ShortcutKeyDisplayString = I18n.L("shortcut");
            drink.Font = new Font(drink.Font, FontStyle.Bold);
            menu.Items.Add(drink);

            pauseItem = new ToolStripMenuItem(I18n.L("pause_hour"), null, (s, e) => PauseOneHour());
            menu.Items.Add(pauseItem);
            menu.Items.Add(new ToolStripMenuItem(I18n.L("show_now"), null, (s, e) => StartReminder()));
            menu.Items.Add(new ToolStripSeparator());

            // Slider for the drop color intensity
            var label = new ToolStripMenuItem(I18n.L("drop_color"));
            label.Enabled = false;
            menu.Items.Add(label);
            intensityBar = new TrackBar();
            intensityBar.Minimum = 0;
            intensityBar.Maximum = 100;
            intensityBar.TickStyle = TickStyle.None;
            intensityBar.AutoSize = false;
            intensityBar.Size = new Size(210, 28);
            intensityBar.BackColor = Color.White;
            intensityBar.Value = (int)Math.Round(settings.Intensity * 100);
            intensityBar.ValueChanged += (s, e) => IntensityChanged(intensityBar.Value / 100f);
            var host = new ToolStripControlHost(intensityBar);
            host.AutoSize = false;
            host.Size = new Size(220, 30);
            host.BackColor = Color.White;
            menu.Items.Add(host);
            menu.Items.Add(new ToolStripSeparator());

            intervalItem = new ToolStripMenuItem(I18n.L("interval"));
            foreach (int m in new[] { 15, 20, 30, 45, 60, 90 })
            {
                int minutes = m;
                var it = new ToolStripMenuItem(I18n.L("minutes", m), null, (s, e) => SetInterval(minutes));
                it.Tag = m;
                intervalItem.DropDownItems.Add(it);
            }
            menu.Items.Add(intervalItem);

            loginItem = new ToolStripMenuItem(I18n.L("start_windows"), null, (s, e) => ToggleAutostart());
            menu.Items.Add(loginItem);

            var languageItem = new ToolStripMenuItem(I18n.L("language"));
            foreach (string[] lang in I18n.Languages)
            {
                string code = lang[0];
                var it = new ToolStripMenuItem(lang[1], null, (s, e) => SetLanguage(code));
                it.Checked = code == I18n.Current;
                languageItem.DropDownItems.Add(it);
            }
            menu.Items.Add(languageItem);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(I18n.L("quit"), null, (s, e) => Quit()));
            menu.Opening += (s, e) => RefreshMenu();

            tray.ContextMenuStrip = menu;
            if (old != null) old.Dispose();
        }

        void SetLanguage(string code)
        {
            I18n.Current = code;
            settings.Language = code;
            settings.Save();
            // rebuild after the menu has closed
            invoker.BeginInvoke((MethodInvoker)delegate
            {
                BuildMenu();
                lastIconText = null;
                UpdateTray();
            });
        }

        // ---------- Timing
        void Tick()
        {
            if (!reminding && DateTime.Now >= nextDue) StartReminder();
            UpdateTray();
        }

        void RestartCountdown()
        {
            nextDue = DateTime.Now.AddMinutes(settings.IntervalMinutes);
            UpdateTray();
        }

        int MinutesLeft
        {
            get { return Math.Max(0, (int)Math.Ceiling((nextDue - DateTime.Now).TotalMinutes)); }
        }

        void UpdateTray()
        {
            string text = reminding ? "!" : MinutesLeft.ToString();
            string tip = "Stay Hydrated – " + (reminding ? I18n.L("status_now") : I18n.L("status_next", MinutesLeft));
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            if (text == lastIconText) return;
            lastIconText = text;
            Icon old = currentIcon;
            currentIcon = MakeIcon(text, reminding);
            tray.Icon = currentIcon;
            if (old != null) old.Dispose();
        }

        static Icon MakeIcon(string text, bool active)
        {
            int s = SystemInformation.SmallIconSize.Width;
            using (var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                float r = s * 0.36f, h = r * 2.7f;
                using (GraphicsPath p = DropArt.DropPath(s / 2f - r, s - h - 0.5f, r))
                using (var b = new SolidBrush(active ? Color.FromArgb(255, 20, 120, 230) : Color.FromArgb(255, 70, 160, 225)))
                    g.FillPath(b, p);

                float fontPx = text.Length > 1 ? s * 0.42f : s * 0.5f;
                using (var f = new Font("Segoe UI", fontPx, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(text, f, Brushes.White, new RectangleF(0, s - 2 * r - 1, s, 2 * r + 1), sf);

                IntPtr hIcon = bmp.GetHicon();
                Icon ic = (Icon)Icon.FromHandle(hIcon).Clone();
                Native.DestroyIcon(hIcon);
                return ic;
            }
        }

        // ---------- Reminder
        void StartReminder()
        {
            if (reminding) return;
            reminding = true;
            if (previewing)
            {
                // Preview is already running – just keep it going
                previewing = false;
                previewHide.Stop();
            }
            else
            {
                ShowOverlays(false);
            }
            UpdateTray();
        }

        void ShowOverlays(bool preview)
        {
            int seed = Environment.TickCount;
            foreach (Screen sc in Screen.AllScreens)
            {
                var f = new OverlayForm(sc.Bounds, seed++, preview);
                f.Show();
                overlays.Add(f);
            }
            if (!anim.Enabled)
            {
                clock.Restart();
                lastTime = 0;
                anim.Start();
            }
        }

        void Animate()
        {
            double now = clock.Elapsed.TotalSeconds;
            double dt = Math.Min(0.2, now - lastTime);
            lastTime = now;

            topmostTimer += dt;
            bool raise = topmostTimer > 1.0;
            if (raise) topmostTimer = 0;

            foreach (OverlayForm f in overlays.ToArray())
            {
                f.Step(dt);
                if (raise) f.KeepOnTop();
                if (f.Finished) { f.Close(); f.Dispose(); overlays.Remove(f); }
            }
            if (overlays.Count == 0) { anim.Stop(); clock.Stop(); }
        }

        void HideOverlays(bool animated)
        {
            foreach (OverlayForm f in overlays.ToArray())
            {
                if (animated) f.Fading = true;
                else { f.Close(); f.Dispose(); overlays.Remove(f); }
            }
            if (overlays.Count == 0) anim.Stop();
        }

        // ---------- Actions
        void Drank()
        {
            settings.Increment();
            if (reminding || previewing)
            {
                reminding = false;
                previewing = false;
                previewHide.Stop();
                HideOverlays(true);
            }
            RestartCountdown();
        }

        void IntensityChanged(float v)
        {
            if (updatingBar) return;
            settings.Intensity = v;
            DropArt.Intensity = v;        // visible with the next frame
            settings.Save();
            if (!reminding && !previewing)
            {
                previewing = true;
                ShowOverlays(true);
            }
            if (previewing) { previewHide.Stop(); previewHide.Start(); }
        }

        void EndPreview()
        {
            previewHide.Stop();
            if (!previewing) return;
            previewing = false;
            HideOverlays(true);
        }

        void PauseOneHour()
        {
            if (reminding) return;
            nextDue = DateTime.Now.AddHours(1);
            lastIconText = null;
            UpdateTray();
        }

        void SetInterval(int minutes)
        {
            settings.IntervalMinutes = minutes;
            settings.Save();
            if (!reminding) RestartCountdown();
        }

        bool AutostartEnabled
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    return k != null && k.GetValue("StayHydrated") != null;
            }
        }

        void ToggleAutostart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k.GetValue("StayHydrated") != null) k.DeleteValue("StayHydrated", false);
                    else k.SetValue("StayHydrated", "\"" + Application.ExecutablePath + "\"");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.L("login_error") + ":\n" + ex.Message, "Stay Hydrated");
            }
        }

        void RefreshMenu()
        {
            statusItem.Text = reminding ? I18n.L("status_now") : I18n.L("status_next", MinutesLeft);
            countItem.Text = I18n.L("today_count", settings.TodayCount);
            pauseItem.Enabled = !reminding;
            updatingBar = true;
            intensityBar.Value = (int)Math.Round(settings.Intensity * 100);
            updatingBar = false;
            foreach (ToolStripMenuItem it in intervalItem.DropDownItems)
                it.Checked = (int)it.Tag == settings.IntervalMinutes;
            loginItem.Checked = AutostartEnabled;
        }

        // ---------- System events
        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            invoker.BeginInvoke((MethodInvoker)delegate
            {
                if (e.Mode == PowerModes.Suspend) sleepStart = DateTime.Now;
                else if (e.Mode == PowerModes.Resume)
                {
                    // After a long break (e.g. overnight) start over
                    if (sleepStart.HasValue && (DateTime.Now - sleepStart.Value).TotalMinutes > 15 && !reminding)
                        RestartCountdown();
                    sleepStart = null;
                }
            });
        }

        void OnDisplayChanged(object sender, EventArgs e)
        {
            invoker.BeginInvoke((MethodInvoker)delegate
            {
                if (!reminding && !previewing) return;
                HideOverlays(false);
                ShowOverlays(false);
            });
        }

        void Quit()
        {
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            HideOverlays(false);
            hotkey.Dispose();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }
    }

    // ------------------------------------------------------------------ Start
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool isNew;
            using (var mutex = new Mutex(true, "StayHydrated_SingleInstance", out isNew))
            {
                if (!isNew) return;
                try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); }   // Per-Monitor v2 (Win 10+)
                catch (EntryPointNotFoundException) { Native.SetProcessDPIAware(); }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new App());
            }
        }
    }
}
