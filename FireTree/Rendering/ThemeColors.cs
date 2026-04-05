using SkiaSharp;

namespace FireTree.Rendering;

public readonly struct ColorSet
{
    public SKColor NodeBackground { get; init; }
    public SKColor NodeHover      { get; init; }
    public SKColor NodeBorder     { get; init; }
    public SKColor Edge           { get; init; }
    public SKColor Text           { get; init; }
    public SKColor TextSecondary  { get; init; }
    public SKColor ExpandIcon     { get; init; }
    public SKColor LoadingSpinner { get; init; }
}

public static class ThemeColors
{
    public static readonly ColorSet Dark = new()
    {
        NodeBackground = new(0xCC2A2A2A),
        NodeHover      = new(0xCC3E3E3E),
        NodeBorder     = new(0xFF484848),
        Edge           = new(0xFF606060),
        Text           = new(0xFFE8E8E8),
        TextSecondary  = new(0xFFAAAAAA),
        ExpandIcon     = new(0xFF888888),
        LoadingSpinner = new(0xFF60AAFF),
    };

    public static readonly ColorSet Light = new()
    {
        NodeBackground = new(0xCCF0F0F0),
        NodeHover      = new(0xCCE0E0E0),
        NodeBorder     = new(0xFFCCCCCC),
        Edge           = new(0xFFAAAAAA),
        Text           = new(0xFF1A1A1A),
        TextSecondary  = new(0xFF555555),
        ExpandIcon     = new(0xFF777777),
        LoadingSpinner = new(0xFF0070C0),
    };
}
