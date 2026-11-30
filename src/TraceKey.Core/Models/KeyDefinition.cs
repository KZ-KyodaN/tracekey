using System.Text.Json.Serialization;

namespace TraceKey.Core.Models;

/// <summary>
/// Represents an independent, customizable key object on the overlay keyboard.
/// </summary>
public sealed class KeyDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Symbol { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 54;
    public double Height { get; set; } = 54;

    /// <summary>Optional hex color override for this key's background.</summary>
    public string? BackgroundColor { get; set; }

    /// <summary>Optional hex color override for this key's label.</summary>
    public string? TextColor { get; set; }

    /// <summary>Optional style classification (e.g. "default", "duplicate", "accent").</summary>
    public string StyleTag { get; set; } = "default";

    /// <summary>Weight multiplier during gesture recognition (default 1.0).</summary>
    public double RecognitionPriority { get; set; } = 1.0;

    /// <summary>Indicates whether this key is a user-placed duplicate of another symbol.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Horizontal offset of the symbol inside the key bounds.</summary>
    public double SymbolOffsetX { get; set; }

    /// <summary>Vertical offset of the symbol inside the key bounds.</summary>
    public double SymbolOffsetY { get; set; }

    [JsonIgnore]
    public double CenterX => X + Width / 2.0;

    [JsonIgnore]
    public double CenterY => Y + Height / 2.0;

    public bool Contains(double px, double py) =>
        px >= X && px <= X + Width && py >= Y && py <= Y + Height;

    public double DistanceToCenter(double px, double py)
    {
        double dx = px - CenterX;
        double dy = py - CenterY;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public KeyDefinition Clone(double offsetX = 16, double offsetY = 16, bool markAsDuplicate = true) => new()
    {
        Id = Guid.NewGuid().ToString("N")[..8],
        Symbol = Symbol,
        X = X + offsetX,
        Y = Y + offsetY,
        Width = Width,
        Height = Height,
        BackgroundColor = BackgroundColor,
        TextColor = TextColor,
        StyleTag = markAsDuplicate ? "duplicate" : StyleTag,
        RecognitionPriority = RecognitionPriority,
        IsDuplicate = markAsDuplicate,
        SymbolOffsetX = SymbolOffsetX,
        SymbolOffsetY = SymbolOffsetY
    };
}
