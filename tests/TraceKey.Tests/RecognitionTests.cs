using TraceKey.Core.Dictionary;
using TraceKey.Core.GestureRecognition;
using TraceKey.Core.Layouts;
using TraceKey.Core.Models;

namespace TraceKey.Tests;

public class RecognitionTests : IDisposable
{
    private readonly string _tempDb;
    private readonly SqliteDictionaryService _dictionary;
    private readonly CompositeRecognitionEngine _engine;
    private readonly KeyboardLayout _qwerty;
    private readonly KeyboardLayout _jcuken;

    public RecognitionTests()
    {
        _tempDb = Path.Combine(Path.GetTempPath(), $"tracekey_test_{Guid.NewGuid():N}.db");
        _dictionary = new SqliteDictionaryService(_tempDb);
        _engine = new CompositeRecognitionEngine(_dictionary);
        _qwerty = LayoutManager.CreateQwertyLayout();
        _jcuken = LayoutManager.CreateRussianJcukenLayout();
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (File.Exists(_tempDb))
            File.Delete(_tempDb);
    }

    private static List<GesturePoint> SimulateSwipe(KeyboardLayout layout, string word, int stepsPerSegment = 8)
    {
        var points = new List<GesturePoint>();
        long ts = 0;

        var centers = new List<(double X, double Y)>();
        foreach (char ch in word.ToUpperInvariant())
        {
            var key = layout.Keys.First(k => k.Symbol.Equals(ch.ToString(), StringComparison.OrdinalIgnoreCase));
            centers.Add((key.CenterX, key.CenterY));
        }

        for (int i = 0; i < centers.Count - 1; i++)
        {
            var a = centers[i];
            var b = centers[i + 1];
            for (int s = 0; s < stepsPerSegment; s++)
            {
                double t = (double)s / stepsPerSegment;
                points.Add(new GesturePoint(
                    a.X + t * (b.X - a.X),
                    a.Y + t * (b.Y - a.Y),
                    ts += 12));
            }
        }

        if (centers.Count > 0)
            points.Add(new GesturePoint(centers[^1].X, centers[^1].Y, ts + 12));

        return points;
    }

    [Theory]
    [InlineData("hello")]
    [InlineData("world")]
    [InlineData("swipe")]
    [InlineData("keyboard")]
    public void CompositeEngine_RecognizesEnglishWords_OnQwerty(string targetWord)
    {
        var points = SimulateSwipe(_qwerty, targetWord);
        var results = _engine.Recognize(points, _qwerty, RecognitionAlgorithm.Composite, enableAutoCorrect: true);

        Assert.NotEmpty(results);
        Assert.Equal(targetWord, results[0].Word, ignoreCase: true);
    }

    [Theory]
    [InlineData("привет")]
    [InlineData("мир")]
    [InlineData("работа")]
    public void CompositeEngine_RecognizesRussianWords_OnJcuken(string targetWord)
    {
        var points = SimulateSwipe(_jcuken, targetWord);
        var results = _engine.Recognize(points, _jcuken, RecognitionAlgorithm.Composite, enableAutoCorrect: true);

        Assert.NotEmpty(results);
        Assert.Equal(targetWord, results[0].Word, ignoreCase: true);
    }

    [Fact]
    public void NearestKeyPath_RespectsDuplicateKeys()
    {
        var layout = _qwerty.Clone("custom-dup", "Custom Dup");
        // Place a duplicate 'E' key to the right of 'P'
        var pKey = layout.Keys.First(k => k.Symbol == "P");
        layout.Keys.Add(new KeyDefinition
        {
            Id = "dup-e",
            Symbol = "E",
            X = pKey.X + 70,
            Y = pKey.Y,
            Width = 58,
            Height = 58,
            IsDuplicate = true
        });

        var oKey = layout.Keys.First(k => k.Symbol == "O");
        var dupE = layout.Keys.First(k => k.Id == "dup-e");
        var points = new List<GesturePoint>
        {
            new(oKey.CenterX, oKey.CenterY, 0),
            new((oKey.CenterX + dupE.CenterX) / 2, dupE.CenterY, 15),
            new(dupE.CenterX, dupE.CenterY, 30)
        };

        string seq = NearestKeyPathRecognizer.ExtractKeySequence(points, layout);
        Assert.Equal("OE", seq);
    }
}
