using System.Text;
using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Algorithm 1: Extracts an ordered sequence of keys from the trajectory using
/// spatial containment, dwell/speed weighting, corner detection, and consecutive deduplication.
/// </summary>
public sealed class NearestKeyPathRecognizer : IGestureRecognizer
{
    public string Name => "Nearest Key Path";

    public IReadOnlyList<RecognitionCandidate> Recognize(
        IReadOnlyList<GesturePoint> points,
        KeyboardLayout layout,
        int maxCandidates = 5)
    {
        if (points.Count == 0 || layout.Keys.Count == 0)
            return Array.Empty<RecognitionCandidate>();

        string sequence = ExtractKeySequence(points, layout);
        if (string.IsNullOrEmpty(sequence))
            return Array.Empty<RecognitionCandidate>();

        return new[]
        {
            new RecognitionCandidate(sequence.ToLowerInvariant(), 1.0, Name, sequence)
        };
    }

    /// <summary>
    /// Extracts the deduplicated key sequence, prioritizing start/end points,
    /// slow-speed dwell points, and sharp turning corners.
    /// </summary>
    public static string ExtractKeySequence(IReadOnlyList<GesturePoint> points, KeyboardLayout layout)
    {
        if (points.Count == 0 || layout.Keys.Count == 0)
            return string.Empty;

        var rawHits = new List<(KeyDefinition Key, double Weight)>();

        for (int i = 0; i < points.Count; i++)
        {
            var pt = points[i];
            var key = FindBestKey(pt.X, pt.Y, layout);
            if (key is null) continue;

            bool isEndpoint = i == 0 || i == points.Count - 1;
            double angle = TrajectoryUtils.TurningAngle(points, i);
            double speed = EstimateSpeed(points, i);

            // Intentional targets: endpoints, corners (> 28 deg), or slower dwell (< 0.8 px/ms)
            double weight = isEndpoint ? 3.0 : (angle > 0.48 ? 2.0 : (speed < 0.8 ? 1.2 : 0.6));
            rawHits.Add((key, weight * key.RecognitionPriority));
        }

        if (rawHits.Count == 0) return string.Empty;

        // Collapse consecutive identical symbols, keeping only keys with sufficient accumulated weight
        var collapsed = new List<(string Symbol, double TotalWeight)>();
        foreach (var hit in rawHits)
        {
            if (collapsed.Count > 0 && collapsed[^1].Symbol.Equals(hit.Key.Symbol, StringComparison.OrdinalIgnoreCase))
            {
                var prev = collapsed[^1];
                collapsed[^1] = (prev.Symbol, prev.TotalWeight + hit.Weight);
            }
            else
            {
                collapsed.Add((hit.Key.Symbol, hit.Weight));
            }
        }

        var sb = new StringBuilder();
        for (int i = 0; i < collapsed.Count; i++)
        {
            // Always keep first and last key; filter fleeting pass-throughs in the middle
            if (i == 0 || i == collapsed.Count - 1 || collapsed[i].TotalWeight >= 1.0)
                sb.Append(collapsed[i].Symbol);
        }

        return sb.ToString();
    }

    public static KeyDefinition? FindBestKey(double x, double y, KeyboardLayout layout)
    {
        KeyDefinition? bestContaining = null;
        double bestContainingScore = double.MaxValue;
        foreach (var k in layout.Keys)
        {
            if (k.Contains(x, y))
            {
                double score = k.DistanceToCenter(x, y) / Math.Max(0.1, k.RecognitionPriority);
                if (score < bestContainingScore)
                {
                    bestContainingScore = score;
                    bestContaining = k;
                }
            }
        }
        if (bestContaining is not null)
            return bestContaining;

        KeyDefinition? nearest = null;
        double bestScore = double.MaxValue;
        foreach (var k in layout.Keys)
        {
            double d = k.DistanceToCenter(x, y) / Math.Max(0.1, k.RecognitionPriority);
            if (d < bestScore)
            {
                bestScore = d;
                nearest = k;
            }
        }

        // Only snap if reasonably close to keyboard bounds
        return bestScore <= 80 ? nearest : null;
    }

    private static double EstimateSpeed(IReadOnlyList<GesturePoint> points, int index)
    {
        if (points.Count < 2) return 0;
        int prev = Math.Max(0, index - 1);
        int next = Math.Min(points.Count - 1, index + 1);
        long dt = Math.Max(1, points[next].TimestampMs - points[prev].TimestampMs);
        double dist = TrajectoryUtils.Distance(points[prev].X, points[prev].Y, points[next].X, points[next].Y);
        return dist / dt;
    }
}
