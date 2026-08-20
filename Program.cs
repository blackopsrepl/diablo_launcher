// SPDX-License-Identifier: MIT
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace DiabloLauncher;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherForm());
    }
}

internal sealed class LauncherForm : Form
{
    private readonly LauncherConfig _config = LauncherConfig.Load();
    private Point _dragOrigin;
    private bool _dragging;

    public LauncherForm()
    {
        Text = "Diablo";
        ClientSize = new Size(980, 620);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(8, 6, 5);
        ForeColor = Color.White;
        DoubleBuffered = true;
        KeyPreview = true;
        Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "assets", "Diablo.ico"));
        Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width + 1, Height + 1, 18, 18));

        BuildInterface();

        Opacity = 0;
        var fade = new System.Windows.Forms.Timer { Interval = 12 };
        fade.Tick += (_, _) =>
        {
            Opacity = Math.Min(1, Opacity + 0.075);
            if (Opacity >= 1) fade.Stop();
        };
        Shown += (_, _) => fade.Start();
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var baseGradient = new LinearGradientBrush(ClientRectangle,
            Color.FromArgb(24, 17, 13), Color.FromArgb(5, 5, 5), 24f);
        e.Graphics.FillRectangle(baseGradient, ClientRectangle);

        using var emberPath = new GraphicsPath();
        emberPath.AddEllipse(-240, -190, 680, 680);
        using var ember = new PathGradientBrush(emberPath)
        {
            CenterColor = Color.FromArgb(68, 142, 25, 10),
            SurroundColors = [Color.Transparent]
        };
        e.Graphics.FillPath(ember, emberPath);

        using var hellfirePath = new GraphicsPath();
        hellfirePath.AddEllipse(690, 250, 500, 500);
        using var hellfire = new PathGradientBrush(hellfirePath)
        {
            CenterColor = Color.FromArgb(29, 83, 105, 32),
            SurroundColors = [Color.Transparent]
        };
        e.Graphics.FillPath(hellfire, hellfirePath);

        using var vignette = new Pen(Color.FromArgb(20, 255, 205, 148), 1);
        for (var y = 0; y < Height; y += 4)
            e.Graphics.DrawLine(vignette, 0, y, Width, y);

        using var edge = new Pen(Color.FromArgb(50, 128, 79, 47), 1);
        e.Graphics.DrawLine(edge, 24, 52, Width - 24, 52);
        e.Graphics.DrawLine(edge, 24, Height - 42, Width - 24, Height - 42);
    }

    private void BuildInterface()
    {
        var close = MakeCaptionButton("×", 933, 12);
        close.Click += (_, _) => Close();
        Controls.Add(close);

        var minimize = MakeCaptionButton("—", 891, 12);
        minimize.Click += (_, _) => WindowState = FormWindowState.Minimized;
        Controls.Add(minimize);

        var dragBar = new Panel { Bounds = new Rectangle(0, 0, 880, 54), BackColor = Color.Transparent };
        dragBar.MouseDown += BeginDrag;
        dragBar.MouseMove += ContinueDrag;
        dragBar.MouseUp += (_, _) => _dragging = false;
        Controls.Add(dragBar);

        var left = new Panel { Bounds = new Rectangle(40, 68, 370, 470), BackColor = Color.Transparent };
        Controls.Add(left);

        left.Controls.Add(new TintedLogoBox
        {
            Bounds = new Rectangle(7, 24, 350, 215),
            Logo = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "assets", "diablo-logo.png"))
        });

        Controls.Add(new Panel
        {
            Bounds = new Rectangle(427, 87, 1, 438),
            BackColor = Color.FromArgb(55, 134, 87, 53)
        });

        Controls.Add(new Label
        {
            Text = "SELECT GAME",
            Bounds = new Rectangle(469, 81, 450, 31),
            Font = new Font("Palatino Linotype", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(224, 213, 194),
            BackColor = Color.Transparent
        });
        var diablo = new ModeCard(
            "I", "DIABLO", "ORIGINAL GAME",
            Color.FromArgb(163, 45, 28),
            Path.Combine(AppContext.BaseDirectory, "assets", "Diablo.ico"));
        diablo.Location = new Point(469, 175);
        diablo.Clicked += (_, _) => Launch("--diablo");
        Controls.Add(diablo);

        var hellfire = new ModeCard(
            "II", "HELLFIRE", "EXPANSION",
            Color.FromArgb(99, 126, 46),
            Path.Combine(AppContext.BaseDirectory, "assets", "Hellfire.ico"));
        hellfire.Location = new Point(469, 348);
        hellfire.Clicked += (_, _) => Launch("--hellfire -n");
        Controls.Add(hellfire);

        Controls.Add(new Label
        {
            Text = "ESC  CLOSE",
            Bounds = new Rectangle(839, 576, 91, 20),
            Font = new Font("Segoe UI Semibold", 7.5f),
            ForeColor = Color.FromArgb(80, 74, 67),
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = Color.Transparent
        });
    }

    private static Button MakeCaptionButton(string text, int x, int y)
    {
        var button = new Button
        {
            Text = text,
            Bounds = new Rectangle(x, y, 35, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(147, 126, 105),
            Font = new Font("Segoe UI", 12),
            TabStop = false,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 108, 30, 18);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(85, 130, 34, 19);
        return button;
    }

    private void Launch(string arguments)
    {
        try
        {
            var path = _config.ExecutablePath;
            if (!File.Exists(path))
                throw new FileNotFoundException("DevilutionX was not found.", path);

            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                Arguments = arguments,
                WorkingDirectory = Path.GetDirectoryName(path)!,
                UseShellExecute = true
            });
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Unable to launch", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BeginDrag(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _dragging = true;
        _dragOrigin = e.Location;
    }

    private void ContinueDrag(object? sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        Left += e.X - _dragOrigin.X;
        Top += e.Y - _dragOrigin.Y;
    }

    [DllImport("gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
}

internal sealed class TintedLogoBox : Control
{
    public Image? Logo { get; init; }
    public TintedLogoBox() { SetStyle(ControlStyles.SupportsTransparentBackColor, true); DoubleBuffered = true; BackColor = Color.Transparent; }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Logo is null) return;
        var ratio = Math.Min((float)Width / Logo.Width, (float)Height / Logo.Height);
        var w = (int)(Logo.Width * ratio); var h = (int)(Logo.Height * ratio);
        var rect = new Rectangle((Width - w) / 2, (Height - h) / 2, w, h);
        e.Graphics.DrawImage(Logo, rect);
    }
}

internal sealed class LauncherConfig
{
    public string ExecutablePath { get; set; } = @"D:\Games\Diablo\devilutionx.exe";

    public static LauncherConfig Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "launcher.json");
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<LauncherConfig>(File.ReadAllText(path)) ?? new();
        }
        catch (JsonException) { }
        return new();
    }
}

internal sealed class ModeCard : UserControl
{
    private readonly Color _accent;
    private bool _hovered;
    public event EventHandler? Clicked;

    public ModeCard(string number, string title, string subtitle, Color accent, string? iconPath)
    {
        _accent = accent;
        Size = new Size(464, 132);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        TabStop = true;

        if (iconPath is not null) Controls.Add(new PictureBox { Bounds = new Rectangle(23, 35, 58, 58), SizeMode = PictureBoxSizeMode.Zoom, Image = new Icon(iconPath).ToBitmap() });
        Controls.Add(MakeLabel(number, new Rectangle(29, 96, 44, 22), 8.5f, FontStyle.Bold, Color.FromArgb(145, accent), ContentAlignment.MiddleCenter));
        Controls.Add(MakeLabel(title, new Rectangle(111, 34, 300, 36), 18, FontStyle.Bold, Color.FromArgb(229, 220, 205)));
        Controls.Add(MakeLabel(subtitle, new Rectangle(113, 72, 295, 22), 8.4f, FontStyle.Bold, Color.FromArgb(172, accent)));

        WireEvents(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using var path = RoundedRectangle(rect, 11);
        using var fill = new SolidBrush(_hovered ? Color.FromArgb(49, 31, 25, 20) : Color.FromArgb(34, 18, 16, 14));
        using var border = new Pen(_hovered ? Color.FromArgb(195, _accent) : Color.FromArgb(52, 128, 99, 75), _hovered ? 1.5f : 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);

        using var accent = new SolidBrush(_accent);
        e.Graphics.FillRectangle(accent, 1, 20, _hovered ? 5 : 3, Height - 40);

        if (_hovered)
        {
            using var arrowPen = new Pen(Color.FromArgb(215, _accent), 2f);
            e.Graphics.DrawLine(arrowPen, Width - 28, 66, Width - 19, 73);
            e.Graphics.DrawLine(arrowPen, Width - 19, 73, Width - 28, 80);
        }
    }

    private static Label MakeLabel(string text, Rectangle bounds, float size, FontStyle style, Color color,
        ContentAlignment alignment = ContentAlignment.MiddleLeft) => new()
    {
        Text = text,
        Bounds = bounds,
        Font = new Font(size >= 12 ? "Palatino Linotype" : "Segoe UI", size, style),
        ForeColor = color,
        BackColor = Color.Transparent,
        TextAlign = alignment,
        AutoEllipsis = true
    };

    private void WireEvents(Control control)
    {
        control.MouseEnter += (_, _) => { _hovered = true; Invalidate(); };
        control.MouseLeave += (_, _) =>
        {
            var local = PointToClient(Cursor.Position);
            if (ClientRectangle.Contains(local)) return;
            _hovered = false;
            Invalidate();
        };
        control.Click += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
        foreach (Control child in control.Controls) WireEvents(child);
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
