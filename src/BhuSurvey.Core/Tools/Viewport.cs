using BhuSurvey.Core.Geometry;

namespace BhuSurvey.Core.Tools;

public sealed class Viewport
{
    public Vec2 Center { get; set; }
    public double PixelsPerUnit { get; private set; } = 1;
    public double Width { get; set; } = 1;
    public double Height { get; set; } = 1;
    public Vec2 ToWorld(Vec2 screen) => new(Center.X+(screen.X-Width/2)/PixelsPerUnit,Center.Y-(screen.Y-Height/2)/PixelsPerUnit);
    public Vec2 ToScreen(Vec2 world) => new(Width/2+(world.X-Center.X)*PixelsPerUnit,Height/2-(world.Y-Center.Y)*PixelsPerUnit);
    public Box WorldBounds => new(Center.X-Width/2/PixelsPerUnit,Center.Y-Height/2/PixelsPerUnit,Center.X+Width/2/PixelsPerUnit,Center.Y+Height/2/PixelsPerUnit);
    public void Pan(double dx,double dy) => Center += new Vec2(-dx/PixelsPerUnit,dy/PixelsPerUnit);
    public void Zoom(double factor,Vec2 focus)
    {
        if(!double.IsFinite(factor)||factor<=0) return;
        var before=ToWorld(focus); PixelsPerUnit=Math.Clamp(PixelsPerUnit*factor,1e-9,1e9); Center+=before-ToWorld(focus);
    }
    public void Fit(Box bounds)
    {
        if(bounds.IsEmpty) return;
        Center=bounds.Center;
        PixelsPerUnit=Math.Clamp(Math.Min(Math.Max(1,Width-64)/Math.Max(bounds.Width,1e-6),Math.Max(1,Height-96)/Math.Max(bounds.Height,1e-6)),1e-9,1e9);
    }
}
