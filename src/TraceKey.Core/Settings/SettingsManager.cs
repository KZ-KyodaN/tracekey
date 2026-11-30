using System.Text.Json;
using TraceKey.Core.Models;

namespace TraceKey.Core.Settings;

/// <summary>
/// Persists and loads <see cref="AppSettings"/> as local JSON.
/// </summary>
public sealed class SettingsManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _settingsPath;

    public SettingsManager(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TraceKey",
            "settings.json");

        Current = Load();
    }

    public AppSettings Current { get; private set; }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                string json = File.ReadAllText(_settingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                    return loaded;
            }
        }
        catch
        {
            // Fall back to defaults on corrupted settings file
        }

        return new AppSettings();
    }

    public void Save()
    {
        string? dir = Path.GetDirectoryName(_settingsPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(Current, JsonOptions));
    }

    public void ResetToDefaults()
    {
        Current = new AppSettings();
        Save();
    }
}
