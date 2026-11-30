using System.Windows;
using TraceKey.App.Overlay;
using TraceKey.Core.Dictionary;
using TraceKey.Core.GestureRecognition;
using TraceKey.Core.Layouts;
using TraceKey.Core.Models;
using TraceKey.Core.Settings;
using TraceKey.Platform;
using Application = System.Windows.Application;

namespace TraceKey.App.Services;

/// <summary>
/// Central application coordinator connecting global input hooks, overlay rendering,
/// gesture recording, recognition, dictionary learning, and text injection.
/// </summary>
public sealed class AppCoordinator : IDisposable
{
    public SettingsManager SettingsManager { get; }
    public LayoutManager LayoutManager { get; }
    public SqliteDictionaryService Dictionary { get; }
    public CompositeRecognitionEngine RecognitionEngine { get; }
    public GestureRecorder Recorder { get; }
    public GlobalInputHook InputHook { get; }
    public TextInjectionEngine TextInjector { get; }
    public ThemeManager ThemeManager { get; }
    public TrayService TrayService { get; }
    public OverlayWindow Overlay { get; }

    private bool _isMouseGestureActive;
    private bool _isKeyboardGestureActive;

    public AppCoordinator()
    {
        SettingsManager = new SettingsManager();
        LayoutManager = new LayoutManager();
        Dictionary = new SqliteDictionaryService();
        RecognitionEngine = new CompositeRecognitionEngine(Dictionary);
        Recorder = new GestureRecorder();
        InputHook = new GlobalInputHook();
        TextInjector = new TextInjectionEngine();
        ThemeManager = new ThemeManager();
        TrayService = new TrayService();
        Overlay = new OverlayWindow();

        WireEvents();
        ApplyAllSettings();
        InputHook.Install();
    }

    public AppSettings Settings => SettingsManager.Current;
    public KeyboardLayout ActiveLayout => LayoutManager.GetLayout(Settings.ActiveLayoutId);

    public event Action? StateChanged;
    public event Action<string, IReadOnlyList<RecognitionCandidate>>? WordRecognized;

    private void WireEvents()
    {
        InputHook.ActivationKeyDown += () => Application.Current.Dispatcher.BeginInvoke(OnActivationKeyDown);
        InputHook.ActivationKeyUp += () => Application.Current.Dispatcher.BeginInvoke(OnActivationKeyUp);
        InputHook.EmergencyCancelPressed += () => Application.Current.Dispatcher.BeginInvoke(CancelActiveGesture);
        InputHook.MouseMoved += (x, y) => Application.Current.Dispatcher.BeginInvoke(() => OnGlobalMouseMove(x, y));
        InputHook.LeftButtonDown += (x, y) => Application.Current.Dispatcher.BeginInvoke(() => OnGlobalLeftDown(x, y));
        InputHook.LeftButtonUp += (x, y) => Application.Current.Dispatcher.BeginInvoke(() => OnGlobalLeftUp(x, y));

        Overlay.OverlayMoved += (left, top) =>
        {
            Settings.OverlayLeft = left;
            Settings.OverlayTop = top;
            SettingsManager.Save();
        };

        Overlay.StylusGestureStarted += (x, y, p) =>
        {
            if (Settings.ActivationMode is ActivationMode.MouseHold or ActivationMode.Hybrid)
            {
                _isMouseGestureActive = true;
                StartRecording();
                RecordPoint(x, y, p);
            }
        };
        Overlay.StylusGestureMoved += (x, y, p) =>
        {
            if (_isMouseGestureActive || _isKeyboardGestureActive)
                RecordPoint(x, y, p);
        };
        Overlay.StylusGestureEnded += () =>
        {
            if (_isMouseGestureActive)
            {
                _isMouseGestureActive = false;
                FinishAndInjectGesture();
            }
        };

        TrayService.ToggleOverlayRequested += () =>
        {
            Settings.OverlayEnabled = !Settings.OverlayEnabled;
            SettingsManager.Save();
            ApplyAllSettings();
            StateChanged?.Invoke();
        };

        TrayService.ToggleEditModeRequested += () =>
        {
            SetEditMode(!Overlay.IsEditMode);
        };
    }

    public void ApplyAllSettings()
    {
        ThemeManager.ApplyTheme(Settings.ThemeMode);
        Recorder.JitterFilterPx = Settings.JitterFilterPx;

        InputHook.IsEnabled = Settings.OverlayEnabled;
        InputHook.ActivationVirtualKey = Settings.ActivationVirtualKey;
        InputHook.EmergencyCancelVirtualKey = Settings.EmergencyCancelVirtualKey;

        Overlay.ApplySettingsAndLayout(Settings, ActiveLayout);
        TrayService.UpdateOverlayState(Settings.OverlayEnabled);

        UpdateOverlayVisibility();
    }

    public void UpdateOverlayVisibility()
    {
        if (!Settings.OverlayEnabled)
        {
            Overlay.Hide();
            return;
        }

        if (Overlay.IsEditMode)
        {
            Overlay.Show();
            return;
        }

        bool shouldShow = Settings.ActivationMode switch
        {
            ActivationMode.KeyboardHold => !Settings.ShowOverlayOnlyWhenActive || _isKeyboardGestureActive,
            ActivationMode.MouseHold => true,
            ActivationMode.Hybrid => !Settings.ShowOverlayOnlyWhenActive || _isKeyboardGestureActive || _isMouseGestureActive,
            _ => true
        };

        if (shouldShow && !Overlay.IsVisible)
            Overlay.Show();
        else if (!shouldShow && Overlay.IsVisible)
            Overlay.Hide();
    }

    public void SetEditMode(bool enabled)
    {
        if (enabled)
        {
            CancelActiveGesture();
            Settings.OverlayEnabled = true;
        }

        Overlay.IsEditMode = enabled;
        UpdateOverlayVisibility();
        StateChanged?.Invoke();
    }

    private void OnActivationKeyDown()
    {
        if (!Settings.OverlayEnabled || Overlay.IsEditMode) return;
        if (Settings.ActivationMode is not (ActivationMode.KeyboardHold or ActivationMode.Hybrid)) return;

        _isKeyboardGestureActive = true;
        UpdateOverlayVisibility();
        StartRecording();
    }

    private void OnActivationKeyUp()
    {
        if (!_isKeyboardGestureActive) return;
        _isKeyboardGestureActive = false;
        FinishAndInjectGesture();
        UpdateOverlayVisibility();
    }

    private void OnGlobalLeftDown(int screenX, int screenY)
    {
        if (!Settings.OverlayEnabled || Overlay.IsEditMode) return;
        if (Settings.ActivationMode is not (ActivationMode.MouseHold or ActivationMode.Hybrid)) return;

        if (Overlay.TryScreenToCanvasPoint(screenX, screenY, out var pt))
        {
            _isMouseGestureActive = true;
            StartRecording();
            RecordPoint(pt.X, pt.Y, 1.0f);
        }
    }

    private void OnGlobalMouseMove(int screenX, int screenY)
    {
        if (!Recorder.IsRecording || Overlay.IsEditMode) return;
        if (Overlay.TryScreenToCanvasPoint(screenX, screenY, out var pt))
        {
            RecordPoint(pt.X, pt.Y, 1.0f);
        }
    }

    private void OnGlobalLeftUp(int screenX, int screenY)
    {
        if (!_isMouseGestureActive) return;
        _isMouseGestureActive = false;
        FinishAndInjectGesture();
    }

    private void StartRecording()
    {
        Overlay.ClearTrail();
        Recorder.Start();
    }

    private void RecordPoint(double x, double y, float pressure)
    {
        if (Recorder.AddPoint(x, y, pressure))
        {
            string liveSeq = NearestKeyPathRecognizer.ExtractKeySequence(Recorder.Points, ActiveLayout);
            Overlay.UpdateTrail(Recorder.Points, liveSeq);
        }
    }

    private void FinishAndInjectGesture()
    {
        var points = Recorder.Stop();
        if (points.Count == 0)
        {
            Overlay.ClearTrail();
            return;
        }

        var layout = ActiveLayout;
        var candidates = RecognitionEngine.Recognize(
            points,
            layout,
            Settings.Algorithm,
            Settings.EnableAutoCorrect,
            maxCandidates: 5);

        if (candidates.Count == 0)
        {
            Overlay.ClearTrail();
            return;
        }

        string chosen = candidates[0].Word;
        if (Settings.AutoCapitalizeSentence && chosen.Length > 0)
            chosen = char.ToUpperInvariant(chosen[0]) + chosen[1..];

        string toInject = Settings.AppendTrailingSpace ? chosen + " " : chosen;
        TextInjector.InjectText(toInject);

        Dictionary.RecordWordUsage(candidates[0].Word, layout.LanguageCode, candidates[0].MatchedKeySequence);
        Overlay.ShowRecognizedResult(chosen);
        WordRecognized?.Invoke(chosen, candidates);
        StateChanged?.Invoke();
    }

    public void CancelActiveGesture()
    {
        _isKeyboardGestureActive = false;
        _isMouseGestureActive = false;
        Recorder.Cancel();
        Overlay.ClearTrail();
        UpdateOverlayVisibility();
    }

    public void Dispose()
    {
        InputHook.Dispose();
        TrayService.Dispose();
        Overlay.Close();
    }
}
