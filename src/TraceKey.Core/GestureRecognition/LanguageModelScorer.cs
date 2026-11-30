using TraceKey.Core.Dictionary;
using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Algorithm 4: Re-ranks recognition candidates using dictionary word frequency
/// and user-learned usage priors.
/// </summary>
public sealed class LanguageModelScorer
{
    private readonly IDictionaryService _dictionary;

    public LanguageModelScorer(IDictionaryService dictionary)
    {
        _dictionary = dictionary;
    }

    public IReadOnlyList<RecognitionCandidate> ScoreAndRank(
        IEnumerable<RecognitionCandidate> candidates,
        string languageCode,
        int maxCandidates = 5)
    {
        var freqLookup = _dictionary.GetWords(languageCode)
            .ToDictionary(w => w.Word, w => w.Frequency, StringComparer.OrdinalIgnoreCase);

        int maxFreq = freqLookup.Count > 0 ? Math.Max(1, freqLookup.Values.Max()) : 1;
        double logMax = Math.Log10(maxFreq + 10);

        return candidates
            .GroupBy(c => c.Word, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var best = g.OrderByDescending(x => x.Score).First();
                int freq = freqLookup.GetValueOrDefault(best.Word, 1);
                double freqPrior = Math.Log10(freq + 10) / logMax; // 0..1
                double finalScore = best.Score * 0.82 + freqPrior * 0.18;
                return best with { Score = Math.Round(finalScore, 4) };
            })
            .OrderByDescending(c => c.Score)
            .Take(maxCandidates)
            .ToList();
    }
}
