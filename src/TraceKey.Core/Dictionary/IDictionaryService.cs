namespace TraceKey.Core.Dictionary;

public sealed record DictionaryEntry(string Word, string LanguageCode, int Frequency, bool IsCustom);

public sealed record RecognitionHistoryEntry(long Id, string Word, string LanguageCode, string RawSequence, DateTime CreatedAt);

/// <summary>
/// Manages local word dictionaries, custom words, usage frequencies, and recognition history.
/// </summary>
public interface IDictionaryService
{
    IReadOnlyList<DictionaryEntry> GetWords(string languageCode);
    void AddCustomWord(string word, string languageCode);
    void RemoveCustomWord(string word, string languageCode);
    void RecordWordUsage(string word, string languageCode, string rawSequence);
    IReadOnlyList<RecognitionHistoryEntry> GetHistory(int limit = 50);
    void ClearHistory();
}
