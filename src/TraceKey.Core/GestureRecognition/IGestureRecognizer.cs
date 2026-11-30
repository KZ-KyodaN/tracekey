using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Contract for modular swipe gesture recognition algorithms.
/// </summary>
public interface IGestureRecognizer
{
    string Name { get; }

    IReadOnlyList<RecognitionCandidate> Recognize(
        IReadOnlyList<GesturePoint> points,
        KeyboardLayout layout,
        int maxCandidates = 5);
}
