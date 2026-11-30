using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TraceKey.App.Services;

/// <summary>
/// Manages the Windows System Tray icon and context menu.
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _toggleOverlayItem;
    private readonly Icon _trayIcon;

    public TrayService()
    {
        _trayIcon = CreateCrispTrayIcon();

        var menu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Open TraceKey");
        openItem.Click += (_, _) => ShowMainWindowRequested?.Invoke();

        _toggleOverlayItem = new ToolStripMenuItem("Overlay Enabled") { Checked = true };
        _toggleOverlayItem.Click += (_, _) => ToggleOverlayRequested?.Invoke();

        var toggleEditItem = new ToolStripMenuItem("Toggle Edit Mode");
        toggleEditItem.Click += (_, _) => ToggleEditModeRequested?.Invoke();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_toggleOverlayItem);
        menu.Items.Add(toggleEditItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "TraceKey — Desktop Gesture Keyboard",
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => ShowMainWindowRequested?.Invoke();
    }

    public event Action? ShowMainWindowRequested;
    public event Action? ToggleOverlayRequested;
    public event Action? ToggleEditModeRequested;
    public event Action? ExitRequested;

    public void UpdateOverlayState(bool enabled)
    {
        _toggleOverlayItem.Checked = enabled;
        _notifyIcon.Text = enabled
            ? "TraceKey — Active"
            : "TraceKey — Overlay Paused";
    }

    private static Icon CreateCrispTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var bgBrush = new SolidBrush(Color.FromArgb(26, 28, 33));
        using var borderPen = new Pen(Color.FromArgb(59, 130, 246), 2f);
        g.FillRectangle(bgBrush, 2, 2, 28, 28);
        g.DrawRectangle(borderPen, 2, 2, 28, 28);

        // Minimalist gesture trace path
        using var tracePen = new Pen(Color.FromArgb(96, 165, 250), 2.6f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(tracePen, new[]
        {
            new PointF(8, 22),
            new PointF(14, 10),
            new PointF(20, 18),
            new PointF(25, 9)
        });

        IntPtr hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _trayIcon.Dispose();
    }
}
