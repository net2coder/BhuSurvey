using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using SkiaSharp;

namespace BhuSurvey.Rendering;

/// <summary>Overscanned full-geometry image at viewport pixel density. No tool overlays are cached.</summary>
public sealed class NavigationCache : IDisposable
{
    private SKSurface? surface;
    private SKImage? snapshot;
    private Viewport camera=new();
    private SceneRenderer? owner;
    private bool dark;
    private float thickness;
    private float textDensity;
    public int RebuildCount { get; private set; }
    public SKImage? Snapshot => snapshot;
    public Viewport CachedCamera => camera;
    public void Prime(SceneRenderer renderer,Viewport current)
    {
        var b=camera.WorldBounds; var v=current.WorldBounds;
        double ratio=current.PixelsPerUnit/camera.PixelsPerUnit;
        if(snapshot!=null && owner==renderer && dark==renderer.Dark && thickness==renderer.Thickness && textDensity==renderer.ViewerTextDensity && b.Left<=v.Left && b.Right>=v.Right && b.Bottom<=v.Bottom && b.Top>=v.Top && Math.Abs(ratio-1)<1e-12) return;
        snapshot?.Dispose(); snapshot=null;
        // Bound overscan, not pixel density. Large displays retain a full-resolution
        // viewport; smaller displays may reuse surrounding pixels while panning.
        double pixels=Math.Max(1,current.Width*current.Height);
        double overscan=Math.Min(1.6,Math.Sqrt(Math.Max(4_000_000,pixels)/pixels));
        int w=Math.Max(1,(int)Math.Ceiling(current.Width*overscan)),h=Math.Max(1,(int)Math.Ceiling(current.Height*overscan));
        if(surface==null||surface.Canvas.DeviceClipBounds.Width!=w||surface.Canvas.DeviceClipBounds.Height!=h) { surface?.Dispose(); surface=SKSurface.Create(new SKImageInfo(w,h)); }
        camera=new Viewport { Width=w,Height=h,Center=current.Center }; camera.Zoom(current.PixelsPerUnit,new Vec2(w/2d,h/2d));
        renderer.Draw(surface.Canvas,camera,true); snapshot=surface.Snapshot(); owner=renderer; dark=renderer.Dark; thickness=renderer.Thickness; textDensity=renderer.ViewerTextDensity; RebuildCount++;
    }
    public void Draw(SKCanvas canvas,SceneRenderer renderer,Viewport current)
    {
        Prime(renderer,current); var center=current.ToScreen(camera.Center); double scale=current.PixelsPerUnit/camera.PixelsPerUnit;
        var destination=SKRect.Create((float)(center.X-camera.Width*scale/2),(float)(center.Y-camera.Height*scale/2),(float)(camera.Width*scale),(float)(camera.Height*scale));
        canvas.DrawImage(snapshot!,destination,new SKSamplingOptions(SKFilterMode.Linear));
    }
    public void Invalidate() { snapshot?.Dispose(); snapshot=null; owner=null; }
    public void Dispose() { snapshot?.Dispose(); surface?.Dispose(); }
}
