namespace TraceKey.Core.Models;

/// <summary>
/// Persistent user configuration for TraceKey.
/// </summary>
public sealed class AppSettings
{
    // Activation & Input
    public ActivationMode ActivationMode { get; set; } = ActivationMode.KeyboardHold;
    public int ActivationVirtualKey { get; set; } = 0xA5; // VK_RMENU (Right Alt)
    public int EmergencyCancelVirtualKey { get; set; } = 0x1B; // VK_ESCAPE
    public bool OverlayEnabled { get; set; } = true;
    public bool ShowOverlayOnlyWhenActive { get; set; } = true;

    // Layout & Position
    public string ActiveLayoutId { get; set; } = "qwerty-en";
    public double OverlayLeft { get; set; } = -1; // -1 = auto center bottom
    public double OverlayTop { get; set; } = -1;
    public double OverlayScale { get; set; } = 1.0;

    // Appearance
    public ThemeMode ThemeMode { get; set; } = ThemeMode.Dark;
    public double OverlayOpacity { get; set; } = 0.92;
    public KeyShape KeyShape { get; set; } = KeyShape.Rounded;
    public double KeyCornerRadius { get; set; } = 4.0;
    public double KeyBorderThickness { get; set; } = 1.0;
    public string KeyBackgroundColor { get; set; } = "#1E2024";
    public string KeyTextColor { get; set; } = "#F3F4F6";
    public string KeyHighlightColor { get; set; } = "#3B82F6";
    public string TrailColor { get; set; } = "#60A5FA";
    public double TrailThickness { get; set; } = 3.0;
    public double TrailOpacity { get; set; } = 0.85;
    public bool EnableVisualEffects { get; set; } = true;
    public bool ShowRecognizedLettersPill { get; set; } = true;

    // Gesture & Recognition
    public RecognitionAlgorithm Algorithm { get; set; } = RecognitionAlgorithm.Composite;
    public double MinSampleDistancePx { get; set; } = 4.0;
    public double JitterFilterPx { get; set; } = 2.5;
    public bool EnableAutoCorrect { get; set; } = true;
    public bool AppendTrailingSpace { get; set; } = true;
    public bool AutoCapitalizeSentence { get; set; } = false;

    // General
    public bool LaunchAtStartup { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
}
