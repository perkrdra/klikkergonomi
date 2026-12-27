// Klikkergonomi for Windows, version 0.1
// Counts mouse clicks and cursor travel during the day, and which program got the clicks.
// Privacy: never records keystrokes, window titles, screen content or what is clicked.
// Only the program's process name, click counts and cursor distance are stored, locally.
// Security: reads the mouse with Windows Raw Input (no hooks, no injection, no keyboard),
// makes no network connections and needs no administrator rights.
// Written for the C# 5 compiler that ships with Windows (no SDK needed).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Klikkergonomi")]
[assembly: System.Reflection.AssemblyProduct("Klikkergonomi")]
[assembly: System.Reflection.AssemblyVersion("0.1.0.0")]

namespace Klikkergonomi
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, "Klikkergonomi.SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("Klikkergonomi kjører allerede. Se etter ikonet ved klokka.", "Klikkergonomi");
                    return;
                }
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
            }
        }
    }

    // One day's totals. Saved as a small text file per day.
    class DayData
    {
        public DateTime Date;
        public long Clicks;
        public double Millimeters;
        public Dictionary<string, long> ProgramClicks = new Dictionary<string, long>();

        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Klikkergonomi", "data"); }
        }

        string FilePath { get { return Path.Combine(Folder, Date.ToString("yyyy-MM-dd") + ".txt"); } }

        public static DayData Load(DateTime date)
        {
            var day = new DayData { Date = date.Date };
            try
            {
                if (!File.Exists(day.FilePath)) return day;
                foreach (var line in File.ReadAllLines(day.FilePath, Encoding.UTF8))
                {
                    int eq = line.LastIndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq), value = line.Substring(eq + 1);
                    if (key == "clicks") long.TryParse(value, out day.Clicks);
                    else if (key == "mm") double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out day.Millimeters);
                    else if (key.StartsWith("program:"))
                    {
                        long n;
                        if (long.TryParse(value, out n)) day.ProgramClicks[key.Substring(8)] = n;
                    }
                }
            }
            catch (Exception) { }
            return day;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var sb = new StringBuilder();
                sb.AppendLine("clicks=" + Clicks);
                sb.AppendLine("mm=" + Millimeters.ToString("0.0", CultureInfo.InvariantCulture));
                foreach (var pair in ProgramClicks) sb.AppendLine("program:" + pair.Key + "=" + pair.Value);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), Encoding.UTF8);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception) { }
        }
    }

    class TrayApp : ApplicationContext
    {
        const int BreakAfterMinutes = 50;   // continuous mouse use before a reminder
        const int IdleResetMinutes = 5;     // this long without mouse use counts as a break

        static readonly CultureInfo Nb = new CultureInfo("nb-NO");
        readonly NotifyIcon tray;
        readonly ToolStripMenuItem pauseItem;
        readonly System.Windows.Forms.Timer timer;
        readonly MouseInput input;
        DayData today;
        bool paused, dirty;
        Point? lastPoint;
        double mmPerPixel;
        DateTime lastActivity = DateTime.MinValue, streakStart = DateTime.MinValue;
        bool remindedThisStreak;
        readonly Dictionary<uint, string> processNames = new Dictionary<uint, string>();
        DayWindow window;

        public TrayApp()
        {
            today = DayData.Load(DateTime.Now);
            mmPerPixel = Native.MillimetersPerPixel();

            pauseItem = new ToolStripMenuItem("Pause måling", null, delegate { TogglePause(); });
            var menu = new ContextMenuStrip();
            menu.Items.Add(new ToolStripMenuItem("Vis dagen min", null, delegate { ShowWindow(); }) { Font = new Font(SystemFonts.MenuFont, FontStyle.Bold) });
            menu.Items.Add(pauseItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Oppstart med Windows …", null, delegate { OpenStartupSettings(); }));
            menu.Items.Add(new ToolStripMenuItem("Slett alle mine data …", null, delegate { DeleteAllData(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Avslutt", null, delegate { Exit(); }));

            tray = new NotifyIcon { Icon = Icons.Tray(false), ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowWindow(); };
            UpdateTooltip();

            input = new MouseInput();
            input.Moved += OnMoved;
            input.ButtonPressed += OnButtonPressed;
            if (!input.Start())
                MessageBox.Show("Klarte ikke å starte målingen av musen.", "Klikkergonomi", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            timer = new System.Windows.Forms.Timer { Interval = 1000 };
            int ticks = 0;
            timer.Tick += delegate
            {
                ticks++;
                CheckNewDay();
                CheckBreak();
                if (ticks % 5 == 0) UpdateTooltip();
                if (ticks % 60 == 0 && dirty) { today.Save(); dirty = false; }
                if (window != null && window.Visible) window.Render(today, paused);
            };
            timer.Start();

            tray.ShowBalloonTip(4000, "Klikkergonomi teller nå", "Jobb som vanlig. Klikk på ikonet ved klokka for å se dagen din.", ToolTipIcon.None);
            SystemEvents.SessionEnding += delegate { today.Save(); };
        }

        void OnMoved()
        {
            if (paused) return;
            Native.POINT pt;
            if (!Native.GetCursorPos(out pt)) return;
            var p = new Point(pt.x, pt.y);
            if (lastPoint.HasValue && p != lastPoint.Value)
            {
                double dx = p.X - lastPoint.Value.X, dy = p.Y - lastPoint.Value.Y;
                today.Millimeters += Math.Sqrt(dx * dx + dy * dy) * mmPerPixel;
                dirty = true;
            }
            lastPoint = p;
            MarkActivity();
        }

        void OnButtonPressed(int presses)
        {
            if (paused) return;
            today.Clicks += presses;
            string program = ForegroundProgram();
            long n;
            today.ProgramClicks.TryGetValue(program, out n);
            today.ProgramClicks[program] = n + presses;
            dirty = true;
            MarkActivity();
        }

        void MarkActivity()
        {
            DateTime now = DateTime.Now;
            if (now - lastActivity > TimeSpan.FromMinutes(IdleResetMinutes))
            {
                streakStart = now;
                remindedThisStreak = false;
            }
            lastActivity = now;
        }

        void CheckBreak()
        {
            if (paused || remindedThisStreak || streakStart == DateTime.MinValue) return;
            DateTime now = DateTime.Now;
            if (now - lastActivity > TimeSpan.FromMinutes(IdleResetMinutes)) return;
            if (now - streakStart >= TimeSpan.FromMinutes(BreakAfterMinutes))
            {
                remindedThisStreak = true;
                tray.ShowBalloonTip(8000, "Tid for en liten pause",
                    "Du har brukt musen i " + BreakAfterMinutes + " minutter. Slipp musen, rull skuldrene og se ut av vinduet.", ToolTipIcon.None);
            }
        }

        string ForegroundProgram()
        {
            try
            {
                IntPtr hwnd = Native.GetForegroundWindow();
                uint pid;
                Native.GetWindowThreadProcessId(hwnd, out pid);
                string name;
                if (processNames.TryGetValue(pid, out name)) return name;
                using (var process = Process.GetProcessById((int)pid)) name = FriendlyName(process.ProcessName);
                if (processNames.Count > 500) processNames.Clear();
                processNames[pid] = name;
                return name;
            }
            catch (Exception) { return "Annet"; }
        }

        static string FriendlyName(string process)
        {
            switch (process.ToLowerInvariant())
            {
                case "excel": return "Excel";
                case "winword": return "Word";
                case "powerpnt": return "PowerPoint";
                case "outlook": case "olk": return "Outlook";
                case "ms-teams": case "teams": return "Teams";
                case "chrome": return "Chrome";
                case "msedge": return "Edge";
                case "firefox": return "Firefox";
                case "explorer": return "Filutforsker";
                case "acrobat": case "acrord32": return "Adobe Acrobat";
                case "code": return "Visual Studio Code";
                case "slack": return "Slack";
                case "onenote": return "OneNote";
                case "klikkergonomi": return "Klikkergonomi";
                default: return process.Length > 0 ? char.ToUpper(process[0]) + process.Substring(1) : "Annet";
            }
        }

        void CheckNewDay()
        {
            if (DateTime.Now.Date == today.Date) return;
            today.Save();
            today = DayData.Load(DateTime.Now);
            dirty = false;
        }

        void UpdateTooltip()
        {
            string text = paused ? "Klikkergonomi – på pause" : "Klikkergonomi – " + today.Clicks.ToString("N0", Nb) + " klikk i dag";
            tray.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        void TogglePause()
        {
            paused = !paused;
            lastPoint = null;
            pauseItem.Text = paused ? "Fortsett måling" : "Pause måling";
            tray.Icon = Icons.Tray(paused);
            UpdateTooltip();
            if (window != null && window.Visible) window.Render(today, paused);
        }

        // The Store package declares a startup task; Windows lets the user turn it on or off here.
        static void OpenStartupSettings()
        {
            try { Process.Start("ms-settings:startupapps"); } catch (Exception) { }
        }

        void DeleteAllData()
        {
            var answer = MessageBox.Show("Vil du slette alle tall Klikkergonomi har lagret? Dette kan ikke angres.",
                "Slett alle mine data", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;
            try { if (Directory.Exists(DayData.Folder)) Directory.Delete(DayData.Folder, true); } catch (Exception) { }
            today = new DayData { Date = DateTime.Now.Date };
            dirty = false;
            UpdateTooltip();
            if (window != null && window.Visible) window.Render(today, paused);
        }

        void ShowWindow()
        {
            if (window == null || window.IsDisposed)
            {
                window = new DayWindow();
                window.PauseClicked += delegate { TogglePause(); };
            }
            window.Render(today, paused);
            window.Show();
            window.WindowState = FormWindowState.Normal;
            window.Activate();
        }

        void Exit()
        {
            today.Save();
            input.Stop();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }
    }

    // The "I dag" window, styled like klikkergonomi.no.
    class DayWindow : Form
    {
        // The colours follow DESIGN.md: surface-container, on-surface, primary, on-surface-variant and outline-variant.
        static readonly Color Paper = Color.FromArgb(0xF2, 0xEF, 0xE7);
        static readonly Color Ink = Color.FromArgb(0x1C, 0x1C, 0x17);
        static readonly Color Blue = Color.FromArgb(0x33, 0x68, 0xA0);
        static readonly Color Soft = Color.FromArgb(0x47, 0x47, 0x41);
        static readonly Color Line = Color.FromArgb(0xC9, 0xC6, 0xBF);
        static readonly CultureInfo Nb = new CultureInfo("nb-NO");

        public event EventHandler PauseClicked;
        readonly Label clicks, meters, status;
        readonly Label[] programNames = new Label[5], programCounts = new Label[5];
        readonly Button pause;

        public DayWindow()
        {
            Text = "Klikkergonomi";
            Icon = Icons.Tray(false);
            BackColor = Paper;
            ForeColor = Ink;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(380, 470);
            Font = new Font("Segoe UI", 10f);

            var title = AddLabel("I dag", 24, 20, 200, 30, 16f, FontStyle.Bold, ForeColor);
            status = AddLabel("", 200, 26, 156, 24, 9f, FontStyle.Regular, Soft);
            status.TextAlign = ContentAlignment.MiddleRight;
            AddRule(60);

            clicks = AddLabel("0", 24, 74, 170, 44, 26f, FontStyle.Bold, Blue);
            AddLabel("klikk", 24, 118, 170, 20, 9.5f, FontStyle.Regular, Soft);
            meters = AddLabel("0 m", 196, 74, 170, 44, 26f, FontStyle.Bold, Blue);
            AddLabel("musepekeren har reist", 196, 118, 170, 20, 9.5f, FontStyle.Regular, Soft);

            AddLabel("Flest klikk", 24, 160, 200, 20, 9.5f, FontStyle.Regular, Soft);
            for (int i = 0; i < 5; i++)
            {
                int y = 186 + i * 36;
                AddRule(y);
                programNames[i] = AddLabel("", 24, y + 7, 240, 24, 10.5f, FontStyle.Regular, ForeColor);
                programCounts[i] = AddLabel("", 266, y + 7, 90, 24, 10.5f, FontStyle.Bold, ForeColor);
                programCounts[i].TextAlign = ContentAlignment.MiddleRight;
            }

            pause = new Button
            {
                Location = new Point(24, 380), Size = new Size(332, 40),
                FlatStyle = FlatStyle.Flat, BackColor = Blue, ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            pause.FlatAppearance.BorderSize = 0;
            pause.Click += delegate { if (PauseClicked != null) PauseClicked(this, EventArgs.Empty); };
            Controls.Add(pause);
            AddLabel("Alt lagres bare på denne PC-en. Appen ser aldri hva du skriver eller klikker på.", 24, 428, 332, 36, 8.5f, FontStyle.Regular, Soft);

            // Closing the window only hides it; the app keeps counting in the tray.
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
            };
            title.BringToFront();
        }

        Label AddLabel(string text, int x, int y, int w, int h, float size, FontStyle style, Color color)
        {
            var label = new Label { Text = text, Location = new Point(x, y), Size = new Size(w, h), ForeColor = color, BackColor = Color.Transparent, Font = new Font("Segoe UI", size, style) };
            Controls.Add(label);
            return label;
        }

        void AddRule(int y)
        {
            Controls.Add(new Panel { Location = new Point(24, y), Size = new Size(332, 1), BackColor = Line });
        }

        public void Render(DayData day, bool paused)
        {
            clicks.Text = day.Clicks.ToString("N0", Nb);
            double m = day.Millimeters / 1000.0;
            meters.Text = (m < 10 ? m.ToString("N1", Nb) : m.ToString("N0", Nb)) + " m";
            status.Text = paused ? "På pause" : "Måler";
            pause.Text = paused ? "Fortsett måling" : "Pause måling";
            var top = day.ProgramClicks.OrderByDescending(p => p.Value).Take(5).ToList();
            for (int i = 0; i < 5; i++)
            {
                programNames[i].Text = i < top.Count ? top[i].Key : (i == 0 ? "Ingen klikk ennå" : "");
                programCounts[i].Text = i < top.Count ? top[i].Value.ToString("N0", Nb) : "";
            }
        }
    }

    static class Icons
    {
        static readonly Dictionary<bool, Icon> cache = new Dictionary<bool, Icon>();

        // The same mark as the website: a white mouse pointer on a blue rounded square, grey when paused.
        public static Icon Tray(bool paused)
        {
            Icon icon;
            if (cache.TryGetValue(paused, out icon)) return icon;
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var box = new GraphicsPath())
                using (var fill = new SolidBrush(paused ? Color.FromArgb(0x78, 0x77, 0x71) : Color.FromArgb(0x33, 0x68, 0xA0)))
                {
                    box.AddArc(0f, 0f, 14f, 14f, 180f, 90f);
                    box.AddArc(17f, 0f, 14f, 14f, 270f, 90f);
                    box.AddArc(17f, 17f, 14f, 14f, 0f, 90f);
                    box.AddArc(0f, 17f, 14f, 14f, 90f, 90f);
                    box.CloseFigure();
                    g.FillPath(fill, box);
                }
                g.FillPolygon(Brushes.White, new[]
                {
                    new PointF(8.7f, 6.9f), new PointF(8.7f, 22.5f), new PointF(12.9f, 18.3f), new PointF(15.5f, 24.1f),
                    new PointF(18.0f, 23.0f), new PointF(15.4f, 17.3f), new PointF(22.3f, 17.3f)
                });
                icon = Icon.FromHandle(bmp.GetHicon());
            }
            cache[paused] = icon;
            return icon;
        }
    }

    // Receives mouse events through Windows Raw Input on a hidden window.
    // Only the mouse device class is registered; the keyboard is never read.
    class MouseInput : NativeWindow
    {
        public event Action Moved;
        public event Action<int> ButtonPressed;

        public bool Start()
        {
            CreateHandle(new CreateParams { Caption = "Klikkergonomi.MouseInput" });
            var device = new Native.RAWINPUTDEVICE
            {
                usUsagePage = 0x01,   // generic desktop controls
                usUsage = 0x02,       // mouse
                dwFlags = Native.RIDEV_INPUTSINK,
                hwndTarget = Handle
            };
            return Native.RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE)));
        }

        public void Stop()
        {
            var device = new Native.RAWINPUTDEVICE { usUsagePage = 0x01, usUsage = 0x02, dwFlags = Native.RIDEV_REMOVE, hwndTarget = IntPtr.Zero };
            Native.RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE)));
            DestroyHandle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_INPUT) Read(m.LParam);
            base.WndProc(ref m);
        }

        void Read(IntPtr handle)
        {
            uint size = 0, header = (uint)Marshal.SizeOf(typeof(Native.RAWINPUTHEADER));
            Native.GetRawInputData(handle, Native.RID_INPUT, IntPtr.Zero, ref size, header);
            if (size == 0) return;
            IntPtr buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                if (Native.GetRawInputData(handle, Native.RID_INPUT, buffer, ref size, header) != size) return;
                var raw = (Native.RAWINPUTHEADER)Marshal.PtrToStructure(buffer, typeof(Native.RAWINPUTHEADER));
                if (raw.dwType != Native.RIM_TYPEMOUSE) return;
                var mouse = (Native.RAWMOUSE)Marshal.PtrToStructure(IntPtr.Add(buffer, (int)header), typeof(Native.RAWMOUSE));
                int presses = 0;
                ushort flags = mouse.usButtonFlags;
                if ((flags & 0x0001) != 0) presses++;   // left down
                if ((flags & 0x0004) != 0) presses++;   // right down
                if ((flags & 0x0010) != 0) presses++;   // middle down
                if ((flags & 0x0040) != 0) presses++;   // button 4 down
                if ((flags & 0x0100) != 0) presses++;   // button 5 down
                if (presses > 0 && ButtonPressed != null) ButtonPressed(presses);
                if ((mouse.lLastX != 0 || mouse.lLastY != 0) && Moved != null) Moved();
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
    }

    static class Native
    {
        public const int WM_INPUT = 0x00FF;
        public const uint RID_INPUT = 0x10000003, RIM_TYPEMOUSE = 0, RIDEV_INPUTSINK = 0x00000100, RIDEV_REMOVE = 0x00000001;
        const int HORZSIZE = 4, DESKTOPHORZRES = 118;

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTDEVICE { public ushort usUsagePage, usUsage; public uint dwFlags; public IntPtr hwndTarget; }
        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTHEADER { public uint dwType, dwSize; public IntPtr hDevice, wParam; }
        [StructLayout(LayoutKind.Sequential)]
        public struct RAWMOUSE
        {
            public ushort usFlags;
            ushort padding;   // RAWMOUSE aligns the button union on 4 bytes
            public ushort usButtonFlags, usButtonData;
            public uint ulRawButtons;
            public int lLastX, lLastY;
            public uint ulExtraInformation;
        }

        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint count, uint size);
        [DllImport("user32.dll")] public static extern uint GetRawInputData(IntPtr hRawInput, uint command, IntPtr data, ref uint size, uint headerSize);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT point);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
        [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr hdc, int index);

        // Physical size of one screen pixel on the main monitor, in millimetres.
        // Falls back to a typical office screen (about 96 pixels per inch).
        public static double MillimetersPerPixel()
        {
            const double fallback = 25.4 / 96.0;
            IntPtr hdc = GetDC(IntPtr.Zero);
            try
            {
                int mm = GetDeviceCaps(hdc, HORZSIZE), px = GetDeviceCaps(hdc, DESKTOPHORZRES);
                if (mm <= 0 || px <= 0) return fallback;
                double result = (double)mm / px;
                return result > 0.1 && result < 0.6 ? result : fallback;
            }
            finally { ReleaseDC(IntPtr.Zero, hdc); }
        }
    }
}
