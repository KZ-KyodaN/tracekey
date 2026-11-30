using TraceKey.Core.Dictionary;
using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Orchestrates the pluggable gesture recognition modules according to user configuration.
/// </summary>
public sealed class CompositeRecognitionEngine
{
    private readonly NearestKeyPathRecognizer _nearestPath;
    private readonly GeometricGestureRecognizer _geometric;
    private readonly ProbabilisticRecognizer _probabilistic;
    private readonly LanguageModelScorer _languageModel;

    public CompositeRecognitionEngine(IDictionaryService dictionary)
    {
        _nearestPath = new NearestKeyPathRecognizer();
        _geometric = new GeometricGestureRecognizer(dictionary);
        _probabilistic = new ProbabilisticRecognizer(dictionary);
        _languageModel = new LanguageModelScorer(dictionary);
    }

    public IReadOnlyList<RecognitionCandidate> Recognize(
        IReadOnlyList<GesturePoint> points,
        KeyboardLayout layout,
        RecognitionAlgorithm algorithm,
        bool enableAutoCorrect,
        int maxCandidates = 5)
    {
        if (points.Count == 0 || layout.Keys.Count == 0)
            return Array.Empty<RecognitionCandidate>();

        if (!enableAutoCorrect || algorithm == RecognitionAlgorithm.NearestKeyPath)
            return _nearestPath.Recognize(points, layout, maxCandidates);

        if (algorithm == RecognitionAlgorithm.GeometricDtw)
        {
            var geo = _geometric.Recognize(points, layout, maxCandidates * 2);
            var ranked = _languageModel.ScoreAndRank(geo, layout.LanguageCode, maxCandidates);
            return ranked.Count > 0 ? ranked : _nearestPath.Recognize(points, layout, maxCandidates);
        }

        if (algorithm == RecognitionAlgorithm.Probabilistic)
        {
            var prob = _probabilistic.Recognize(points, layout, maxCandidates * 2);
            var ranked = _languageModel.ScoreAndRank(prob, layout.LanguageCode, maxCandidates);
            return ranked.Count > 0 ? ranked : _nearestPath.Recognize(points, layout, maxCandidates);
        }

        // Composite: fuse Geometric + Probabilistic + Language Model
        var geoResults = _geometric.Recognize(points, layout, 15);
        var probResults = _probabilistic.Recognize(points, layout, 15);

        var merged = new Dictionary<string, RecognitionCandidate>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in geoResults)
            merged[c.Word] = c with { Score = c.Score * 0.65, AlgorithmUsed = "Composite" };

        foreach (var c in probResults)
        {
            if (merged.TryGetValue(c.Word, out var existing))
                merged[c.Word] = existing with { Score = existing.Score + c.Score * 0.35 };
            else
                merged[c.Word] = c with { Score = c.Score * 0.35, AlgorithmUsed = "Composite" };
        }

        var finalRanked = _languageModel.ScoreAndRank(merged.Values, layout.LanguageCode, maxCandidates);
        return finalRanked.Count > 0 ? finalRanked : _nearestPath.Recognize(points, layout, maxCandidates);
    }
}
