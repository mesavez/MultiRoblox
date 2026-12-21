using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// What Windows shows under Properties > Details for the exe.
[assembly: AssemblyTitle("MultiRoblox")]
[assembly: AssemblyDescription("Run several Roblox windows at the same time. Unofficial; source: github.com/mesavez/MultiRoblox")]
[assembly: AssemblyProduct("MultiRoblox")]
[assembly: AssemblyCompany("mesavez")]
[assembly: AssemblyCopyright("Copyright 2026 mesavez")]
[assembly: AssemblyVersion(MultiRoblox.Version + ".0")]
[assembly: AssemblyFileVersion(MultiRoblox.Version + ".0")]
[assembly: AssemblyInformationalVersion(MultiRoblox.Version)]

static class MultiRoblox
{
    public const string ProcessName = "RobloxPlayerBeta";
    public const string Version = "0.0.2";
    public const string Releases = "https://github.com/mesavez/MultiRoblox/releases";
    public static readonly HashSet<int> Killed = new HashSet<int>(); // windows this app closed itself

    // The newer release's version, or null. Offline, or a private repository, simply means no answer.
    public static string NewerRelease()
    {
        try
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            using (WebClient client = new WebClient { Encoding = Encoding.UTF8 })
            {
                client.Headers[HttpRequestHeader.UserAgent] = "MultiRoblox";
                Dictionary<string, object> release = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(
                    client.DownloadString("https://api.github.com/repos/mesavez/MultiRoblox/releases/latest"));
                string latest = ((string)release["tag_name"]).TrimStart('v');
                return new System.Version(latest) > new System.Version(Version) ? latest : null;
            }
        }
        catch (Exception) { return null; }
    }

    [STAThread]
    static void Main()
    {
        Settings.Load();
        Process[] running = Process.GetProcessesByName(ProcessName);
        if (running.Length > 0)
        {
            if (!MessageDialog.Ask(
                    Ui.T("Roblox is already running. It has to be closed before it can be unlocked.\n\nClose all Roblox windows now?",
                         "ตอนนี้มี Roblox เปิดอยู่ ต้องปิดก่อนถึงจะปลดล็อกได้\n\nปิด Roblox ทั้งหมดเลยไหม?")))
                return;
            foreach (Process p in running) Kill(p);
            if (Process.GetProcessesByName(ProcessName).Length > 0)
            {
                MessageDialog.Tell(Ui.T("Could not close Roblox. Close it in Task Manager, then open this app again.",
                    "ปิด Roblox ไม่สำเร็จ ให้ปิดเองใน Task Manager แล้วเปิดโปรแกรมนี้ใหม่"));
                return;
            }
        }

        // Roblox allows one client by owning these two names. Holding them first lets every client start.
        using (new Mutex(true, "ROBLOX_singletonMutex"))
        using (new Mutex(true, "ROBLOX_singletonEvent"))
        {
            if (CookieLock.Wanted) CookieLock.Set(true); // if it fails the switch shows off
            Application.Run(new MainForm());
        }
    }

    public static void Kill(Process p)
    {
        try { Killed.Add(p.Id); p.Kill(); p.WaitForExit(5000); }
        catch (Exception) { } // already gone, or not ours to kill: it stays in the list
    }
}

// Theme and language, remembered between runs. A missing or unreadable file means dark and English.
static class Settings
{
    public static string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"MultiRoblox\settings.txt");

    public static bool Saver; // lower the priority of windows you are not using
    public static bool AutoRejoin; // start the place again when a game drops a window
    public static bool Compact; // one slim row per window

    public static string Window; // where the window was last, as "window=x,y,width,height,maximised"

    public static void Load()
    {
        try
        {
            string saved = File.ReadAllText(FilePath);
            Ui.LightMode = saved.Contains("light");
            Ui.Thai = saved.Contains("th");
            CookieLock.Wanted = saved.Contains("cookies");
            Saver = saved.Contains("saver");
            AutoRejoin = saved.Contains("autorejoin");
            Compact = saved.Contains("compact");
            Match window = Regex.Match(saved, @"window=(-?\d+),(-?\d+),(\d+),(\d+),([01])");
            if (window.Success) Window = window.Value;
        }
        catch (Exception) { }
        Ui.Apply(Ui.LightMode ? 1 : 0);
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, (Ui.LightMode ? "light " : "dark ") + (Ui.Thai ? "th" : "en") + (CookieLock.Wanted ? " cookies" : "")
                + (Saver ? " saver" : "") + (AutoRejoin ? " autorejoin" : "") + (Compact ? " compact" : "") + (Window == null ? "" : " " + Window));
        }
        catch (Exception) { } // the choice still applies until the app closes
    }
}

// Names the user gave their accounts, one "userid<tab>name" per line.
static class Nicknames
{
    public static string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"MultiRoblox\nicknames.txt");
    static Dictionary<long, string> names;

    static Dictionary<long, string> All
    {
        get
        {
            if (names != null) return names;
            names = new Dictionary<long, string>();
            try
            {
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int tab = line.IndexOf('\t');
                    long id;
                    if (tab > 0 && long.TryParse(line.Substring(0, tab), out id)) names[id] = line.Substring(tab + 1);
                }
            }
            catch (IOException) { } // none saved yet
            catch (UnauthorizedAccessException) { }
            return names;
        }
    }

    public static string Get(long id)
    {
        string name;
        return All.TryGetValue(id, out name) ? name : null;
    }

    // An empty name removes the nickname. False when it could not be written to disk.
    public static bool Set(long id, string name)
    {
        name = name.Replace('\t', ' ').Trim();
        if (name.Length == 0) All.Remove(id); else All[id] = name;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            List<string> lines = new List<string>();
            foreach (KeyValuePair<long, string> pair in All) lines.Add(pair.Key + "\t" + pair.Value);
            File.WriteAllLines(FilePath, lines.ToArray(), Encoding.UTF8);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}

// Optional: keeps Roblox's shared cookie file closed to everything else, so one window cannot pick up another's login
// while teleporting. The file is only held open, never read.
static class CookieLock
{
    public static string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\LocalStorage\RobloxCookies.dat");
    public static bool Wanted; // off unless the user turns it on
    static FileStream held;

    public static bool Held { get { return held != null; } }

    // False when the file is missing or in use, so the lock could not be taken.
    public static bool Set(bool on)
    {
        if (held != null) { held.Dispose(); held = null; }
        if (!on) return true;
        try { held = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.None); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}

static class Ui
{
    public static bool LightMode, Thai;

    // Order: background, surface, surface hover, border, primary, success, muted dot, danger, text, muted, on-primary,
    // neutral button, link.
    static readonly Color[] Dark = Palette("161616 232323 2C2C2C 383838 8CBAA5 8CBAA5 999999 C87575 E8E8E8 999999 161616 363636 8CBAA5");
    static readonly Color[] Light = Palette("E4E4E4 F0F0F0 DADADA C8C8C8 669580 669580 666666 A34848 242424 666666 FFFFFF D0D0D0 426F5C");
    public static Color Back, Card, CardHover, Border, Primary, Success, Pending, Danger, Ink, Muted, OnPrimary, Neutral, Link;

    static Color[] Palette(string list) { return Array.ConvertAll(list.Split(' '), Hex); }

    // 0 is the dark theme, 1 the light one; values between are the cross-fade.
    public static void Apply(float mix)
    {
        Color[] c = new Color[Dark.Length];
        for (int i = 0; i < c.Length; i++) c[i] = Blend(Dark[i], Light[i], mix);
        Back = c[0]; Card = c[1]; CardHover = c[2]; Border = c[3]; Primary = c[4]; Success = c[5];
        Pending = c[6]; Danger = c[7]; Ink = c[8]; Muted = c[9]; OnPrimary = c[10]; Neutral = c[11]; Link = c[12];
    }

    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public static string T(string english, string thai) { return Thai ? thai : english; }

    static readonly PrivateFontCollection Fonts = new PrivateFontCollection();
    static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>();

    static Ui()
    {
        foreach (string name in new[] { "Mitr-Regular.ttf", "Mitr-SemiBold.ttf" })
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (stream == null) continue;
                byte[] data = new BinaryReader(stream).ReadBytes((int)stream.Length);
                IntPtr memory = Marshal.AllocCoTaskMem(data.Length); // must outlive the collection: never freed
                Marshal.Copy(data, 0, memory, data.Length);
                Fonts.AddMemoryFont(memory, data.Length);
            }
        }
        Apply(0);
    }

    public static Color Hex(string rgb) { return ColorTranslator.FromHtml("#" + rgb); }

    public static Font Font(float size, bool semiBold)
    {
        string key = size + (semiBold ? "b" : "r");
        Font font;
        if (Cache.TryGetValue(key, out font)) return font;
        string wanted = semiBold ? "Mitr SemiBold" : "Mitr";
        foreach (FontFamily family in Fonts.Families)
            if (family.Name == wanted) font = new Font(family, size);
        if (font == null) font = new Font("Leelawadee UI", size, semiBold ? FontStyle.Bold : FontStyle.Regular);
        Cache[key] = font;
        return font;
    }

    public static void Text(Graphics g, string text, float size, bool semiBold, Color color, Rectangle r,
        StringAlignment align = StringAlignment.Near)
    {
        using (SolidBrush brush = new SolidBrush(color))
        using (StringFormat format = new StringFormat(StringFormatFlags.NoWrap))
        {
            format.Alignment = align;
            format.LineAlignment = StringAlignment.Center;
            format.Trimming = StringTrimming.EllipsisCharacter;
            // Thai marks sit above and below the line, so give the layout box some slack.
            Rectangle roomy = new Rectangle(r.X, r.Y - 4, r.Width, r.Height + 8);
            g.DrawString(text, Font(size, semiBold), brush, roomy, format);
        }
    }

    public static GraphicsPath Round(Rectangle r, int radius)
    {
        int d = radius * 2;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Fill(Graphics g, Rectangle r, int radius, Color color)
    {
        using (GraphicsPath path = Round(r, radius))
        using (SolidBrush brush = new SolidBrush(color))
            g.FillPath(brush, path);
    }

    public static void Stroke(Graphics g, Rectangle r, int radius, Color color, float width = 1)
    {
        using (GraphicsPath path = Round(r, radius))
        using (Pen pen = new Pen(color, width))
            g.DrawPath(pen, path);
    }


    public static void Dot(Graphics g, int x, int y, int size, Color color)
    {
        using (SolidBrush brush = new SolidBrush(color)) g.FillEllipse(brush, x, y, size, size);
    }

    public static void Background(Graphics g, Rectangle r)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (SolidBrush brush = new SolidBrush(Back))
            g.FillRectangle(brush, r);
    }

    // Three windows running side by side, drawn on a 100 x 100 grid. With a tile it is the app icon (app.ico is
    // rendered from this); without one it is the bare mark for use on a window of the current theme.
    public static void Logo(Graphics g, Rectangle r, bool tile)
    {
        GraphicsState state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(r.X, r.Y);
        g.ScaleTransform(r.Width / 100f, r.Height / 100f);
        Color ground = tile ? Hex("1B1B1B") : Back, mint = tile ? Hex("8CC8A8") : Primary,
            line = tile ? Hex("F2F2F2") : Ink, far = tile ? Hex("9E9E9E") : Muted;
        if (tile) Fill(g, new Rectangle(0, 0, 100, 100), 22, ground);
        else { g.TranslateTransform(50, 50); g.ScaleTransform(1.18f, 1.18f); g.TranslateTransform(-51, -51); }

        Window(g, new Rectangle(38, 14, 48, 48), ground, far, far);
        Window(g, new Rectangle(27, 24, 52, 52), ground, line, mint);
        Window(g, new Rectangle(13, 35, 58, 52), ground, line, mint);
        using (SolidBrush brush = new SolidBrush(ground))
            for (int i = 0; i < 3; i++) g.FillEllipse(brush, 21 + i * 8, 40, 5, 5);
        using (SolidBrush brush = new SolidBrush(mint))
            g.FillPolygon(brush, new[] { new Point(35, 57), new Point(56, 68), new Point(35, 79) });
        g.Restore(state);
    }

    // The gap around each window keeps it apart from the one behind.
    static void Window(Graphics g, Rectangle r, Color ground, Color line, Color bar)
    {
        Fill(g, Rectangle.Inflate(r, 4, 4), 11, ground);
        using (GraphicsPath path = Round(r, 8))
        {
            GraphicsState state = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            using (SolidBrush brush = new SolidBrush(bar)) g.FillRectangle(brush, r.X, r.Y, r.Width, 15);
            g.Restore(state);
        }
        Stroke(g, r, 8, line, 4.5f);
    }
}

// A borderless, fully painted window. Painting records the clickable areas it draws.
class NeonWindow : Form
{
    class Area
    {
        public Rectangle Bounds;
        public Action Click, DoubleClick;
    }

    const int Grip = 6;
    readonly List<Area> areas = new List<Area>();
    protected Point Mouse = new Point(-1, -1);
    protected bool Resizable;

    // Animations: each named value slides between 0 and 1. The frame timer only runs while one is moving.
    readonly Dictionary<string, float> values = new Dictionary<string, float>();
    readonly System.Windows.Forms.Timer frames = new System.Windows.Forms.Timer { Interval = 15 };
    readonly Stopwatch clock = Stopwatch.StartNew();
    protected float Elapsed; // milliseconds since the last frame of a running animation
    protected bool Moving;

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);

    public NeonWindow(int width, int height)
    {
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(width, height);
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Ui.Back;
        // A hidden window is never painted, so the paint could not stop the timer itself.
        frames.Tick += delegate { if (Visible && WindowState != FormWindowState.Minimized) Invalidate(); else frames.Stop(); };
        Shape();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) frames.Dispose();
        base.Dispose(disposing);
    }

    void Shape()
    {
        if (WindowState == FormWindowState.Minimized || Width < 40 || Height < 40) return;
        Region old = Region;
        if (WindowState == FormWindowState.Maximized) Region = null;
        else using (GraphicsPath path = Ui.Round(new Rectangle(0, 0, Width, Height), 10))
            Region = new Region(path);
        if (old != null) old.Dispose();
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); Shape(); }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.Style |= 0x20000; // WS_MINIMIZEBOX: lets the taskbar button minimise a borderless window
            return p;
        }
    }

    // A window without a border has to tell Windows where its resize edges are.
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x84 || !Resizable || WindowState != FormWindowState.Normal) return; // WM_NCHITTEST
        long l = m.LParam.ToInt64();
        Point p = PointToClient(new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF)));
        int column = p.X < Grip ? 1 : p.X >= ClientSize.Width - Grip ? 2 : 0;
        int row = p.Y < Grip ? 1 : p.Y >= ClientSize.Height - Grip ? 2 : 0;
        int[] codes = { 0, 10, 11, 12, 13, 14, 15, 16, 17 }; // HTLEFT .. HTBOTTOMRIGHT
        if (row != 0 || column != 0) m.Result = (IntPtr)codes[row * 3 + column];
    }

    protected float Animate(string key, bool on, float milliseconds)
    {
        float value, target = on ? 1 : 0;
        values.TryGetValue(key, out value);
        float step = Elapsed / milliseconds;
        value = on ? Math.Min(1, value + step) : Math.Max(0, value - step);
        values[key] = value;
        if (value != target) Moving = true;
        return 1 - (1 - value) * (1 - value) * (1 - value); // ease out
    }

    protected void SetAnimation(string key, float value) { values[key] = value; }
    protected void Forget(string key) { values.Remove(key); }

    protected bool Over(Rectangle r) { return r.Contains(Mouse); }

    protected void Clickable(Rectangle bounds, Action click, Action doubleClick = null)
    {
        areas.Add(new Area { Bounds = bounds, Click = click, DoubleClick = doubleClick });
    }

    // The area painted last is on top, so it wins.
    Area At(Point point)
    {
        for (int i = areas.Count - 1; i >= 0; i--)
            if (areas[i].Bounds.Contains(point)) return areas[i];
        return null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (ClientSize.Width < 40 || ClientSize.Height < 40) return;
        Elapsed = frames.Enabled ? Math.Min(50, (float)clock.Elapsed.TotalMilliseconds) : 0;
        clock.Restart();
        Moving = false;
        areas.Clear();
        Prepare();
        Ui.Background(e.Graphics, ClientRectangle);
        if (WindowState != FormWindowState.Maximized)
            Ui.Stroke(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 10, Ui.Border);
        Draw(e.Graphics);
        frames.Enabled = Moving;
    }

    protected virtual void Prepare() { }
    protected virtual void Draw(Graphics g) { }
    protected virtual void ToggleMaximize() { }

    Point? pulling; // where a drag on a maximised title bar started

    void DragWindow()
    {
        ReleaseCapture();
        SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // drag as if by a title bar
    }

    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pulling = null; }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Dragging a maximised window restores it under the cursor, once the mouse has really moved.
        Size slack = SystemInformation.DragSize;
        if (pulling != null && e.Button == MouseButtons.Left
            && (Math.Abs(e.X - pulling.Value.X) > slack.Width || Math.Abs(e.Y - pulling.Value.Y) > slack.Height))
        {
            float across = (float)e.X / Width;
            int down = pulling.Value.Y;
            pulling = null;
            ToggleMaximize();
            Location = new Point(MousePosition.X - (int)(across * Width), MousePosition.Y - down);
            DragWindow();
            return;
        }

        Mouse = e.Location;
        Cursor = At(e.Location) != null ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { Mouse = new Point(-1, -1); Invalidate(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || At(e.Location) != null || e.Y > (Resizable ? 72 : 48)) return;
        if (e.Clicks == 2) { ToggleMaximize(); return; }
        if (WindowState == FormWindowState.Maximized) pulling = e.Location;
        else DragWindow();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        Area area = At(e.Location);
        if (e.Button == MouseButtons.Left && area != null && area.Click != null) area.Click();
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        Area area = At(e.Location);
        if (e.Button == MouseButtons.Left && area != null && area.DoubleClick != null) area.DoubleClick();
    }

    protected void ActionButton(Graphics g, string key, Rectangle r, string text, Color fill, Color ink, Action click)
    {
        float hover = Animate(key, Over(r), 120);
        Ui.Fill(g, r, 7, Ui.Blend(fill, Ui.Ink, hover * 0.15f));
        Ui.Text(g, text, 9, true, ink, r, StringAlignment.Center);
        Clickable(r, click);
    }
}

class Account
{
    public Process Process;
    public int Pid;
    public DateTime? Started;
    public string Memory = "-";
    public long UserId;
    public string DisplayName, UserName;
    public Image Avatar;
    public bool AvatarFailed;
    public DateTime NextTry;
    public ClientLog Log;
    public string Problem; // why the game dropped it, or null while all is well
    public bool Lowered;   // its priority is below normal because of the background saver
    public DateTime? RejoinAt;       // when auto rejoin will start the game again
    public int Attempts;             // auto rejoins within the current window of time
    public DateTime AttemptsSince;
    public string GameName;          // the experience, from its place id
    public long GamePlace;           // the place GameName belongs to
    public DateTime GameNextTry;
    public double Cpu;               // percent of the whole machine, over the last tick
    public TimeSpan CpuUsed;
    public DateTime CpuAt;
    public long Bytes;     // working set, for the total

    public string CpuText { get { return CpuAt == DateTime.MinValue ? "-" : (int)Math.Round(Cpu) + "%"; } }

    public long PlaceId { get { return Log == null ? 0 : Log.PlaceId; } }

    public string Nickname { get { return UserId > 0 ? Nicknames.Get(UserId) : null; } }
    public string Label { get { return Nickname ?? DisplayName ?? "PID " + Pid; } }

    public string ProblemText
    {
        get
        {
            if (Problem == null) return null;
            return Problem.Contains("another device")
                ? Ui.T("Kicked: this account joined from somewhere else", "ถูกเตะ: บัญชีนี้เข้าเกมจากที่อื่น")
                : Ui.T("Disconnected: ", "หลุดจากเกม: ") + Problem;
        }
    }

    public string Title
    {
        get
        {
            return DisplayName ?? (UserId > 0 ? Ui.T("Loading account...", "กำลังโหลดข้อมูลบัญชี...")
                : Ui.T("Waiting for account", "กำลังรอข้อมูลบัญชี"));
        }
    }

    public string StartTime { get { return Started == null ? "-" : Started.Value.ToString("HH:mm:ss"); } }

    // Time since the client started, which is what Windows knows; menus and loading count too.
    public string PlayTime(DateTime now)
    {
        if (Started == null) return "-";
        return (int)Math.Max(0, (now - Started.Value).TotalMinutes) + Ui.T(" min", " นาที");
    }
}

class CloseDialog : NeonWindow
{
    readonly Account account;

    public CloseDialog(Account account) : base(368, 248)
    {
        this.account = account;
        Text = Ui.T("Close this window?", "ยืนยันการปิดหน้าต่าง");
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
    }

    // Enter and Escape both cancel: ending a game takes a deliberate click.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) DialogResult = DialogResult.Cancel;
    }

    protected override void Draw(Graphics g)
    {
        Ui.Text(g, Text, 12, true, Ui.Ink, new Rectangle(20, 16, 328, 30), StringAlignment.Center);
        Ui.Text(g, account.DisplayName ?? "Roblox", 12, true, Ui.Ink, new Rectangle(20, 62, 328, 26), StringAlignment.Center);
        string who = (account.UserName == null ? "" : "@" + account.UserName + " · ") + "PID: " + account.Pid;
        Ui.Text(g, who, 9, false, Ui.Muted, new Rectangle(20, 90, 328, 20), StringAlignment.Center);
        Ui.Text(g, Ui.T("Do you want to close this Roblox window?", "ต้องการปิดหน้าต่าง Roblox นี้หรือไม่?"), 10, false, Ui.Ink,
            new Rectangle(20, 124, 328, 24), StringAlignment.Center);
        Ui.Text(g, Ui.T("The game in it closes immediately.", "เกมในหน้าต่างนี้จะถูกปิดทันที"), 9, false, Ui.Danger,
            new Rectangle(20, 150, 328, 22), StringAlignment.Center);
        ActionButton(g, "cancel", new Rectangle(20, 192, 158, 36), Ui.T("Cancel", "ยกเลิก"), Ui.Neutral, Ui.Ink,
            delegate { DialogResult = DialogResult.Cancel; });
        ActionButton(g, "yes", new Rectangle(190, 192, 158, 36), Ui.T("Close window", "ปิดหน้าต่าง"), Ui.Primary, Ui.OnPrimary,
            delegate { DialogResult = DialogResult.Yes; });
    }
}

class NicknameDialog : NeonWindow
{
    readonly TextBox input = new TextBox { BorderStyle = BorderStyle.None, MaxLength = 24 };
    readonly string original;

    public string Value { get { return input.Text; } }

    public NicknameDialog(Account account) : base(368, 200)
    {
        original = account.UserName != null ? "@" + account.UserName : "ID " + account.UserId;
        if (account.DisplayName != null) original = account.DisplayName + " · " + original;
        Text = Ui.T("Edit nickname", "แก้ชื่อเล่น");
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
        input.Font = Ui.Font(11, false);
        input.BackColor = Ui.Back;
        input.ForeColor = Ui.Ink;
        input.SetBounds(32, 72, 304, 24);
        input.Text = account.Nickname ?? "";
        Controls.Add(input);
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); input.Focus(); input.SelectAll(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Escape) return;
        e.SuppressKeyPress = true; // no beep from the text box
        DialogResult = e.KeyCode == Keys.Enter ? DialogResult.OK : DialogResult.Cancel;
    }

    protected override void Draw(Graphics g)
    {
        Ui.Text(g, Text, 13.5f, true, Ui.Ink, new Rectangle(20, 12, 290, 30));
        Ui.Text(g, Ui.T("Leave empty to remove the nickname.", "เว้นว่างเพื่อลบชื่อเล่น"), 9, false, Ui.Muted,
            new Rectangle(20, 40, 328, 20));

        Rectangle exit = new Rectangle(328, 12, 28, 28);
        float over = Animate("exit", Over(exit), 120);
        if (over > 0) Ui.Fill(g, exit, 6, Color.FromArgb((int)(over * 255), Ui.CardHover));
        using (Pen pen = new Pen(Ui.Blend(Ui.Muted, Ui.Ink, over), 1.5f))
        {
            g.DrawLine(pen, exit.X + 9, exit.Y + 9, exit.X + 19, exit.Y + 19);
            g.DrawLine(pen, exit.X + 19, exit.Y + 9, exit.X + 9, exit.Y + 19);
        }
        Clickable(exit, delegate { DialogResult = DialogResult.Cancel; });

        Rectangle box = new Rectangle(20, 64, 328, 40);
        Ui.Fill(g, box, 6, Ui.Back);
        Ui.Stroke(g, box, 6, Ui.Border);
        Ui.Text(g, Ui.T("Original name: ", "ชื่อเดิม: ") + original, 9, false, Ui.Muted, new Rectangle(20, 112, 328, 20));
        ActionButton(g, "cancel", new Rectangle(164, 148, 88, 34), Ui.T("Cancel", "ยกเลิก"), Ui.Neutral, Ui.Ink,
            delegate { DialogResult = DialogResult.Cancel; });
        ActionButton(g, "save", new Rectangle(260, 148, 88, 34), Ui.T("Save", "บันทึก"), Ui.Primary, Ui.OnPrimary,
            delegate { DialogResult = DialogResult.OK; });
    }
}

// A themed stand-in for MessageBox: a title, a wrapped message, and Yes/No or a single OK.
class MessageDialog : NeonWindow
{
    readonly string message;
    readonly bool question;

    public MessageDialog(string title, string message, bool question) : base(440, 250)
    {
        Text = title;
        this.message = message;
        this.question = question;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        TopMost = true; // shown before any other window of ours exists
    }

    public static bool Ask(string message)
    {
        using (MessageDialog d = new MessageDialog("MultiRoblox", message, true))
            return d.ShowDialog() == DialogResult.Yes;
    }

    public static void Tell(string message)
    {
        using (MessageDialog d = new MessageDialog("MultiRoblox", message, false))
            d.ShowDialog();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) DialogResult = question ? DialogResult.No : DialogResult.OK;
        else if (e.KeyCode == Keys.Enter) DialogResult = question ? DialogResult.Yes : DialogResult.OK;
    }

    protected override void Draw(Graphics g)
    {
        Ui.Text(g, Text, 13.5f, true, Ui.Ink, new Rectangle(24, 14, 290, 30));
        using (Pen line = new Pen(Ui.Border))
        {
            g.DrawLine(line, 24, 54, Width - 24, 54);
            g.DrawLine(line, 24, Height - 70, Width - 24, Height - 70);
        }

        // The first paragraph explains; the last is the question, set apart and bolder.
        string[] parts = message.Split(new[] { "\n\n" }, 2, StringSplitOptions.None);
        int width = Width - 48;
        float y = 70;
        using (StringFormat format = new StringFormat())
            for (int i = 0; i < parts.Length; i++)
            {
                bool ask = i == 1;
                Font font = Ui.Font(ask ? 11 : 10, ask);
                using (SolidBrush brush = new SolidBrush(ask ? Ui.Ink : Ui.Muted))
                {
                    SizeF size = g.MeasureString(parts[i], font, width, format);
                    g.DrawString(parts[i], font, brush, new RectangleF(24, y, width, size.Height + 4), format);
                    y += size.Height + 16;
                }
            }

        int top = Height - 56;
        if (question)
        {
            ActionButton(g, "no", new Rectangle(Width - 24 - 88 - 8 - 88, top, 88, 36), Ui.T("No", "ไม่"), Ui.Neutral, Ui.Ink,
                delegate { DialogResult = DialogResult.No; });
            ActionButton(g, "yes", new Rectangle(Width - 24 - 88, top, 88, 36), Ui.T("Yes", "ใช่"), Ui.Primary, Ui.OnPrimary,
                delegate { DialogResult = DialogResult.Yes; });
        }
        else
            ActionButton(g, "ok", new Rectangle(Width - 24 - 88, top, 88, 36), "OK", Ui.Primary, Ui.OnPrimary,
                delegate { DialogResult = DialogResult.OK; });
    }
}

class MainForm : NeonWindow
{
    const int ListTop = 88, Footer = 32, Gap = 12, Pad = 16;
    static int CardHeight { get { return Settings.Compact ? 64 : 152; } }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus // MEMORYSTATUSEX
    {
        public uint Length, Load; // dwLength, dwMemoryLoad: percent of physical memory in use
        public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    int memoryLoad;

    readonly List<Account> accounts = new List<Account>();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 2000 };
    readonly NotifyIcon tray = new NotifyIcon { Text = "MultiRoblox" };
    FormWindowState restoreTo = FormWindowState.Normal;
    int scroll, activePid, scanning;
    float shownScroll;
    bool settingsOpen;
    string hovered, tip;          // the switch under the mouse, and the explanation to draw for it
    Rectangle tipAnchor;
    readonly Stopwatch hoverTime = new Stopwatch();

    public MainForm() : base(480, 654)
    {
        Text = "MultiRoblox";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(480, 630);
        Resizable = true;
        SetAnimation("theme", Ui.LightMode ? 1 : 0);
        PlaceWhereItWas();
        timer.Tick += delegate { Sync(); };

        tray.Icon = Icon;
        tray.ContextMenuStrip = new ContextMenuStrip();
        tray.DoubleClick += delegate { Restore(); };
        tray.BalloonTipClicked += delegate
        {
            Account offer = rejoinOffer;
            rejoinOffer = null;
            if (offer != null) Rejoin(offer);
        };
        BuildTrayMenu();
    }

    void ToggleCookieLock()
    {
        bool on = !CookieLock.Held;
        if (!CookieLock.Set(on))
            MessageBox.Show(this, Ui.T("Could not lock the Roblox cookie file. It may be in use; try again in a moment.",
                "ล็อกไฟล์ cookie ของ Roblox ไม่ได้ อาจมีโปรแกรมใช้อยู่ ลองใหม่อีกครั้ง"), "MultiRoblox");
        CookieLock.Wanted = CookieLock.Held;
        Settings.Save();
        Invalidate();
    }

    void BuildTrayMenu()
    {
        tray.ContextMenuStrip.Items.Clear();
        tray.ContextMenuStrip.Items.Add(Ui.T("Open", "เปิดหน้าต่าง"), null, delegate { Restore(); });
        tray.ContextMenuStrip.Items.Add(Ui.T("Exit", "ออกจากโปรแกรม"), null, delegate { Close(); });
    }

    void Restore()
    {
        Show();
        WindowState = restoreTo;
        Activate();
    }

    // So that opening from the tray brings back a maximised window as it was.
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState != FormWindowState.Minimized) restoreTo = WindowState;
    }

    protected override void ToggleMaximize()
    {
        if (WindowState == FormWindowState.Maximized) { WindowState = FormWindowState.Normal; return; }
        Screen screen = Screen.FromControl(this);
        Rectangle area = screen.WorkingArea;
        area.Offset(-screen.Bounds.X, -screen.Bounds.Y);
        MaximizedBounds = area; // without this a borderless window covers the taskbar
        WindowState = FormWindowState.Maximized;
    }

    string newVersion;
    bool startMaximised;

    // Only if enough of it is still on a screen: monitors come and go.
    void PlaceWhereItWas()
    {
        if (Settings.Window == null) return;
        string[] part = Settings.Window.Substring("window=".Length).Split(',');
        int x, y, width, height;
        if (!int.TryParse(part[0], out x) || !int.TryParse(part[1], out y)
            || !int.TryParse(part[2], out width) || !int.TryParse(part[3], out height)) return;
        Rectangle was = new Rectangle(x, y, width, height);
        foreach (Screen screen in Screen.AllScreens)
        {
            Rectangle shared = Rectangle.Intersect(screen.WorkingArea, new Rectangle(x, y, width, 40)); // the title bar
            if (shared.Width < 120 || shared.Height < 20) continue;
            StartPosition = FormStartPosition.Manual;
            Bounds = was;
            startMaximised = part[4] == "1";
            return;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (startMaximised) ToggleMaximize();
        tray.Visible = true;
        Sync();
        timer.Start();
        ThreadPool.QueueUserWorkItem(delegate { newVersion = MultiRoblox.NewerRelease(); Repaint(); });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        Rectangle b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        bool maximised = (WindowState == FormWindowState.Minimized ? restoreTo : WindowState) == FormWindowState.Maximized;
        Settings.Window = "window=" + b.X + "," + b.Y + "," + b.Width + "," + b.Height + "," + (maximised ? 1 : 0);
        Settings.Save();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ApplyPriorities(true); // leave every window at normal priority
        timer.Dispose(); tray.Dispose(); base.OnFormClosed(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape && settingsOpen) { settingsOpen = false; Invalidate(); }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        scroll -= e.Delta / 2;
        Invalidate();
    }

    void Sync()
    {
        Dictionary<int, Process> live = new Dictionary<int, Process>();
        foreach (Process p in Process.GetProcessesByName(MultiRoblox.ProcessName)) live[p.Id] = p;

        for (int i = accounts.Count - 1; i >= 0; i--)
        {
            Account account = accounts[i];
            Process p;
            if (!live.TryGetValue(account.Pid, out p))
            {
                NoteGone(account);
                if (account.Avatar != null) account.Avatar.Dispose();
                Forget("card" + account.Pid);
                accounts.RemoveAt(i);
                continue;
            }
            account.Process = p;
            live.Remove(account.Pid);
        }

        foreach (Process p in live.Values)
        {
            Account account = new Account { Process = p, Pid = p.Id };
            try { account.Started = p.StartTime; }
            catch (Exception) { } // access denied, or it just exited
            accounts.Add(account);
        }

        IntPtr front = GetForegroundWindow();
        foreach (Account account in accounts)
        {
            try
            {
                account.Process.Refresh();
                account.Bytes = account.Process.WorkingSet64;
                account.Memory = (account.Bytes / (1024 * 1024)) + " MB";
                TimeSpan used = account.Process.TotalProcessorTime;
                DateTime at = DateTime.Now;
                double wall = (at - account.CpuAt).TotalMilliseconds;
                if (account.CpuAt != DateTime.MinValue && wall > 0)
                    account.Cpu = Math.Max(0, Math.Min(100, (used - account.CpuUsed).TotalMilliseconds / wall / Environment.ProcessorCount * 100));
                account.CpuUsed = used;
                account.CpuAt = at;
                if (front != IntPtr.Zero && account.Process.MainWindowHandle == front) activePid = account.Pid;
            }
            catch (Exception) { } // exited since the listing: the next tick drops it
        }

        MemoryStatus status = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
        if (GlobalMemoryStatusEx(ref status)) memoryLoad = (int)status.Load;
        ApplyPriorities();
        AutoRejoin();
        Identify();
        Invalidate();
    }

    // A window that vanished without this app closing it. A normal exit (code 0) is the user closing it; anything else is told.
    void NoteGone(Account account)
    {
        if (MultiRoblox.Killed.Remove(account.Pid)) return;
        try
        {
            if (!account.Process.HasExited || account.Process.ExitCode == 0) return;
        }
        catch (Exception) { return; } // no access to its exit code: say nothing rather than guess
        Alert(account.Label, account.PlaceId > 0
            ? Ui.T("This window closed unexpectedly. Click here to rejoin.", "หน้าต่างนี้ปิดไปเอง กดที่นี่เพื่อเข้าเกมใหม่")
            : Ui.T("This window closed unexpectedly.", "หน้าต่างนี้ปิดไปเอง"), account.PlaceId > 0 ? account : null);
    }

    // At most three automatic rejoins per window in ten minutes: a game that keeps dropping it must not be hammered.
    void AutoRejoin()
    {
        DateTime now = DateTime.Now;
        foreach (Account account in accounts)
        {
            if (account.RejoinAt == null || now < account.RejoinAt.Value) continue;
            account.RejoinAt = null;
            if (!Settings.AutoRejoin || account.Problem == null) continue;
            if (now - account.AttemptsSince > TimeSpan.FromMinutes(10)) { account.Attempts = 0; account.AttemptsSince = now; }
            if (account.Attempts >= 3)
            {
                Alert(account.Label, Ui.T("Auto rejoin stopped: the game keeps dropping this window.",
                    "หยุดเข้าใหม่อัตโนมัติ: เกมหลุดบ่อยเกินไป"));
                continue;
            }
            account.Attempts++;
            Alert(account.Label, Ui.T("Rejoining the game...", "กำลังเข้าเกมใหม่..."));
            Rejoin(account);
        }
    }

    // Reading logs and calling Roblox can take seconds, so it runs off the UI thread, one pass at a time.
    void Identify()
    {
        List<Account> todo = new List<Account>(accounts);
        if (todo.Count == 0 || Interlocked.Exchange(ref scanning, 1) == 1) return;

        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                Dictionary<int, string> logs = todo.Exists(delegate(Account a) { return a.Log == null; })
                    ? RobloxData.LogsByProcess() : new Dictionary<int, string>();
                foreach (Account account in todo) Follow(account, logs);
            }
            finally { Interlocked.Exchange(ref scanning, 0); }
        });
    }

    // Reads what the client has logged since last time: which account it is on, and whether the game dropped it.
    void Follow(Account account, Dictionary<int, string> logs)
    {
        if (account.Log == null)
        {
            string file;
            if (!logs.TryGetValue(account.Pid, out file)) return;
            account.Log = new ClientLog(file);
        }

        bool firstRead = !account.Log.Started; // what happened before the app looked is not news
        if (account.Log.Read())
        {
            if (account.Log.UserId != account.UserId)
            {
                bool switched = account.UserId > 0;
                string before = switched ? account.Label : null;
                account.UserId = account.Log.UserId;
                account.DisplayName = account.UserName = null;
                account.Avatar = null; // not disposed: the window may be drawing it right now
                account.NextTry = DateTime.MinValue;
                if (switched)
                    Alert(Ui.T("A window changed account", "หน้าต่างเปลี่ยนบัญชี"),
                        before + Ui.T(" is now another account. Check its card.", " กลายเป็นบัญชีอื่น ดูที่การ์ด"));
            }
            string problem = account.Log.Problem;
            bool news = problem != null && account.Problem == null && !firstRead;
            account.Problem = problem;
            if (news) Alert(account.Label, account.ProblemText, account.PlaceId > 0 && !problem.Contains("another device") ? account : null);
            // A kick for joining from another device is not retried: the account is in use elsewhere, so it would only loop.
            if (news && Settings.AutoRejoin && account.PlaceId > 0 && !problem.Contains("another device"))
                account.RejoinAt = DateTime.Now.AddSeconds(10);
            if (problem == null) account.RejoinAt = null; // it recovered by itself
            Repaint();
        }

        if (account.PlaceId > 0 && account.GamePlace != account.PlaceId && DateTime.Now >= account.GameNextTry)
        {
            RobloxData.LoadGame(account);
            if (account.GamePlace != account.PlaceId) account.GameNextTry = DateTime.Now.AddSeconds(30);
            Repaint();
        }

        if (account.UserId == 0 || DateTime.Now < account.NextTry
            || (account.UserName != null && account.Avatar != null)) return;
        if (account.UserName == null) RobloxData.LoadName(account);
        Repaint();
        if (account.Avatar == null) RobloxData.LoadAvatar(account);
        if (account.UserName == null || account.Avatar == null) account.NextTry = DateTime.Now.AddSeconds(30);
        Repaint();
    }

    Account rejoinOffer; // clicking the balloon starts this one's game again

    // With an account given, clicking the balloon rejoins its game.
    void Alert(string title, string text, Account offer = null)
    {
        if (!IsHandleCreated || IsDisposed) return;
        BeginInvoke((MethodInvoker)delegate
        {
            rejoinOffer = offer;
            tray.ShowBalloonTip(5000, title, text, ToolTipIcon.Warning);
        });
    }

    void Repaint()
    {
        if (IsHandleCreated && !IsDisposed) Invalidate(); // Invalidate is safe to call from another thread
    }

    void Rename(Account account)
    {
        using (NicknameDialog dialog = new NicknameDialog(account))
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (!Nicknames.Set(account.UserId, dialog.Value))
                MessageBox.Show(this, Ui.T("The nickname could not be saved. It lasts until the app closes.",
                    "บันทึกชื่อเล่นไม่ได้ จะใช้ได้จนกว่าจะปิดโปรแกรม"), "MultiRoblox");
        }
        Invalidate();
    }

    void Switch(Account account)
    {
        try
        {
            account.Process.Refresh();
            IntPtr window = account.Process.MainWindowHandle;
            if (window == IntPtr.Zero) return;
            if (IsIconic(window)) ShowWindow(window, 9); // 9 = restore
            SetForegroundWindow(window);
            activePid = account.Pid;
            ApplyPriorities();
            Invalidate();
        }
        catch (InvalidOperationException) { } // the game just exited
    }

    // Starts the same place again in a new window. Roblox picks the account itself: the one currently signed in.
    void Rejoin(Account account)
    {
        try { Process.Start("roblox://experiences/start?placeId=" + account.PlaceId); }
        catch (Exception) { MessageDialog.Tell(Ui.T("Could not start Roblox.", "เปิด Roblox ไม่สำเร็จ")); }
    }

    void Close(Account account)
    {
        using (CloseDialog dialog = new CloseDialog(account))
            if (dialog.ShowDialog(this) != DialogResult.Yes) return;
        MultiRoblox.Kill(account.Process);
        Sync();
    }

    protected override void Prepare() { Ui.Apply(Animate("theme", Ui.LightMode, 250)); }

    protected override void Draw(Graphics g)
    {
        float view = Animate("view", settingsOpen, 220);
        tip = null;
        bool list = view < 0.5f;
        float shown = list ? 1 - view * 2 : view * 2 - 1;
        GraphicsState state = g.Save();
        g.SetClip(new Rectangle(1, ListTop - 8, ClientSize.Width - 2, ClientSize.Height - ListTop - Footer + 8));
        g.TranslateTransform((list ? -16 : 16) * (1 - shown), 0, MatrixOrder.Append);
        if (list) DrawList(g); else DrawSettings(g);
        g.Restore(state);
        if (shown < 1)
            using (SolidBrush veil = new SolidBrush(Color.FromArgb((int)((1 - shown) * 255), Ui.Back)))
                g.FillRectangle(veil, 1, ListTop - 8, ClientSize.Width - 2, ClientSize.Height - ListTop - Footer + 8);
        DrawHeader(g);
        DrawFooter(g);
        DrawTip(g);
    }

    // The hover backdrop of a header button; returns the colour for its icon.
    Color HeaderButton(Graphics g, string key, Rectangle r, Action click)
    {
        float hover = Animate(key, Over(r), 120);
        if (hover > 0) Ui.Fill(g, r, 6, Color.FromArgb((int)(hover * 255), Ui.CardHover));
        Clickable(r, click);
        return Ui.Blend(Ui.Muted, Ui.Ink, hover);
    }

    void DrawHeader(Graphics g)
    {
        int w = ClientSize.Width;
        using (Pen divider = new Pen(Ui.Border)) g.DrawLine(divider, 0, ListTop - 10, w, ListTop - 10);
        Ui.Logo(g, new Rectangle(14, 12, 34, 34), false);
        Ui.Text(g, "MultiRoblox", 13.5f, true, Ui.Ink, new Rectangle(54, 12, w - 240, 30));

        string count = accounts.Count + Ui.T(accounts.Count == 1 ? " window" : " windows", " หน้าต่าง");
        Ui.Dot(g, 19, 55, 7, Ui.Success);
        Ui.Text(g, Ui.T("Unlocked · keep this app open · ", "ปลดล็อกแล้ว · เปิดโปรแกรมนี้ไว้ขณะเล่น · ") + count,
            8.25f, false, Ui.Muted, new Rectangle(32, 48, w - 44, 20));

        // Switches between the full cards and one slim row per window.
        Rectangle layout = new Rectangle(w - 208, 12, 28, 28);
        using (Pen pen = new Pen(HeaderButton(g, "layout", layout, delegate { Settings.Compact = !Settings.Compact; Settings.Save(); scroll = 0; Invalidate(); }), 1.5f))
            for (int i = 0; i < 3; i++)
                g.DrawLine(pen, layout.X + 8, layout.Y + 9 + i * 5, layout.X + 20, layout.Y + 9 + i * 5);

        Rectangle gear = new Rectangle(w - 176, 12, 28, 28), hide = new Rectangle(w - 144, 12, 28, 28),
            minimise = new Rectangle(w - 112, 12, 28, 28), maximise = new Rectangle(w - 80, 12, 28, 28),
            exit = new Rectangle(w - 48, 12, 28, 28);

        Color ink = HeaderButton(g, "gear", gear, delegate { settingsOpen = !settingsOpen; Invalidate(); });
        float turn = Animate("gear-turn", settingsOpen, 220);
        DrawGear(g, gear.X + 14, gear.Y + 14, turn * 45, Ui.Blend(ink, Ui.Ink, turn));

        // Hide to the notification area: an arrow dropping into a tray. The unlock stays held while hidden.
        using (Pen pen = new Pen(HeaderButton(g, "hide", hide, delegate { Hide(); }), 1.5f))
        {
            int cx = hide.X + 14;
            g.DrawLine(pen, cx, hide.Y + 7, cx, hide.Y + 16);
            g.DrawLines(pen, new[] { new Point(cx - 4, hide.Y + 12), new Point(cx, hide.Y + 16), new Point(cx + 4, hide.Y + 12) });
            g.DrawLines(pen, new[] { new Point(cx - 6, hide.Y + 17), new Point(cx - 6, hide.Y + 21),
                new Point(cx + 6, hide.Y + 21), new Point(cx + 6, hide.Y + 17) });
        }

        using (Pen pen = new Pen(HeaderButton(g, "min", minimise, delegate { WindowState = FormWindowState.Minimized; }), 1.5f))
            g.DrawLine(pen, minimise.X + 9, minimise.Y + 15, minimise.X + 19, minimise.Y + 15);

        using (Pen pen = new Pen(HeaderButton(g, "max", maximise, delegate { ToggleMaximize(); }), 1.5f))
        {
            if (WindowState == FormWindowState.Maximized)
            {
                g.DrawRectangle(pen, maximise.X + 9, maximise.Y + 12, 8, 8);
                g.DrawLines(pen, new[] { new Point(maximise.X + 12, maximise.Y + 9), new Point(maximise.X + 20, maximise.Y + 9),
                    new Point(maximise.X + 20, maximise.Y + 17) });
            }
            else g.DrawRectangle(pen, maximise.X + 9, maximise.Y + 9, 10, 10);
        }

        using (Pen pen = new Pen(HeaderButton(g, "exit", exit, delegate { Close(); }), 1.5f))
        {
            g.DrawLine(pen, exit.X + 9, exit.Y + 9, exit.X + 19, exit.Y + 19);
            g.DrawLine(pen, exit.X + 19, exit.Y + 9, exit.X + 9, exit.Y + 19);
        }
    }

    void DrawList(Graphics g)
    {
        int w = ClientSize.Width, height = ClientSize.Height - ListTop - Footer;

        if (accounts.Count == 0)
        {
            DrawEmpty(g, new Rectangle(Pad, ListTop, w - Pad * 2, height));
            return;
        }
        Forget("empty");

        int columns = Math.Max(1, Math.Min(4, (w - Pad * 2 + Gap) / (Settings.Compact ? 300 : 410)));
        int cardWidth = (w - Pad * 2 - (columns - 1) * Gap) / columns;
        int rows = (accounts.Count + columns - 1) / columns;
        int content = rows * (CardHeight + Gap) - Gap;
        scroll = Math.Max(0, Math.Min(scroll, content - height));
        shownScroll += (scroll - shownScroll) * Math.Min(1, Elapsed / 60);
        if (Math.Abs(scroll - shownScroll) < 1) shownScroll = scroll; else Moving = true;

        Rectangle view = new Rectangle(0, ListTop - 3, w, height + 3);
        g.SetClip(view, CombineMode.Intersect);
        for (int i = 0; i < accounts.Count; i++)
        {
            int x = Pad + i % columns * (cardWidth + Gap);
            int y = ListTop + i / columns * (CardHeight + Gap) - (int)shownScroll;
            if (y + CardHeight > ListTop && y < ListTop + height)
                DrawCard(g, accounts[i], new Rectangle(x, y, cardWidth, CardHeight), view);
        }
        g.ResetClip();
    }

    // The version on the left, and a download link in the middle when there is a newer release.
    void DrawFooter(Graphics g)
    {
        int top = ClientSize.Height - Footer, w = ClientSize.Width;
        using (Pen divider = new Pen(Ui.Border)) g.DrawLine(divider, 0, top, w, top);
        int x = Pad;

        // The version; a link to the download when a newer one exists.
        if (newVersion == null)
        {
            Ui.Text(g, "v" + MultiRoblox.Version, 8, false, Ui.Muted, new Rectangle(x, top + 6, 60, 20));
            x += 60;
        }
        else
        {
            string text = "v" + MultiRoblox.Version + " → v" + newVersion + Ui.T(" · update", " · อัปเดต");
            int width = (int)g.MeasureString(text, Ui.Font(8, false)).Width + 4;
            Rectangle link = new Rectangle(x, top + 6, width, 20);
            Color ink = Over(link) ? Ui.Ink : Ui.Link;
            Ui.Text(g, text, 8, false, ink, link);
            using (Pen underline = new Pen(ink)) g.DrawLine(underline, link.X, link.Bottom - 2, link.Right - 4, link.Bottom - 2);
            Clickable(link, delegate
            {
                try { Process.Start(MultiRoblox.Releases); }
                catch (Exception) { MessageBox.Show(this, MultiRoblox.Releases, "MultiRoblox"); } // no browser to open it
            });
            x += width + 8;
        }
        if (accounts.Count == 0) return;

        Rectangle all = new Rectangle(w - Pad - 92, top + 4, 92, 24);
        ActionButton(g, "closeall", all, Ui.T("Close all", "ปิดทั้งหมด"), Ui.Neutral, Ui.Ink, delegate { CloseAll(); });
        int limit = all.X;
        if (accounts.Count > 1)
        {
            Rectangle tile = new Rectangle(all.X - 8 - 72, top + 4, 72, 24);
            ActionButton(g, "tile", tile, Ui.T("Tile", "จัดเรียง"), Ui.Neutral, Ui.Ink, delegate { Tile(); });
            limit = tile.X;
        }

        // Total memory of the game windows; red once the whole machine is nearly out.
        long bytes = 0;
        foreach (Account account in accounts) bytes += account.Bytes;
        bool low = memoryLoad >= 85;
        string ram = "RAM " + (bytes >= 1L << 30 ? (bytes / (double)(1L << 30)).ToString("0.0", CultureInfo.InvariantCulture) + " GB"
            : bytes / (1024 * 1024) + " MB")
            + (low ? Ui.T(" · system memory low", " · หน่วยความจำเครื่องเหลือน้อย") : "");
        Ui.Text(g, ram, 8, low, low ? Ui.Danger : Ui.Muted, new Rectangle(x, top + 6, Math.Max(0, limit - x - 8), 20));
    }

    // Lays the game windows out in a grid over the screen this app is on.
    void Tile()
    {
        List<IntPtr> windows = new List<IntPtr>();
        foreach (Account account in accounts)
        {
            try
            {
                account.Process.Refresh();
                if (account.Process.MainWindowHandle != IntPtr.Zero) windows.Add(account.Process.MainWindowHandle);
            }
            catch (Exception) { } // exited since the listing
        }
        if (windows.Count == 0) return;
        Rectangle area = Screen.FromControl(this).WorkingArea;
        int columns = (int)Math.Ceiling(Math.Sqrt(windows.Count)), rows = (windows.Count + columns - 1) / columns;
        int width = area.Width / columns, height = area.Height / rows;
        for (int i = 0; i < windows.Count; i++)
        {
            ShowWindow(windows[i], 9); // restore a maximised or minimised one first
            SetWindowPos(windows[i], IntPtr.Zero, area.X + i % columns * width, area.Y + i / columns * height, width, height,
                0x0014); // SWP_NOZORDER | SWP_NOACTIVATE
        }
    }

    void CloseAll()
    {
        if (!MessageDialog.Ask(Ui.T("Every game closes immediately. Unsaved progress is lost.\n\nClose all " + accounts.Count + " Roblox windows?",
                "เกมทุกหน้าต่างจะถูกปิดทันที ความคืบหน้าที่ยังไม่บันทึกจะหาย\n\nปิด Roblox ทั้ง " + accounts.Count + " หน้าต่างเลยไหม?")))
            return;
        foreach (Account account in accounts.ToArray()) MultiRoblox.Kill(account.Process);
        Sync();
    }

    // The window being played stays normal; the others yield CPU to it. Off, or with no window in front, nothing is lowered.
    void ApplyPriorities(bool release = false)
    {
        bool anyActive = accounts.Exists(delegate(Account a) { return a.Pid == activePid; });
        foreach (Account account in accounts)
        {
            bool low = !release && Settings.Saver && anyActive && account.Pid != activePid;
            if (low == account.Lowered) continue;
            try
            {
                account.Process.PriorityClass = low ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Normal;
                account.Lowered = low;
            }
            catch (Exception) { } // exited, or not ours to change
        }
    }

    static void DrawGear(Graphics g, int x, int y, float degrees, Color color)
    {
        PointF[] teeth = new PointF[32];
        for (int i = 0; i < teeth.Length; i++)
        {
            double a = (degrees + i * 360.0 / teeth.Length) * Math.PI / 180;
            float radius = i % 4 < 2 ? 8.5f : 6.4f;
            teeth[i] = new PointF(x + (float)Math.Cos(a) * radius, y + (float)Math.Sin(a) * radius);
        }
        using (Pen pen = new Pen(color, 1.5f) { LineJoin = LineJoin.Round })
        {
            g.DrawPolygon(pen, teeth);
            g.DrawEllipse(pen, x - 3, y - 3, 6, 6);
        }
    }

    void DrawSettings(Graphics g)
    {
        int w = ClientSize.Width;
        Rectangle back = new Rectangle(16, 88, 28, 28);
        Color ink = HeaderButton(g, "back", back, delegate { settingsOpen = false; Invalidate(); });
        using (Pen pen = new Pen(ink, 1.6f))
        {
            g.DrawLine(pen, back.X + 7, back.Y + 14, back.X + 21, back.Y + 14);
            g.DrawLines(pen, new[] { new Point(back.X + 13, back.Y + 8), new Point(back.X + 7, back.Y + 14),
                new Point(back.X + 13, back.Y + 20) });
        }
        Ui.Text(g, Ui.T("Settings", "ตั้งค่า"), 15, true, Ui.Ink, new Rectangle(56, 86, w - 72, 32));

        Section(g, 144, Ui.T("Appearance", "หน้าตา"));
        SettingRow(g, "theme", 172, Ui.T("Theme", "ธีม"), Ui.T("Dark or light look", "โทนมืดหรือสว่าง"), !Ui.LightMode,
            Ui.LightMode ? Ui.T("Light", "สว่าง") : Ui.T("Dark", "มืด"),
            Ui.T("Switches between the dark and light look. Dark is the default.",
                 "สลับหน้าตาระหว่างธีมมืดกับธีมสว่าง ค่าเริ่มต้นคือธีมมืด"),
            delegate { Ui.LightMode = !Ui.LightMode; Settings.Save(); });
        SettingRow(g, "language", 244, Ui.T("Thai language", "ภาษาไทย"), Ui.T("Language of the app", "ภาษาของโปรแกรม"),
            Ui.Thai, Ui.T("EN", "TH"),
            Ui.T("Shows the app in English or Thai. English is the default.",
                 "เปลี่ยนภาษาของโปรแกรมระหว่างอังกฤษกับไทย ค่าเริ่มต้นคืออังกฤษ"),
            delegate { Ui.Thai = !Ui.Thai; Settings.Save(); BuildTrayMenu(); });

        Section(g, 324, Ui.T("Accounts", "บัญชี"));
        SettingRow(g, "cookie", 352, Ui.T("Cookie lock", "ล็อก cookie"),
            Ui.T("Try to stop account switching", "ลองกันหน้าต่างสลับบัญชี"), CookieLock.Held,
            CookieLock.Held ? Ui.T("On", "เปิด") : Ui.T("Off", "ปิด"),
            Ui.T("Keeps other programs out of Roblox's cookie file, to try to stop windows switching accounts after a teleport. "
                 + "Turn it on before opening Roblox. Not proven yet; while on, Roblox or Studio may not remember a new login.",
                 "กันโปรแกรมอื่นเข้าถึงไฟล์ cookie ของ Roblox เพื่อลองกันหน้าต่างสลับบัญชีหลัง teleport "
                 + "ควรเปิดก่อนเปิด Roblox ยังไม่ได้พิสูจน์ว่าได้ผล และระหว่างเปิดอยู่ Roblox หรือ Studio อาจจำการล็อกอินใหม่ไม่ได้"),
            delegate { ToggleCookieLock(); });
        SettingRow(g, "autorejoin", 424, Ui.T("Auto rejoin", "เข้าเกมใหม่อัตโนมัติ"),
            Ui.T("Restart the game when it drops a window", "เปิดเกมใหม่เมื่อหน้าต่างหลุด"), Settings.AutoRejoin,
            Settings.AutoRejoin ? Ui.T("On", "เปิด") : Ui.T("Off", "ปิด"),
            Ui.T("When a game disconnects a window, starts the same place again after 10 seconds, up to 3 times in 10 minutes. "
                 + "Roblox uses the account that is signed in, which may not be the account of the dropped window. "
                 + "Kicks for joining from another device are not retried.",
                 "เมื่อเกมตัดหน้าต่างหลุด จะเปิดแมพเดิมใหม่หลังผ่านไป 10 วินาที สูงสุด 3 ครั้งใน 10 นาที "
                 + "Roblox จะใช้บัญชีที่ล็อกอินอยู่ ซึ่งอาจไม่ใช่บัญชีของหน้าต่างที่หลุด "
                 + "ถ้าถูกเตะเพราะเข้าเกมจากที่อื่นจะไม่เข้าใหม่"),
            delegate { Settings.AutoRejoin = !Settings.AutoRejoin; Settings.Save(); });

        Section(g, 504, Ui.T("Performance", "ประสิทธิภาพ"));
        SettingRow(g, "saver", 532, Ui.T("Background saver", "ประหยัดทรัพยากรพื้นหลัง"),
            Ui.T("Lower priority of windows you are not using", "ลดลำดับความสำคัญของหน้าต่างที่ไม่ได้ใช้"), Settings.Saver,
            Settings.Saver ? Ui.T("On", "เปิด") : Ui.T("Off", "ปิด"),
            Ui.T("Runs the Roblox windows you are not playing at below-normal priority, so the one you use gets the CPU first. "
                 + "Nothing is closed or paused. Every window goes back to normal when you turn this off or close the app.",
                 "ให้หน้าต่าง Roblox ที่ไม่ได้เล่นทำงานด้วยลำดับความสำคัญต่ำกว่าปกติ หน้าต่างที่ใช้อยู่จะได้ CPU ก่อน "
                 + "ไม่มีการปิดหรือหยุดเกม และทุกหน้าต่างจะกลับเป็นปกติเมื่อปิดสวิตช์นี้หรือปิดโปรแกรม"),
            delegate { Settings.Saver = !Settings.Saver; Settings.Save(); ApplyPriorities(); });
    }

    void Section(Graphics g, int y, string name)
    {
        Ui.Fill(g, new Rectangle(Pad, y + 3, 4, 14), 2, Ui.Primary);
        Ui.Text(g, name, 9.75f, true, Ui.Ink, new Rectangle(Pad + 10, y, 200, 20));
    }

    void SettingRow(Graphics g, string key, int y, string name, string about, bool on, string state, string explanation,
        Action toggle)
    {
        Rectangle row = new Rectangle(Pad, y, ClientSize.Width - Pad * 2, 64);
        Ui.Fill(g, row, 8, Ui.Card);
        Ui.Stroke(g, row, 8, Ui.Border);
        RowIcon(g, key, row.X + 28, row.Y + 32);
        Ui.Text(g, name, 10.5f, true, Ui.Ink, new Rectangle(row.X + 52, row.Y + 12, row.Width - 190, 22));
        Ui.Text(g, about, 8.25f, false, Ui.Muted, new Rectangle(row.X + 52, row.Y + 35, row.Width - 190, 18));
        Ui.Text(g, state, 9, false, Ui.Muted, new Rectangle(row.Right - 128, row.Y + 21, 58, 22), StringAlignment.Far);

        Rectangle track = new Rectangle(row.Right - 62, row.Y + 20, 48, 24), hit = Rectangle.Inflate(track, 4, 4);
        float slide = Animate(key + "-on", on, 160), hover = Animate(key + "-hover", Over(hit), 120);
        Ui.Fill(g, track, 12, Ui.Blend(Ui.Blend(Ui.Neutral, Ui.Primary, slide), Ui.Ink, hover * 0.12f));
        using (SolidBrush thumb = new SolidBrush(Color.White))
            g.FillEllipse(thumb, track.X + 3 + slide * 24, track.Y + 3, 18, 18);
        Clickable(hit, delegate { toggle(); Invalidate(); });

        if (Over(hit))
        {
            if (hovered != key) { hovered = key; hoverTime.Restart(); }
            tip = explanation;
            tipAnchor = track;
        }
        else if (hovered == key) hovered = null;
    }

    // A moon, a globe or a padlock, centred on (x, y).
    static void RowIcon(Graphics g, string key, int x, int y)
    {
        using (Pen pen = new Pen(Ui.Ink, 1.6f) { LineJoin = LineJoin.Round })
        {
            if (key == "theme")
                using (GraphicsPath moon = new GraphicsPath())
                {
                    moon.AddArc(x - 9, y - 9, 18, 18, -30, 300);
                    moon.AddBezier(x, y - 9, x - 4, y + 1, x + 1, y + 6, x + 8, y - 4);
                    g.DrawPath(pen, moon);
                }
            else if (key == "language")
            {
                g.DrawEllipse(pen, x - 9, y - 9, 18, 18);
                g.DrawEllipse(pen, x - 4, y - 9, 8, 18);
                g.DrawLine(pen, x - 9, y, x + 9, y);
            }
            else if (key == "autorejoin")
            {
                g.DrawArc(pen, x - 8, y - 8, 16, 16, -60, 300);
                g.DrawLines(pen, new[] { new Point(x + 4, y - 9), new Point(x + 8, y - 4), new Point(x + 2, y - 3) });
            }
            else if (key == "saver")
            {
                g.DrawRectangle(pen, x - 6, y - 6, 12, 12);
                for (int i = -1; i <= 1; i += 2)
                    for (int d = -3; d <= 3; d += 6)
                    {
                        g.DrawLine(pen, x + d, y + i * 6, x + d, y + i * 9);
                        g.DrawLine(pen, x + i * 6, y + d, x + i * 9, y + d);
                    }
            }
            else
            {
                g.DrawRectangle(pen, x - 7, y - 1, 14, 10);
                g.DrawArc(pen, x - 5, y - 10, 10, 12, 180, 180);
                g.DrawLine(pen, x - 5, y - 4, x - 5, y - 1);
                g.DrawLine(pen, x + 5, y - 4, x + 5, y - 1);
            }
        }
    }

    // Painted last so nothing covers it. It waits a moment so that passing over a switch does not flash it.
    void DrawTip(Graphics g)
    {
        bool waiting = tip != null && hoverTime.ElapsedMilliseconds < 350;
        if (waiting) Moving = true; // keep frames coming until the delay is over
        if (tip == null || waiting) { Forget("tip"); return; }

        float shown = Animate("tip", true, 120);
        int alpha = (int)(shown * 255);
        Font font = Ui.Font(9, false);
        SizeF size = g.MeasureString(tip, font, 260);
        Rectangle box = new Rectangle(0, 0, 284, (int)size.Height + 20);
        box.X = Math.Max(12, Math.Min(tipAnchor.Right - box.Width, ClientSize.Width - 12 - box.Width));
        box.Y = tipAnchor.Bottom + 8;
        if (box.Bottom > ClientSize.Height - 12) box.Y = tipAnchor.Y - 8 - box.Height;

        Ui.Fill(g, box, 6, Color.FromArgb(alpha, Ui.CardHover));
        Ui.Stroke(g, box, 6, Color.FromArgb(alpha, Ui.Border));
        using (SolidBrush brush = new SolidBrush(Color.FromArgb(alpha, Ui.Ink)))
            g.DrawString(tip, font, brush, new RectangleF(box.X + 12, box.Y + 10, 260, size.Height + 4));
    }

    void DrawEmpty(Graphics g, Rectangle box)
    {
        float appear = Animate("empty", true, 300);
        int alpha = (int)(appear * 255);
        int cx = box.X + box.Width / 2, top = box.Y + box.Height / 2 - 96;
        Ui.Logo(g, new Rectangle(cx - 56, top, 112, 112), false);
        Ui.Text(g, Ui.T("No game windows", "ยังไม่มีหน้าต่างเกม"), 14, true, Color.FromArgb(alpha, Ui.Ink),
            new Rectangle(box.X, top + 124, box.Width, 30), StringAlignment.Center);
        Ui.Text(g, Ui.T("Open Roblox to run multiple accounts.", "เปิด Roblox เพื่อเล่นหลายบัญชี"), 9, false,
            Color.FromArgb(alpha, Ui.Muted), new Rectangle(box.X, top + 158, box.Width, 22), StringAlignment.Center);
    }

    // One slim row: face, name, a status line, and the buttons.
    void DrawCompact(Graphics g, Account account, Rectangle card, Rectangle view)
    {
        float appear = Animate("card" + account.Pid, true, 220);
        card.Y += (int)((1 - appear) * 8);
        Rectangle seen = Rectangle.Intersect(card, view);
        float hover = Animate("hover" + account.Pid, Over(seen), 160);
        string problem = account.ProblemText;
        Ui.Fill(g, card, 8, Ui.Blend(Ui.Card, Ui.CardHover, hover));
        Ui.Stroke(g, card, 8, problem != null ? Ui.Danger : account.Pid == activePid ? Ui.Muted : Ui.Border);
        Clickable(seen, null, delegate { Switch(account); });

        Rectangle face = new Rectangle(card.X + 12, card.Y + 12, 40, 40);
        Ui.Fill(g, face, 8, Ui.Neutral);
        using (GraphicsPath path = Ui.Round(face, 8))
        {
            GraphicsState state = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            Image avatar = account.Avatar;
            if (avatar != null) g.DrawImage(avatar, face);
            else using (SolidBrush brush = new SolidBrush(Ui.Muted))
            {
                g.FillEllipse(brush, face.X + 12, face.Y + 7, 16, 16);
                g.FillEllipse(brush, face.X + 6, face.Y + 25, 28, 26);
            }
            g.Restore(state);
        }
        Ui.Dot(g, face.Right - 8, face.Bottom - 8, 10, problem != null ? Ui.Danger : Ui.Success);

        bool again = problem != null && account.PlaceId > 0;
        Rectangle stop = new Rectangle(card.Right - 12 - 52, card.Y + 16, 52, 32);
        Rectangle go = new Rectangle(stop.X - 6 - 56, card.Y + 16, 56, 32);
        Rectangle rejoin = new Rectangle(go.X - 6 - 58, card.Y + 16, 58, 32);
        int right = (again ? rejoin.X : go.X) - 10;

        string title = account.Nickname ?? account.Title;
        Ui.Text(g, title, 11, true, account.UserId > 0 ? Ui.Ink : Ui.Muted, new Rectangle(card.X + 62, card.Y + 8, Math.Max(0, right - card.X - 62), 22));
        string status = problem ?? (account.GameName != null && account.GamePlace == account.PlaceId ? account.GameName
            : account.UserName != null ? "@" + account.UserName : "PID " + account.Pid);
        Ui.Text(g, status + " · " + account.Memory + " · " + account.CpuText, 8.25f, false, problem != null ? Ui.Danger : Ui.Muted,
            new Rectangle(card.X + 62, card.Y + 33, Math.Max(0, right - card.X - 62), 18));

        if (again && view.Contains(rejoin))
            ActionButton(g, "again" + account.Pid, rejoin, Ui.T("Rejoin", "เข้าใหม่"), Ui.Primary, Ui.OnPrimary, delegate { Rejoin(account); });
        if (view.Contains(go))
            ActionButton(g, "go" + account.Pid, go, Ui.T("Switch", "สลับ"), problem != null ? Ui.Neutral : Ui.Primary,
                problem != null ? Ui.Muted : Ui.OnPrimary, delegate { Switch(account); });
        if (view.Contains(stop))
            ActionButton(g, "stop" + account.Pid, stop, Ui.T("Close", "ปิด"), Ui.Neutral, Ui.Ink, delegate { Close(account); });

        if (appear < 1)
            Ui.Fill(g, Rectangle.Inflate(card, 3, 3), 11, Color.FromArgb((int)((1 - appear) * 255), Ui.Back));
    }

    void DrawCard(Graphics g, Account account, Rectangle card, Rectangle view)
    {
        if (Settings.Compact) { DrawCompact(g, account, card, view); return; }
        float appear = Animate("card" + account.Pid, true, 220);
        card.Y += (int)((1 - appear) * 8);
        Rectangle seen = Rectangle.Intersect(card, view);
        bool active = account.Pid == activePid;
        float hover = Animate("hover" + account.Pid, Over(seen), 160);
        string problem = account.ProblemText;
        Ui.Fill(g, card, 8, Ui.Blend(Ui.Card, Ui.CardHover, hover));
        Ui.Stroke(g, card, 8, problem != null ? Ui.Danger : active ? Ui.Muted : Ui.Border);
        Clickable(seen, null, delegate { Switch(account); });

        bool known = account.UserId > 0;
        Rectangle face = new Rectangle(card.X + 14, card.Y + 14, 48, 48);
        Ui.Fill(g, face, 8, Ui.Neutral);
        using (GraphicsPath path = Ui.Round(face, 8))
        {
            GraphicsState state = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            Image avatar = account.Avatar;
            if (avatar != null) g.DrawImage(avatar, face);
            else using (SolidBrush brush = new SolidBrush(Ui.Muted))
            {
                g.FillEllipse(brush, face.X + 15, face.Y + 9, 18, 18);
                g.FillEllipse(brush, face.X + 8, face.Y + 30, 32, 30);
            }
            g.Restore(state);
        }
        Ui.Dot(g, face.Right - 9, face.Bottom - 9, 10, problem != null ? Ui.Danger : Ui.Success);

        string nickname = account.Nickname;
        string handle = account.UserName != null ? "@" + account.UserName
            : known ? "ID " + account.UserId : Ui.T("Join a game to identify the account", "รอเข้าร่วมเกมเพื่อระบุบัญชี");

        string title = nickname ?? account.Title;
        string original = nickname != null && account.DisplayName != null ? "(" + account.DisplayName + ")" : null;
        int room = card.Width - 204; // leaves space for the pencil before the PID badge
        // The original name keeps up to half of the line, so a long nickname cannot push it off.
        int tail = original == null ? 0 : Math.Min(room / 2, (int)Math.Ceiling(g.MeasureString(original, Ui.Font(9, false)).Width));
        int used = Math.Min(room - tail, (int)Math.Ceiling(g.MeasureString(title, Ui.Font(12, true)).Width));
        Ui.Text(g, title, 12, true, known ? Ui.Ink : Ui.Muted, new Rectangle(card.X + 74, card.Y + 12, used + 2, 22));
        if (original != null)
        {
            Ui.Text(g, original, 9, false, Ui.Muted, new Rectangle(card.X + 74 + used, card.Y + 13, tail + 2, 22));
            used += tail;
        }
        if (known)
        {
            Rectangle pencil = new Rectangle(card.X + 74 + used + 6, card.Y + 12, 20, 20);
            if (view.Contains(pencil))
            {
                float over = Animate("pencil" + account.Pid, Over(pencil), 120);
                using (Pen pen = new Pen(Ui.Blend(Ui.Muted, Ui.Ink, over), 1.3f))
                {
                    g.DrawPolygon(pen, new[] { new Point(pencil.X + 5, pencil.Y + 12), new Point(pencil.X + 13, pencil.Y + 4),
                        new Point(pencil.X + 16, pencil.Y + 7), new Point(pencil.X + 8, pencil.Y + 15),
                        new Point(pencil.X + 4, pencil.Y + 16) });
                }
                Clickable(pencil, delegate { Rename(account); });
            }
        }
        Ui.Text(g, handle, 9, false, Ui.Muted, new Rectangle(card.X + 74, card.Y + 36, card.Width - 88, 18));
        if (account.GameName != null && account.GamePlace == account.PlaceId)
            Ui.Text(g, account.GameName, 8.25f, false, Ui.Ink, new Rectangle(card.X + 74, card.Y + 53, card.Width - 88, 16));

        Rectangle badge = new Rectangle(card.Right - 98, card.Y + 14, 84, 22);
        Ui.Stroke(g, badge, 6, problem != null ? Ui.Danger : Ui.Border);
        Ui.Text(g, problem != null ? Ui.T("KICKED", "หลุด") : "PID " + account.Pid, 8, problem != null,
            problem != null ? Ui.Danger : Ui.Muted, badge, StringAlignment.Center);

        // A dropped game says why on the line that otherwise holds the start time.
        Ui.Text(g, problem ?? Ui.T("Started ", "เริ่ม ") + account.StartTime, 9, false,
            problem != null ? Ui.Danger : Ui.Muted, new Rectangle(card.X + 14, card.Y + 72, card.Width - 28, 18));

        Ui.Text(g, Ui.T("PLAY TIME", "เวลาเล่น"), 7.5f, false, Ui.Muted, new Rectangle(card.X + 14, card.Y + 101, 90, 14));
        Ui.Text(g, account.PlayTime(DateTime.Now), 10.5f, true, Ui.Ink, new Rectangle(card.X + 14, card.Y + 121, 94, 20));
        Ui.Text(g, "RAM", 7.5f, false, Ui.Muted, new Rectangle(card.X + 98, card.Y + 101, 60, 14));
        Ui.Text(g, account.Memory, 10.5f, true, Ui.Ink, new Rectangle(card.X + 98, card.Y + 121, 72, 20));
        Ui.Text(g, "CPU", 7.5f, false, Ui.Muted, new Rectangle(card.X + 172, card.Y + 101, 40, 14));
        Ui.Text(g, account.CpuText, 10.5f, true, Ui.Ink, new Rectangle(card.X + 172, card.Y + 121, 44, 20));

        Rectangle go = new Rectangle(card.Right - 194, card.Y + 106, 92, 32),
            stop = new Rectangle(card.Right - 94, card.Y + 106, 80, 32);
        // A dropped game offers to start it again; the three buttons then share the room the stats leave.
        if (problem != null && account.PlaceId > 0)
        {
            stop = new Rectangle(card.Right - 14 - 62, card.Y + 106, 62, 32);
            go = new Rectangle(stop.X - 8 - 66, card.Y + 106, 66, 32);
            Rectangle again = new Rectangle(go.X - 8 - 76, card.Y + 106, 76, 32);
            if (view.Contains(again))
                ActionButton(g, "again" + account.Pid, again, Ui.T("Rejoin", "เข้าใหม่"), Ui.Primary, Ui.OnPrimary,
                    delegate { Rejoin(account); });
        }
        // Buttons scrolled out of the list must not stay clickable under the header or footer.
        // A kicked window keeps a working Switch button, only greyed: that is how you get to it to rejoin.
        if (view.Contains(go))
            ActionButton(g, "go" + account.Pid, go, Ui.T("Switch", "สลับ"), problem != null ? Ui.Neutral : Ui.Primary,
                problem != null ? Ui.Muted : Ui.OnPrimary, delegate { Switch(account); });
        if (view.Contains(stop))
            ActionButton(g, "stop" + account.Pid, stop, Ui.T("Close", "ปิด"), Ui.Neutral, Ui.Ink,
                delegate { Close(account); });

        if (appear < 1)
            Ui.Fill(g, Rectangle.Inflate(card, 3, 3), 11, Color.FromArgb((int)((1 - appear) * 255), Ui.Back));
    }
}

// One client's log, read a piece at a time: they grow to several megabytes.
class ClientLog
{
    readonly string file;
    long position;
    public bool Started; // true once it has been read
    public long UserId, PlaceId;
    public string Problem;

    public ClientLog(string file) { this.file = file; }

    // True when anything was added since the last read.
    public bool Read()
    {
        try
        {
            using (FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length <= position) return false;
                stream.Position = position;
                byte[] data = new byte[stream.Length - position];
                int got = 0, more;
                while (got < data.Length && (more = stream.Read(data, got, data.Length - got)) > 0) got += more;
                int end = got == 0 ? -1 : Array.LastIndexOf(data, (byte)'\n', got - 1); // leave a half-written line for later
                if (end < 0) return false;
                foreach (string line in Encoding.UTF8.GetString(data, 0, end).Split('\n')) Take(line.TrimEnd('\r'));
                position += end + 1;
                Started = true;
                return true;
            }
        }
        catch (IOException) { return false; } // the log vanished or is locked: try again next pass
        catch (UnauthorizedAccessException) { return false; }
    }

    // Each line is matched together with its log channel, so text printed by a game cannot pose as one.
    void Take(string line)
    {
        if (line.Contains("[FLog::GameJoinLoadTime] Report game_join_loadtime"))
        {
            Match match = Regex.Match(line, @"\buserid:(\d+)");
            long id;
            if (match.Success && long.TryParse(match.Groups[1].Value, out id)) UserId = id;
            match = Regex.Match(line, @"\bplaceid:(\d+)");
            if (match.Success && long.TryParse(match.Groups[1].Value, out id)) PlaceId = id;
            Problem = null;
            return;
        }
        const string dropped = "[FLog::Network] Client has been disconnected with reason: ";
        int at = line.IndexOf(dropped, StringComparison.Ordinal);
        if (at >= 0) Problem = line.Substring(at + dropped.Length).Trim();
        else if (line.Contains("[FLog::SingleSurfaceApp] leaveUGCGameInternal")) Problem = null; // back at the home screen
    }
}

// Which log belongs to which client.
static class RobloxData
{
    // A log is named after the moment (UTC) its client started, a few seconds after the process itself.
    public static Dictionary<int, string> LogsByProcess()
    {
        Dictionary<int, string> found = new Dictionary<int, string>();
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\logs");
        if (!Directory.Exists(folder)) return found;

        SortedDictionary<DateTime, string> logs = new SortedDictionary<DateTime, string>();
        foreach (string file in Directory.GetFiles(folder, "*_Player_*_last.log"))
        {
            Match match = Regex.Match(Path.GetFileName(file), @"_(\d{8}T\d{6})Z_Player_");
            DateTime stamp;
            if (match.Success && !file.Contains("CrashHandler") && DateTime.TryParseExact(match.Groups[1].Value, "yyyyMMdd'T'HHmmss",
                    CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out stamp))
                logs[stamp] = file;
        }

        SortedDictionary<DateTime, int> clients = new SortedDictionary<DateTime, int>();
        foreach (Process p in Process.GetProcessesByName(MultiRoblox.ProcessName))
        {
            try { clients[p.StartTime.ToUniversalTime()] = p.Id; }
            catch (Exception) { } // access denied, or it just exited
        }

        // Oldest client first, so two started moments apart each take their own log.
        foreach (KeyValuePair<DateTime, int> client in clients)
        {
            foreach (KeyValuePair<DateTime, string> log in logs)
            {
                double after = (log.Key - client.Key).TotalSeconds;
                if (after < -2 || after > 60 || !InUse(log.Value)) continue;
                found[client.Value] = log.Value;
                logs.Remove(log.Key);
                break;
            }
        }
        return found;
    }

    // A running client keeps its log open, so the log of a closed one is left out.
    static bool InUse(string file)
    {
        try { using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None)) return false; }
        catch (IOException) { return true; }
        catch (UnauthorizedAccessException) { return false; }
    }

    static WebClient Client()
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
        return new WebClient { Encoding = Encoding.UTF8 };
    }

    static Dictionary<string, object> Json(string url)
    {
        using (WebClient client = Client())
            return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(client.DownloadString(url));
    }

    // Both lookups send only the user id, to Roblox's public web API. A failure is retried later.
    public static void LoadName(Account account)
    {
        try
        {
            Dictionary<string, object> user = Json("https://users.roblox.com/v1/users/" + account.UserId);
            account.DisplayName = (string)user["displayName"];
            account.UserName = (string)user["name"];
        }
        catch (Exception) { } // offline or rate limited: the card keeps showing the id
    }

    // Sends only the place id. A failure is retried later.
    public static void LoadGame(Account account)
    {
        long place = account.PlaceId;
        try
        {
            Dictionary<string, object> universe = Json("https://apis.roblox.com/universes/v1/places/" + place + "/universe");
            Dictionary<string, object> games = Json("https://games.roblox.com/v1/games?universeIds=" + Convert.ToString(universe["universeId"]));
            Dictionary<string, object> first = (Dictionary<string, object>)((ArrayList)games["data"])[0];
            account.GameName = (string)first["name"];
            account.GamePlace = place;
        }
        catch (Exception) { } // offline or rate limited: the card shows no game name for now
    }

    public static void LoadAvatar(Account account)
    {
        try
        {
            Dictionary<string, object> reply = Json("https://thumbnails.roblox.com/v1/users/avatar-headshot?size=150x150&format=Png&userIds=" + account.UserId);
            Dictionary<string, object> first = (Dictionary<string, object>)((ArrayList)reply["data"])[0];
            using (WebClient client = Client())
            using (MemoryStream stream = new MemoryStream(client.DownloadData((string)first["imageUrl"])))
            using (Image image = Image.FromStream(stream))
                account.Avatar = new Bitmap(image);
        }
        catch (Exception) { account.AvatarFailed = true; } // the silhouette stays
    }
}
