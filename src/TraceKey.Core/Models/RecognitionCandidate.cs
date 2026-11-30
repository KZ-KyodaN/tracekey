namespace TraceKey.Core.Models;

/// <summary>
/// Ranked word candidate produced by the gesture recognition engine.
/// </summary>
public sealed record RecognitionCandidate(
    string Word,
    double Score,
    string AlgorithmUsed,
    string MatchedKeySequence);
