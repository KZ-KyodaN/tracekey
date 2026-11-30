using TraceKey.Core.Dictionary;
using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Algorithm 2: Resamples the user's trajectory and compares it geometrically against
/// idealized word trajectories constructed from the active keyboard layout (supporting duplicate keys).
/// </summary>
public sealed class GeometricGestureRecognizer : IGestureRecognizer
{
    private const int ResampleCount = 24;
    private readonly IDictionaryService _dictionary;

    public GeometricGestureRecognizer(IDictionaryService dictionary)
    {
        _dictionary = dictionary;
    }

    public string Name => "Geometric Gesture Matching";

    public IReadOnlyList<RecognitionCandidate> Recognize(
        IReadOnlyList<GesturePoint> points,
        KeyboardLayout layout,
        int maxCandidates = 5)
    {
        if (points.Count == 0 || layout.Keys.Count == 0)
            return Array.Empty<RecognitionCandidate>();

        var userPath = points.Select(p => (p.X, p.Y)).ToList();
        var resampledUser = TrajectoryUtils.Resample(userPath, ResampleCount);

        var startCandidates = GetNearbySymbols(points[0].X, points[0].Y, layout, 3);
        var endCandidates = GetNearbySymbols(points[^1].X, points[^1].Y, layout, 3);

        // Build lookup from symbol -> all key instances (supports duplicate keys!)
        var keyMap = layout.Keys
            .GroupBy(k => k.Symbol.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.ToList());

        var words = _dictionary.GetWords(layout.LanguageCode);
        var scored = new List<RecognitionCandidate>();
        string rawSeq = NearestKeyPathRecognizer.ExtractKeySequence(points, layout);

        // Single-tap / very short gesture handling
        double totalLen = TrajectoryUtils.PathLength(userPath);
        if (totalLen < 22 && startCandidates.Count > 0)
        {
            string tapChar = startCandidates[0].Symbol;
            return new[]
            {
                new RecognitionCandidate(tapChar, 0.95, Name, tapChar)
            };
        }

        double maxKeyDim = layout.Keys.Max(k => Math.Max(k.Width, k.Height));
        double normScale = Math.Max(40.0, maxKeyDim * 1.8);

        foreach (var entry in words)
        {
            if (entry.Word.Length < 2) continue;

            string first = entry.Word[0].ToString();
            string last = entry.Word[^1].ToString();

            int startRank = startCandidates.FindIndex(s => s.Symbol == first);
            int endRank = endCandidates.FindIndex(s => s.Symbol == last);
            if (startRank < 0 || endRank < 0) continue;

            var idealPath = BuildIdealPath(entry.Word, keyMap, points[0]);
            if (idealPath is null) continue;

            var resampledIdeal = TrajectoryUtils.Resample(idealPath, ResampleCount);
            double meanDist = TrajectoryUtils.MeanPointDistance(resampledUser, resampledIdeal);

            // Convert spatial distance into a 0..1 similarity score
            double geoScore = Math.Exp(-(meanDist * meanDist) / (2.0 * normScale * normScale));
            double anchorBonus = 1.0 - (startRank * 0.08 + endRank * 0.08);
            double combined = geoScore * anchorBonus;

            if (combined > 0.15)
            {
                scored.Add(new RecognitionCandidate(entry.Word, combined, Name, rawSeq));
            }
        }

        return scored
            .OrderByDescending(c => c.Score)
            .Take(maxCandidates)
            .ToList();
    }

    private static List<(string Symbol, double Distance)> GetNearbySymbols(
        double x, double y, KeyboardLayout layout, int topN)
    {
        return layout.Keys
            .Select(k => (Symbol: k.Symbol.ToLowerInvariant(), Distance: k.DistanceToCenter(x, y) / Math.Max(0.2, k.RecognitionPriority)))
            .GroupBy(item => item.Symbol)
            .Select(g => g.OrderBy(item => item.Distance).First())
            .OrderBy(item => item.Distance)
            .Take(topN)
            .ToList();
    }

    private static List<(double X, double Y)>? BuildIdealPath(
        string word,
        Dictionary<string, List<KeyDefinition>> keyMap,
        GesturePoint startPoint)
    {
        var path = new List<(double X, double Y)>(word.Length);
        double curX = startPoint.X;
        double curY = startPoint.Y;

        foreach (char ch in word)
        {
            string sym = ch.ToString();
            if (!keyMap.TryGetValue(sym, out var candidates) || candidates.Count == 0)
                return null;

            // Choose the key instance closest to the current path position (handles duplicate keys naturally)
            KeyDefinition best = candidates[0];
            if (candidates.Count > 1)
            {
                double bestDist = double.MaxValue;
                foreach (var k in candidates)
                {
                    double d = k.DistanceToCenter(curX, curY) / Math.Max(0.2, k.RecognitionPriority);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = k;
                    }
                }
            }

            path.Add((best.CenterX, best.CenterY));
            curX = best.CenterX;
            curY = best.CenterY;
        }

        return path;
    }
}
