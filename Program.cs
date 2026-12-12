using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using G = System.Drawing;

sealed partial class Program : Application
{
    static readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"BussNaar","config.json");
    static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string LongWaitIcon = "◷";
    Settings saved = new();
    readonly Forms.NotifyIcon tray = new();
    readonly DispatcherTimer timer = new();
    Window? window;
    bool board, dark, offline;
    Departure[] departures = [];
    DateTimeOffset fetched;
    CancellationTokenSource? request;
    (string Number, bool Dark, AccentColor Accent)? lastIcon;
    AccentColor accent = AccentColor.Default;


    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--check")) return Checks.Run();
        using var mutex = new Mutex(true, @"Local\08Robfin.BussNaar", out var first);
        if (!first) return 0;
        var app = new Program { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (_,_) => app.Start(args.Contains("--benchmark"), args.Contains("--show"));
        return app.Run();
    }

    void Start(bool benchmark, bool showWindow)
    {
        if (benchmark) saved=new(new("Test","NSR:StopPlace:61608","10","Sentrum"),false);
        else try { saved = JsonSerializer.Deserialize<Settings>(File.ReadAllText(file),json) ?? new(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        if (saved.Route?.Valid != true) saved = saved with { Route = null };
        dark = saved.Dark ?? false;
        accent = AccentColor.Find(saved.Accent);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Avganger",null,(_,_) => Open());
        menu.Items.Add("Rute og utseende",null,(_,_) => Setup());
        menu.Items.Add("Avslutt",null,(_,_) => Shutdown());
        tray.ContextMenuStrip = menu;
        tray.Icon = G.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        tray.Text = "BussNår?";
        tray.MouseClick += (_,e) => { if (e.Button == Forms.MouseButtons.Left) Open(); };
        tray.Visible = true;
        Exit += (_,_) => {
            request?.Cancel();
            timer.Stop();
            tray.Visible = false;
            tray.Icon?.Dispose();
            tray.Dispose();
            menu.Dispose();
        };
        timer.Tick += (_,_) => { timer.Stop(); Update(); };
        if (benchmark) Measure();
        if (saved.Route != null) Refresh();
        if (saved.Dark == null || saved.Route == null) Setup();
        else if (showWindow) Open();
    }

    async void Measure()
    {
        await Task.Delay(5000);
        var process=System.Diagnostics.Process.GetCurrentProcess();
        var before=process.TotalProcessorTime;
        await Task.Delay(15000);
        process.Refresh();
        var cpu=(process.TotalProcessorTime-before).TotalMilliseconds;
        File.WriteAllText("benchmark.txt",$"Entur OK={fetched!=default}, working set={process.WorkingSet64/1048576} MiB, private={process.PrivateMemorySize64/1048576} MiB, CPU={cpu} ms / 15 s");
        Shutdown();
    }

    void Refresh()
    {
        request?.Cancel();
        timer.Stop();
        departures = [];
        offline = false;
        fetched = default;
        Update();
    }

    async void Update()
    {
        if (saved.Route is not Route route) return;
        using var source = new CancellationTokenSource();
        request = source;
        Render();
        try {
            var calls = await Entur.Calls(route.Id,source.Token);
            if (source.IsCancellationRequested) return;
            departures = calls.Where(c => c.Matches(route)).ToArray();
            offline = false;
            fetched = DateTimeOffset.Now;
        }
        catch (Exception) {
            if (source.IsCancellationRequested) return;
            offline = true;
            departures = [];
        }
        finally { if (request == source) request = null; }
        timer.Interval = TimeSpan.FromSeconds(offline ? 120 : 60);
        timer.Start();
        Render();
    }

    readonly DispatcherTimer countdown = new();
    void Render()
    {
        countdown.Stop();
        countdown.Tick -= Tick;
        if (saved.Route is not Route r) return;
        var now = DateTimeOffset.Now;
        var list = departures.Where(d => d.At >= now).Take(5).ToArray();
        var next = list.FirstOrDefault();
        bool loading = fetched == default && request != null;
        string status = offline ? "Får ikke kontakt med Entur" : loading ? "Henter avganger …" : "Ingen avganger funnet";
        int? minutes = next?.Minutes(now);
        string number = minutes is int value ? TrayNumber(value) : offline ? "!" : loading ? "…" : "–";
        string tip = minutes is int remaining
            ? $"{remaining} min · {r.Line} mot {r.Dest}"
            : $"{status} · {r.Line} mot {r.Dest}";
        tray.Text = tip[..Math.Min(120,tip.Length)];
        UpdateTrayIcon(number, saved.Dark ?? false, AccentColor.Find(saved.Accent));
        if (board) ShowCalls(r,list,now,status);
        if (next != null)
        {
            countdown.Interval = TimeSpan.FromSeconds((next.At-now).TotalSeconds % 60 + 0.1);
            countdown.Tick += Tick;
            countdown.Start();
        }
    }
    void Tick(object? sender,EventArgs e) => Render();

    static string TrayNumber(int minutes) => minutes >= 100 ? LongWaitIcon : minutes.ToString();

    void UpdateTrayIcon(string number, bool darkTheme, AccentColor color)
    {
        var appearance = (number, darkTheme, color);
        if (lastIcon == appearance) return;

        using var bitmap = DrawTrayIcon(number, darkTheme, color);
        var handle = bitmap.GetHicon();
        var previous = tray.Icon;
        try
        {
            tray.Icon = (G.Icon)G.Icon.FromHandle(handle).Clone();
            lastIcon = appearance;
        }
        finally { DestroyIcon(handle); }
        previous?.Dispose();
    }

    static G.Bitmap DrawTrayIcon(string number, bool darkTheme, AccentColor color)
    {
        var bitmap = new G.Bitmap(64, 64, G.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = G.Graphics.FromImage(bitmap);
        graphics.SmoothingMode = G.Drawing2D.SmoothingMode.AntiAlias;
        using var shape = new G.Drawing2D.GraphicsPath();
        shape.AddRoundedRectangle(new G.RectangleF(1, 1, 62, 62), new G.SizeF(18, 18));
        var neutral = G.Color.FromArgb(41, 40, 54);
        using var fill = new G.SolidBrush(darkTheme ? color.Blend(neutral, .27) : color.Fill);
        using var ink = new G.SolidBrush(darkTheme ? color.Fill : neutral);
        graphics.FillPath(fill, shape);

        if (number == LongWaitIcon)
        {
            using var clock = new G.Pen(ink.Color, 4.5f) { StartCap = G.Drawing2D.LineCap.Round, EndCap = G.Drawing2D.LineCap.Round };
            graphics.DrawEllipse(clock, 15, 15, 34, 34);
            graphics.DrawLines(clock, [new G.Point(32, 22), new G.Point(32, 32), new G.Point(39, 36)]);
            return bitmap;
        }

        // Fit the whole glyph run by its actual bounds. A layout rectangle can wrap the second digit.
        using var font = new G.FontFamily("Segoe UI");
        using var glyphs = new G.Drawing2D.GraphicsPath();
        glyphs.AddString(number, font, (int)G.FontStyle.Bold, 48, G.PointF.Empty, G.StringFormat.GenericTypographic);
        var bounds = glyphs.GetBounds();
        float scale = Math.Min(44 / bounds.Width, 35 / bounds.Height);
        using var transform = new G.Drawing2D.Matrix(scale, 0, 0, scale,
            32 - scale * (bounds.Left + bounds.Width / 2),
            32 - scale * (bounds.Top + bounds.Height / 2));
        glyphs.Transform(transform);
        graphics.FillPath(ink, glyphs);
        return bitmap;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr icon);

    static string? StartupPath() => Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue("BussNaar") as string;
    void Save(Route route,bool startup)
    {
        var updated = new Settings(route, dark, accent.Id);
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file+".tmp",JsonSerializer.Serialize(updated,json));
            File.Move(file+".tmp",file,true);
        } catch (Exception ex) {
            MessageBox.Show("Kunne ikke lagre ruten.\n"+ex.Message);
            return;
        }
        try {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (startup) key.SetValue("BussNaar", $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue("BussNaar",false);
        } catch (Exception ex) { MessageBox.Show("Kunne ikke endre oppstart.\n"+ex.Message); }
        bool sameDirection = saved.Route is Route previous
            && (previous.Id, previous.Line, previous.Dest) == (route.Id, route.Line, route.Dest);
        saved = updated;
        window?.Close();
        if (sameDirection) Render();
        else Refresh();
        Open();
    }
}
