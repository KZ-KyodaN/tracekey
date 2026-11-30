using TraceKey.Core.Dictionary;
using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Algorithm 3: Probabilistic spatial key-likelihood + ordered subsequence alignment.
/// Evaluates how well a dictionary word aligns with the trajectory's key-proximity probabilities.
/// </summary>
public sealed class ProbabilisticRecognizer : IGestureRecognizer
{
    private readonly IDictionaryService _dictionary;

    public ProbabilisticRecognizer(IDictionaryService dictionary)
    {
        _dictionary = dictionary;
    }

    public string Name => "Probabilistic Word Recognition";

    public IReadOnlyList<RecognitionCandidate> Recognize(
        IReadOnlyList<GesturePoint> points,
        KeyboardLayout layout,
        int maxCandidates = 5)
    {
        if (points.Count == 0 || layout.Keys.Count == 0)
            return Array.Empty<RecognitionCandidate>();

        string rawSeq = NearestKeyPathRecognizer.ExtractKeySequence(points, layout).ToLowerInvariant();
        if (string.IsNullOrEmpty(rawSeq))
            return Array.Empty<RecognitionCandidate>();

        double sigma = layout.Keys.Average(k => k.Width) * 0.85;
        double twoSigmaSq = 2.0 * sigma * sigma;

        // Precompute max Gaussian likelihood of each symbol appearing anywhere along the trajectory
        var symbolMaxLikelihood = new Dictionary<string, double>();
        foreach (var key in layout.Keys)
        {
            string sym = key.Symbol.ToLowerInvariant();
            double maxProb = 0;
            foreach (var pt in points)
            {
                double d = key.DistanceToCenter(pt.X, pt.Y);
                double p = Math.Exp(-(d * d) / twoSigmaSq) * Math.Min(1.5, key.RecognitionPriority);
                if (p > maxProb) maxProb = p;
            }

            if (!symbolMaxLikelihood.TryGetValue(sym, out double existing) || maxProb > existing)
                symbolMaxLikelihood[sym] = maxProb;
        }

        var words = _dictionary.GetWords(layout.LanguageCode);
        var candidates = new List<RecognitionCandidate>();

        foreach (var entry in words)
        {
            if (entry.Word.Length == 0) continue;
            if (entry.Word[0] != rawSeq[0] && symbolMaxLikelihood.GetValueOrDefault(entry.Word[0].ToString(), 0) < 0.35)
                continue;

            double sumLogProb = 0;
            bool viable = true;
            foreach (char ch in entry.Word)
            {
                double p = symbolMaxLikelihood.GetValueOrDefault(ch.ToString(), 0);
                if (p < 0.08)
                {
                    viable = false;
                    break;
                }
                sumLogProb += p;
            }

            if (!viable) continue;

            double avgCharProb = sumLogProb / entry.Word.Length;
            double seqMatch = SubsequenceOrderScore(entry.Word, rawSeq);
            double score = avgCharProb * 0.55 + seqMatch * 0.45;

            if (score > 0.25)
                candidates.Add(new RecognitionCandidate(entry.Word, score, Name, rawSeq));
        }

        return candidates
            .OrderByDescending(c => c.Score)
            .Take(maxCandidates)
            .ToList();
    }

    private static double SubsequenceOrderScore(string word, string rawSeq)
    {
        int wi = 0;
        for (int ri = 0; ri < rawSeq.Length && wi < word.Length; ri++)
        {
            if (rawSeq[ri] == word[wi])
                wi++;
            // Skip consecutive duplicate letters in the target word (e.g. "hello" vs "helo")
            while (wi < word.Length && wi > 0 && word[wi] == word[wi - 1] && rawSeq[ri] == word[wi])
                wi++;
        }

        return (double)wi / word.Length;
    }
}
