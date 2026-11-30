namespace TraceKey.Core.Models;

/// <summary>
/// Represents a complete, serializable keyboard layout.
/// </summary>
public sealed class KeyboardLayout
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en";
    public bool IsBuiltIn { get; set; }
    public double CanvasWidth { get; set; } = 660;
    public double CanvasHeight { get; set; } = 220;
    public double KeySpacing { get; set; } = 6;
    public List<KeyDefinition> Keys { get; set; } = new();

    public KeyboardLayout Clone(string newId, string newName) => new()
    {
        Id = newId,
        Name = newName,
        LanguageCode = LanguageCode,
        IsBuiltIn = false,
        CanvasWidth = CanvasWidth,
        CanvasHeight = CanvasHeight,
        KeySpacing = KeySpacing,
        Keys = Keys.Select(k => k.Clone(0, 0, k.IsDuplicate)).ToList()
    };
}
