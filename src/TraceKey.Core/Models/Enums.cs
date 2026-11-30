namespace TraceKey.Core.Models;

/// <summary>
/// Defines how swipe gesture recording is triggered.
/// </summary>
public enum ActivationMode
{
    /// <summary>Hold a keyboard key (default: Right Alt).</summary>
    KeyboardHold = 0,

    /// <summary>Hold left mouse button / pen tip over the overlay.</summary>
    MouseHold = 1,

    /// <summary>Both keyboard hold and mouse/pen hold are active.</summary>
    Hybrid = 2
}

/// <summary>
/// Application and overlay visual theme.
/// </summary>
public enum ThemeMode
{
    Dark = 0,
    Light = 1,
    System = 2
}

/// <summary>
/// Visual shape of individual keys on the overlay.
/// </summary>
public enum KeyShape
{
    Sharp = 0,
    Rounded = 1,
    Pill = 2
}

/// <summary>
/// Gesture recognition algorithm strategy.
/// </summary>
public enum RecognitionAlgorithm
{
    /// <summary>Combines Nearest Key Path, Geometric DTW, Probabilistic, and Language Model scoring.</summary>
    Composite = 0,

    /// <summary>Spatial key-hit sequence with corner/dwell filtering.</summary>
    NearestKeyPath = 1,

    /// <summary>Resampled geometric trajectory matching against idealized word paths.</summary>
    GeometricDtw = 2,

    /// <summary>Gaussian spatial probability + language model scoring.</summary>
    Probabilistic = 3
}
