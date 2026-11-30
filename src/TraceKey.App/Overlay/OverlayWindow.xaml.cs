using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Interop;
using TraceKey.Core.Models;
using TraceKey.Platform;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Point = System.Windows.Point;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace TraceKey.App.Overlay;

public partial class OverlayWindow : Window
{
    private readonly Dictionary<string, (Border Container, TextBlock Label, Rectangle ResizeGrip)> _keyVisuals = new();
    private KeyboardLayout? _layout;
    private AppSettings? _settings;
    private string? _highlightedKeyId;
    private string? _selectedKeyId;
    private bool _isEditMode;

    // TopBar drag state
    private bool _isDraggingWindow;
    private Point _windowDragStart;

    // Edit-mode key drag/resize state
    private string? _draggingKeyId;
    private bool _isResizingKey;
    private Point _keyDragStart;
    private double _origX, _origY, _origW, _origH;

    public OverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    public bool IsEditMode
    {
        get => _isEditMode;
        set
        {
            _isEditMode = value;
            EditModeBadge.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            DoneEditButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            UpdateClickThroughState();
            RenderLayout();
        }
    }

    public string? SelectedKeyId
    {
        get => _selectedKeyId;
        set
        {
            _selectedKeyId = value;
            UpdateKeySelectionVisuals();
        }
    }

    public event Action<string>? KeySelected;
    public event Action<KeyDefinition>? KeyModified;
    public event Action<double, double>? OverlayMoved;
    public event Action? EditModeExited;
    public event Action<double, double, float>? StylusGestureStarted;
    public event Action<double, double, float>? StylusGestureMoved;
    public event Action? StylusGestureEnded;

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        UpdateClickThroughState();
        PositionOverlay();
    }

    public void UpdateClickThroughState()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        // Click-through ONLY when not in Edit Mode and not using MouseHold/Hybrid
        bool clickThrough = !_isEditMode && _settings?.ActivationMode == ActivationMode.KeyboardHold;
        WindowInteropHelperEx.ConfigureOverlayWindow(hwnd, clickThrough);
    }

    public void ApplySettingsAndLayout(AppSettings settings, KeyboardLayout layout)
    {
        _settings = settings;
        _layout = layout;

        RootFrame.Opacity = Math.Clamp(settings.OverlayOpacity, 0.15, 1.0);
        SurfaceScale.ScaleX = Math.Clamp(settings.OverlayScale, 0.5, 2.0);
        SurfaceScale.ScaleY = Math.Clamp(settings.OverlayScale, 0.5, 2.0);
        LayoutBadge.Text = layout.Name.ToUpperInvariant();

        TrailPolyline.Stroke = ParseBrush(settings.TrailColor, Brushes.DeepSkyBlue);
        TrailPolyline.StrokeThickness = settings.TrailThickness;
        TrailPolyline.Opacity = settings.TrailOpacity;

        if (settings.EnableVisualEffects)
        {
            TrailPolyline.Effect = new DropShadowEffect
            {
                Color = ParseColor(settings.TrailColor, Colors.DeepSkyBlue),
                BlurRadius = 8,
                ShadowDepth = 0,
                Opacity = 0.65
            };
        }
        else
        {
            TrailPolyline.Effect = null;
        }

        UpdateClickThroughState();
        RenderLayout();
    }

    public void PositionOverlay()
    {
        if (_settings is null) return;

        if (_settings.OverlayLeft >= 0 && _settings.OverlayTop >= 0)
        {
            Left = _settings.OverlayLeft;
            Top = _settings.OverlayTop;
            return;
        }

        var workArea = SystemParameters.WorkArea;
        double estWidth = (_layout?.CanvasWidth ?? 660) * (_settings.OverlayScale) + 16;
        double estHeight = (_layout?.CanvasHeight ?? 220) * (_settings.OverlayScale) + 42;
        Left = workArea.Left + (workArea.Width - estWidth) / 2.0;
        Top = workArea.Bottom - estHeight - 28;
    }

    public void RenderLayout()
    {
        if (_layout is null || _settings is null) return;

        KeysCanvas.Width = _layout.CanvasWidth;
        KeysCanvas.Height = _layout.CanvasHeight;
        TrailCanvas.Width = _layout.CanvasWidth;
        TrailCanvas.Height = _layout.CanvasHeight;

        KeysCanvas.Children.Clear();
        _keyVisuals.Clear();

        double cornerRadius = _settings.KeyShape switch
        {
            KeyShape.Sharp => 0,
            KeyShape.Rounded => _settings.KeyCornerRadius,
            KeyShape.Pill => 20,
            _ => 4
        };

        Brush defaultBg = ParseBrush(_settings.KeyBackgroundColor, new SolidColorBrush(Color.FromRgb(30, 32, 36)));
        Brush defaultFg = ParseBrush(_settings.KeyTextColor, Brushes.WhiteSmoke);
        Brush borderBrush = new SolidColorBrush(Color.FromRgb(58, 63, 75));

        foreach (var key in _layout.Keys)
        {
            Brush keyBg = !string.IsNullOrWhiteSpace(key.BackgroundColor)
                ? ParseBrush(key.BackgroundColor, defaultBg)
                : defaultBg;

            Brush keyFg = !string.IsNullOrWhiteSpace(key.TextColor)
                ? ParseBrush(key.TextColor, defaultFg)
                : defaultFg;

            var label = new TextBlock
            {
                Text = key.Symbol,
                Foreground = keyFg,
                FontSize = Math.Clamp(key.Height * 0.34, 11, 26),
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransform = new TranslateTransform(key.SymbolOffsetX, key.SymbolOffsetY),
                IsHitTestVisible = false
            };

            var resizeGrip = new Rectangle
            {
                Width = 9,
                Height = 9,
                Fill = new SolidColorBrush(Color.FromRgb(59, 130, 246)),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 2, 2),
                Cursor = System.Windows.Input.Cursors.SizeNWSE,
                Visibility = _isEditMode ? Visibility.Visible : Visibility.Collapsed,
                Tag = key.Id
            };
            resizeGrip.MouseLeftButtonDown += ResizeGrip_MouseLeftButtonDown;

            var grid = new Grid();
            grid.Children.Add(label);
            grid.Children.Add(resizeGrip);

            var border = new Border
            {
                Width = key.Width,
                Height = key.Height,
                Background = keyBg,
                BorderBrush = key.IsDuplicate
                    ? new SolidColorBrush(Color.FromRgb(96, 165, 250))
                    : borderBrush,
                BorderThickness = new Thickness(_settings.KeyBorderThickness),
                CornerRadius = new CornerRadius(cornerRadius),
                Child = grid,
                Tag = key.Id,
                Cursor = _isEditMode ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow
            };

            if (_isEditMode)
            {
                border.MouseLeftButtonDown += KeyBorder_MouseLeftButtonDown;
                border.MouseMove += KeyBorder_MouseMove;
                border.MouseLeftButtonUp += KeyBorder_MouseLeftButtonUp;
            }

            Canvas.SetLeft(border, key.X);
            Canvas.SetTop(border, key.Y);
            KeysCanvas.Children.Add(border);

            _keyVisuals[key.Id] = (border, label, resizeGrip);
        }

        UpdateKeySelectionVisuals();
    }

    public bool TryScreenToCanvasPoint(int screenX, int screenY, out Point canvasPoint)
    {
        canvasPoint = default;
        if (!IsVisible || PresentationSource.FromVisual(KeysCanvas) is null)
            return false;

        try
        {
            canvasPoint = KeysCanvas.PointFromScreen(new Point(screenX, screenY));
            return canvasPoint.X >= -30 && canvasPoint.Y >= -30 &&
                   canvasPoint.X <= KeysCanvas.Width + 30 && canvasPoint.Y <= KeysCanvas.Height + 30;
        }
        catch
        {
            return false;
        }
    }

    public void UpdateTrail(IReadOnlyList<GesturePoint> points, string liveSequence)
    {
        var pts = new PointCollection(points.Count);
        foreach (var p in points)
            pts.Add(new Point(p.X, p.Y));
        TrailPolyline.Points = pts;

        if (_settings?.ShowRecognizedLettersPill == true && !string.IsNullOrEmpty(liveSequence))
        {
            PreviewText.Text = liveSequence;
            PreviewPill.Visibility = Visibility.Visible;
        }

        if (points.Count > 0 && _layout is not null)
        {
            var last = points[^1];
            var hit = Core.GestureRecognition.NearestKeyPathRecognizer.FindBestKey(last.X, last.Y, _layout);
            HighlightKey(hit?.Id);
        }
    }

    public void ClearTrail()
    {
        TrailPolyline.Points.Clear();
        HighlightKey(null);
        PreviewPill.Visibility = Visibility.Collapsed;
        PreviewText.Text = string.Empty;
    }

    public void ShowRecognizedResult(string word)
    {
        TrailPolyline.Points.Clear();
        HighlightKey(null);

        if (_settings?.ShowRecognizedLettersPill != true || string.IsNullOrWhiteSpace(word))
        {
            PreviewPill.Visibility = Visibility.Collapsed;
            return;
        }

        PreviewText.Text = word;
        PreviewPill.Visibility = Visibility.Visible;

        if (_settings.EnableVisualEffects)
        {
            var anim = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(750))
            {
                BeginTime = TimeSpan.FromMilliseconds(350)
            };
            anim.Completed += (_, _) =>
            {
                PreviewPill.Visibility = Visibility.Collapsed;
                PreviewPill.Opacity = 1.0;
            };
            PreviewPill.BeginAnimation(OpacityProperty, anim);
        }
        else
        {
            PreviewPill.Visibility = Visibility.Collapsed;
        }
    }

    private void HighlightKey(string? keyId)
    {
        if (_highlightedKeyId == keyId) return;

        if (_highlightedKeyId is not null && _keyVisuals.TryGetValue(_highlightedKeyId, out var prev) && _layout is not null && _settings is not null)
        {
            var keyDef = _layout.Keys.FirstOrDefault(k => k.Id == _highlightedKeyId);
            Brush defaultBg = ParseBrush(_settings.KeyBackgroundColor, new SolidColorBrush(Color.FromRgb(30, 32, 36)));
            prev.Container.Background = !string.IsNullOrWhiteSpace(keyDef?.BackgroundColor)
                ? ParseBrush(keyDef.BackgroundColor, defaultBg)
                : defaultBg;
        }

        _highlightedKeyId = keyId;

        if (keyId is not null && _keyVisuals.TryGetValue(keyId, out var curr) && _settings is not null)
        {
            curr.Container.Background = ParseBrush(_settings.KeyHighlightColor, Brushes.DodgerBlue);
        }
    }

    private void UpdateKeySelectionVisuals()
    {
        foreach (var kv in _keyVisuals)
        {
            bool isSel = _isEditMode && kv.Key == _selectedKeyId;
            kv.Value.Container.BorderBrush = isSel
                ? new SolidColorBrush(Color.FromRgb(59, 130, 246))
                : new SolidColorBrush(Color.FromRgb(58, 63, 75));
            kv.Value.Container.BorderThickness = new Thickness(isSel ? 2.0 : (_settings?.KeyBorderThickness ?? 1.0));
        }
    }

    #region TopBar Dragging
    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDraggingWindow = true;
        _windowDragStart = e.GetPosition(this);
        TopBar.CaptureMouse();
    }

    private void TopBar_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isDraggingWindow) return;
        Point current = PointToScreen(e.GetPosition(this));
        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget is not null)
        {
            var transform = source.CompositionTarget.TransformFromDevice;
            current = transform.Transform(current);
        }

        Left = current.X - _windowDragStart.X;
        Top = current.Y - _windowDragStart.Y;
    }

    private void TopBar_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDraggingWindow) return;
        _isDraggingWindow = false;
        TopBar.ReleaseMouseCapture();
        OverlayMoved?.Invoke(Left, Top);
    }
    #endregion

    #region Edit Mode Key Drag & Resize
    private void KeyBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_isEditMode || sender is not Border b || b.Tag is not string id || _layout is null) return;
        var key = _layout.Keys.FirstOrDefault(k => k.Id == id);
        if (key is null) return;

        SelectedKeyId = id;
        KeySelected?.Invoke(id);

        _draggingKeyId = id;
        _isResizingKey = false;
        _keyDragStart = e.GetPosition(KeysCanvas);
        _origX = key.X;
        _origY = key.Y;
        b.CaptureMouse();
        e.Handled = true;
    }

    private void ResizeGrip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_isEditMode || sender is not Rectangle r || r.Tag is not string id || _layout is null) return;
        var key = _layout.Keys.FirstOrDefault(k => k.Id == id);
        if (key is null) return;

        SelectedKeyId = id;
        KeySelected?.Invoke(id);

        _draggingKeyId = id;
        _isResizingKey = true;
        _keyDragStart = e.GetPosition(KeysCanvas);
        _origW = key.Width;
        _origH = key.Height;
        r.CaptureMouse();
        e.Handled = true;
    }

    private void KeyBorder_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isEditMode || _draggingKeyId is null || _layout is null) return;
        var key = _layout.Keys.FirstOrDefault(k => k.Id == _draggingKeyId);
        if (key is null || !_keyVisuals.TryGetValue(_draggingKeyId, out var visual)) return;

        Point pos = e.GetPosition(KeysCanvas);
        double dx = pos.X - _keyDragStart.X;
        double dy = pos.Y - _keyDragStart.Y;

        if (_isResizingKey)
        {
            key.Width = Math.Max(26, Math.Round(_origW + dx));
            key.Height = Math.Max(26, Math.Round(_origH + dy));
            visual.Container.Width = key.Width;
            visual.Container.Height = key.Height;
        }
        else
        {
            key.X = Math.Max(0, Math.Round(_origX + dx));
            key.Y = Math.Max(0, Math.Round(_origY + dy));
            Canvas.SetLeft(visual.Container, key.X);
            Canvas.SetTop(visual.Container, key.Y);
        }
    }

    private void KeyBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_draggingKeyId is null || _layout is null) return;
        var key = _layout.Keys.FirstOrDefault(k => k.Id == _draggingKeyId);

        if (sender is UIElement el)
            el.ReleaseMouseCapture();

        _draggingKeyId = null;
        _isResizingKey = false;

        if (key is not null)
            KeyModified?.Invoke(key);
    }

    private void DoneEditButton_Click(object sender, RoutedEventArgs e)
    {
        IsEditMode = false;
        EditModeExited?.Invoke();
    }
    #endregion

    #region Stylus / Graphics Tablet Pen Support
    private void KeysCanvas_StylusDown(object sender, StylusDownEventArgs e)
    {
        if (_isEditMode) return;
        var pt = e.GetPosition(KeysCanvas);
        var pts = e.GetStylusPoints(KeysCanvas);
        float pressure = pts.Count > 0 ? pts[^1].PressureFactor : 1.0f;
        StylusGestureStarted?.Invoke(pt.X, pt.Y, pressure);
    }

    private void KeysCanvas_StylusMove(object sender, StylusEventArgs e)
    {
        if (_isEditMode) return;
        var pt = e.GetPosition(KeysCanvas);
        var pts = e.GetStylusPoints(KeysCanvas);
        float pressure = pts.Count > 0 ? pts[^1].PressureFactor : 1.0f;
        StylusGestureMoved?.Invoke(pt.X, pt.Y, pressure);
    }

    private void KeysCanvas_StylusUp(object sender, StylusEventArgs e)
    {
        if (_isEditMode) return;
        StylusGestureEnded?.Invoke();
    }
    #endregion

    private static Brush ParseBrush(string hex, Brush fallback)
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            return new SolidColorBrush(color);
        }
        catch
        {
            return fallback;
        }
    }

    private static Color ParseColor(string hex, Color fallback)
    {
        try
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            return fallback;
        }
    }
}
