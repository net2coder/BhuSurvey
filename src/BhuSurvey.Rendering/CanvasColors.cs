using SkiaSharp;

namespace BhuSurvey.Rendering;

/// <summary>Canvas, raster caches and loupe share the same paper. Source entity colors remain intact.</summary>
public static class CanvasColors
{
    public static SKColor Background(bool dark) => dark?new(10,12,14):new(251,249,244);
    public static SKColor DarkNeutralInk => new(230,236,232);
}
