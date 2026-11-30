using System.Text.Json;
using TraceKey.Core.Models;

namespace TraceKey.Core.Layouts;

/// <summary>
/// Manages built-in (QWERTY, ЙЦУКЕН) and custom user keyboard layouts.
/// </summary>
public sealed class LayoutManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _layoutsDir;
    private readonly List<KeyboardLayout> _layouts = new();

    public LayoutManager(string? layoutsDirectory = null)
    {
        _layoutsDir = layoutsDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TraceKey",
            "layouts");

        Directory.CreateDirectory(_layoutsDir);
        LoadAll();
    }

    public IReadOnlyList<KeyboardLayout> Layouts => _layouts;

    public KeyboardLayout GetLayout(string id) =>
        _layouts.FirstOrDefault(l => l.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
        ?? _layouts[0];

    public void SaveLayout(KeyboardLayout layout)
    {
        if (string.IsNullOrWhiteSpace(layout.Id))
            layout.Id = $"custom-{Guid.NewGuid().ToString("N")[..6]}";

        int existingIndex = _layouts.FindIndex(l => l.Id.Equals(layout.Id, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
            _layouts[existingIndex] = layout;
        else
            _layouts.Add(layout);

        string path = Path.Combine(_layoutsDir, $"{SanitizeFileName(layout.Id)}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(layout, JsonOptions));
    }

    public bool DeleteCustomLayout(string id)
    {
        var layout = _layouts.FirstOrDefault(l => l.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (layout is null || layout.IsBuiltIn)
            return false;

        _layouts.Remove(layout);
        string path = Path.Combine(_layoutsDir, $"{SanitizeFileName(id)}.json");
        if (File.Exists(path))
            File.Delete(path);

        return true;
    }

    public void ResetBuiltInLayout(string id)
    {
        string path = Path.Combine(_layoutsDir, $"{SanitizeFileName(id)}.json");
        if (File.Exists(path))
            File.Delete(path);

        LoadAll();
    }

    public void LoadAll()
    {
        _layouts.Clear();
        _layouts.Add(CreateQwertyLayout());
        _layouts.Add(CreateRussianJcukenLayout());

        foreach (string file in Directory.GetFiles(_layoutsDir, "*.json"))
        {
            try
            {
                string json = File.ReadAllText(file);
                var loaded = JsonSerializer.Deserialize<KeyboardLayout>(json, JsonOptions);
                if (loaded is null || string.IsNullOrWhiteSpace(loaded.Id)) continue;

                int idx = _layouts.FindIndex(l => l.Id.Equals(loaded.Id, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                    _layouts[idx] = loaded;
                else
                    _layouts.Add(loaded);
            }
            catch
            {
                // Ignore malformed layout files
            }
        }
    }

    public static KeyboardLayout CreateQwertyLayout()
    {
        var rows = new[]
        {
            ("QWERTYUIOP", 0.0),
            ("ASDFGHJKL", 0.45),
            ("ZXCVBNM", 1.15)
        };

        return BuildStandardLayout("qwerty-en", "QWERTY (English)", "en", rows, 58, 58, 6);
    }

    public static KeyboardLayout CreateRussianJcukenLayout()
    {
        var rows = new[]
        {
            ("ЙЦУКЕНГШЩЗХЪ", 0.0),
            ("ФЫВАПРОЛДЖЭ", 0.35),
            ("ЯЧСМИТЬБЮ", 0.85)
        };

        return BuildStandardLayout("jcuken-ru", "ЙЦУКЕН (Русский)", "ru", rows, 50, 56, 5);
    }

    private static KeyboardLayout BuildStandardLayout(
        string id,
        string name,
        string lang,
        (string Keys, double OffsetUnits)[] rows,
        double keyW,
        double keyH,
        double spacing)
    {
        const double padX = 16;
        const double padY = 16;
        var keys = new List<KeyDefinition>();
        double maxWidth = 0;

        for (int r = 0; r < rows.Length; r++)
        {
            (string rowChars, double offsetUnits) = rows[r];
            double startX = padX + offsetUnits * (keyW + spacing);
            double y = padY + r * (keyH + spacing);

            for (int c = 0; c < rowChars.Length; c++)
            {
                double x = startX + c * (keyW + spacing);
                keys.Add(new KeyDefinition
                {
                    Id = $"{id}-{r}-{c}",
                    Symbol = rowChars[c].ToString(),
                    X = x,
                    Y = y,
                    Width = keyW,
                    Height = keyH,
                    StyleTag = "default",
                    RecognitionPriority = 1.0
                });

                maxWidth = Math.Max(maxWidth, x + keyW + padX);
            }
        }

        double totalHeight = padY * 2 + rows.Length * keyH + (rows.Length - 1) * spacing;
        return new KeyboardLayout
        {
            Id = id,
            Name = name,
            LanguageCode = lang,
            IsBuiltIn = true,
            CanvasWidth = Math.Ceiling(maxWidth),
            CanvasHeight = Math.Ceiling(totalHeight),
            KeySpacing = spacing,
            Keys = keys
        };
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }
}
