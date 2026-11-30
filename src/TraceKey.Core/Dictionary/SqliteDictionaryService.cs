using Microsoft.Data.Sqlite;

namespace TraceKey.Core.Dictionary;

/// <summary>
/// SQLite-backed dictionary with in-memory language cache, built-in EN/RU wordlists,
/// custom words, usage frequency tracking, and recognition history.
/// </summary>
public sealed class SqliteDictionaryService : IDictionaryService
{
    private readonly string _connectionString;
    private readonly Dictionary<string, List<DictionaryEntry>> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public SqliteDictionaryService(string? databasePath = null)
    {
        string dbPath = databasePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TraceKey",
            "dictionary.db");

        string? dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS words (
                    word TEXT NOT NULL,
                    lang TEXT NOT NULL,
                    freq INTEGER NOT NULL DEFAULT 1,
                    is_custom INTEGER NOT NULL DEFAULT 0,
                    PRIMARY KEY (word, lang)
                );
                CREATE INDEX IF NOT EXISTS idx_words_lang ON words(lang);
                CREATE TABLE IF NOT EXISTS history (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    word TEXT NOT NULL,
                    lang TEXT NOT NULL,
                    raw_sequence TEXT NOT NULL,
                    created_at TEXT NOT NULL
                );
                """;
            cmd.ExecuteNonQuery();
        }

        SeedLanguageIfEmpty(conn, "en", BuiltInWordLists.English);
        SeedLanguageIfEmpty(conn, "ru", BuiltInWordLists.Russian);
    }

    private static void SeedLanguageIfEmpty(SqliteConnection conn, string lang, IReadOnlyList<string> words)
    {
        using var countCmd = conn.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM words WHERE lang = $lang AND is_custom = 0";
        countCmd.Parameters.AddWithValue("$lang", lang);
        long count = (long)(countCmd.ExecuteScalar() ?? 0L);
        if (count > 0) return;

        using var tx = conn.BeginTransaction();
        using var insertCmd = conn.CreateCommand();
        insertCmd.Transaction = tx;
        insertCmd.CommandText = "INSERT OR IGNORE INTO words (word, lang, freq, is_custom) VALUES ($word, $lang, $freq, 0)";
        var pWord = insertCmd.Parameters.Add("$word", SqliteType.Text);
        var pLang = insertCmd.Parameters.Add("$lang", SqliteType.Text);
        var pFreq = insertCmd.Parameters.Add("$freq", SqliteType.Integer);

        pLang.Value = lang;
        int total = words.Count;
        for (int i = 0; i < total; i++)
        {
            pWord.Value = words[i].ToLowerInvariant();
            // Higher rank = higher initial frequency
            pFreq.Value = Math.Max(10, total - i);
            insertCmd.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public IReadOnlyList<DictionaryEntry> GetWords(string languageCode)
    {
        lock (_lock)
        {
            if (_cache.TryGetValue(languageCode, out var cached))
                return cached;

            var list = LoadWordsFromDb(languageCode);
            _cache[languageCode] = list;
            return list;
        }
    }

    private List<DictionaryEntry> LoadWordsFromDb(string languageCode)
    {
        var result = new List<DictionaryEntry>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT word, lang, freq, is_custom FROM words WHERE lang = $lang ORDER BY freq DESC";
        cmd.Parameters.AddWithValue("$lang", languageCode.ToLowerInvariant());

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new DictionaryEntry(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetInt32(3) == 1));
        }

        return result;
    }

    public void AddCustomWord(string word, string languageCode)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        string normalized = word.Trim().ToLowerInvariant();
        string lang = languageCode.ToLowerInvariant();

        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO words (word, lang, freq, is_custom)
                VALUES ($word, $lang, 500, 1)
                ON CONFLICT(word, lang) DO UPDATE SET is_custom = 1, freq = MAX(freq, 500)
                """;
            cmd.Parameters.AddWithValue("$word", normalized);
            cmd.Parameters.AddWithValue("$lang", lang);
            cmd.ExecuteNonQuery();

            _cache.Remove(lang);
        }
    }

    public void RemoveCustomWord(string word, string languageCode)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        string normalized = word.Trim().ToLowerInvariant();
        string lang = languageCode.ToLowerInvariant();

        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM words WHERE word = $word AND lang = $lang AND is_custom = 1";
            cmd.Parameters.AddWithValue("$word", normalized);
            cmd.Parameters.AddWithValue("$lang", lang);
            cmd.ExecuteNonQuery();

            _cache.Remove(lang);
        }
    }

    public void RecordWordUsage(string word, string languageCode, string rawSequence)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        string normalized = word.Trim().ToLowerInvariant();
        string lang = languageCode.ToLowerInvariant();

        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    INSERT INTO words (word, lang, freq, is_custom)
                    VALUES ($word, $lang, 50, 1)
                    ON CONFLICT(word, lang) DO UPDATE SET freq = freq + 25
                    """;
                cmd.Parameters.AddWithValue("$word", normalized);
                cmd.Parameters.AddWithValue("$lang", lang);
                cmd.ExecuteNonQuery();
            }

            using (var histCmd = conn.CreateCommand())
            {
                histCmd.CommandText = """
                    INSERT INTO history (word, lang, raw_sequence, created_at)
                    VALUES ($word, $lang, $seq, $ts)
                    """;
                histCmd.Parameters.AddWithValue("$word", normalized);
                histCmd.Parameters.AddWithValue("$lang", lang);
                histCmd.Parameters.AddWithValue("$seq", rawSequence);
                histCmd.Parameters.AddWithValue("$ts", DateTime.UtcNow.ToString("O"));
                histCmd.ExecuteNonQuery();
            }

            _cache.Remove(lang);
        }
    }

    public IReadOnlyList<RecognitionHistoryEntry> GetHistory(int limit = 50)
    {
        var list = new List<RecognitionHistoryEntry>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, word, lang, raw_sequence, created_at FROM history ORDER BY id DESC LIMIT $limit";
        cmd.Parameters.AddWithValue("$limit", limit);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new RecognitionHistoryEntry(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                DateTime.TryParse(reader.GetString(4), out var dt) ? dt : DateTime.UtcNow));
        }

        return list;
    }

    public void ClearHistory()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM history";
        cmd.ExecuteNonQuery();
    }
}
