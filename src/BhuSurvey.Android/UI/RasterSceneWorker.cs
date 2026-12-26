using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Rendering;
using SkiaSharp;
using SkiaSharp.Views.Android;
using Bitmap=Android.Graphics.Bitmap;

namespace BhuSurvey.Android.UI;

/// <summary>One raster worker; obsolete requests coalesce instead of queuing behind touch input.</summary>
internal sealed class RasterSceneWorker(Action<RasterSceneWorker.Frame> deliver,Action<RasterSceneWorker.Loupe> deliverLoupe,Action failed) : IDisposable
{
    internal readonly record struct Key(SceneRenderer Renderer,int Revision,Vec2 Center,double Scale,int Width,int Height,bool Dark,float Thickness,bool CoarseOnly,float LabelDensity=0);
    internal sealed class Frame(Key key,Viewport camera,Viewport coarseCamera,int cacheVersion,Bitmap? full,Bitmap? coarse) : IDisposable
    {
        public Key Key { get; }=key;
        public Viewport Camera { get; }=camera;
        public Viewport CoarseCamera { get; }=coarseCamera;
        public int CacheVersion { get; }=cacheVersion;
        public Bitmap? Full=full;
        public Bitmap? Coarse=coarse;
        public void Dispose() { Full?.Dispose(); Coarse?.Dispose(); }
    }
    internal sealed class Loupe(Key key,SKImage image) : IDisposable
    {
        public Key Key { get; }=key;
        public SKImage Image { get; }=image;
        public void Dispose()=>Image.Dispose();
    }
    private readonly object gate=new();
    private readonly List<SceneRenderer> retired=[];
    private readonly NavigationCache navigation=new();
    private SKSurface? fullSurface;
    private Key? pending,lastSubmitted,pendingLoupe,lastLoupe;
    private SceneRenderer? owner;
    private int cacheRevision=-1;
    private int acceptedCacheVersion;
    private bool running,disposed;

    public static Viewport Camera(Key key)
    {
        var camera=new Viewport { Width=key.Width,Height=key.Height,Center=key.Center };
        camera.Zoom(key.Scale,new Vec2(key.Width/2d,key.Height/2d));
        return camera;
    }
    public void SetScene(SceneRenderer scene)
    {
        lock(gate)
        {
            if(owner!=null) retired.Add(owner);
            owner=scene; pending=pendingLoupe=lastSubmitted=lastLoupe=null;
            Start();
        }
    }
    public void Request(Key key)
    {
        lock(gate)
        {
            if(disposed||key==lastSubmitted) return;
            pending=lastSubmitted=key; Start();
        }
    }
    public void RequestLoupe(Key key)
    {
        lock(gate)
        {
            if(disposed||key==lastLoupe) return;
            pendingLoupe=lastLoupe=key; Start();
        }
    }
    public void AcceptCache(int version) { lock(gate) acceptedCacheVersion=version; }
    public void Reject(Key key) { lock(gate) { if(lastSubmitted==key) lastSubmitted=null; } }
    private void Start() { if(!running) { running=true; _=Task.Run(Run); } }
    private void Run()
    {
        while(true)
        {
            Key? request,loupe;
            SceneRenderer[] cleanup;
            lock(gate)
            {
                cleanup=retired.ToArray(); retired.Clear();
                request=pending; pending=null;
                loupe=request==null?pendingLoupe:null;
                if(loupe!=null) pendingLoupe=null;
                if(request==null&&loupe==null) { running=false; if(disposed) { navigation.Dispose(); fullSurface?.Dispose(); fullSurface=null; } }
            }
            foreach(var renderer in cleanup) renderer.Dispose();
            if(request==null&&loupe==null)
            {
                return;
            }
            try
            {
                var key=request??loupe!.Value;
                key.Renderer.Dark=key.Dark; key.Renderer.Thickness=key.Thickness; key.Renderer.ViewerTextDensity=key.LabelDensity;
                var camera=Camera(key);
                if(request!=null)
                {
                    Bitmap? full=null,coarse=null;
                    try
                    {
                        if(!key.CoarseOnly)
                        {
                            if(fullSurface==null||fullSurface.Canvas.DeviceClipBounds.Width!=key.Width||fullSurface.Canvas.DeviceClipBounds.Height!=key.Height)
                            {
                                fullSurface?.Dispose(); fullSurface=null;
                                fullSurface=SKSurface.Create(new SKImageInfo(key.Width,key.Height))??throw new OutOfMemoryException("Unable to allocate drawing surface.");
                            }
                            key.Renderer.Draw(fullSurface.Canvas,camera);
                            using var image=fullSurface.Snapshot(); full=image.ToBitmap();
                        }
                        if(cacheRevision!=key.Revision) { navigation.Invalidate(); cacheRevision=key.Revision; }
                        navigation.Prime(key.Renderer,camera);
                        // The UI already owns the last cache bitmap. Only transfer
                        // another native allocation when its pixels actually changed.
                        bool transfer; lock(gate) transfer=acceptedCacheVersion!=navigation.RebuildCount;
                        if(transfer) coarse=navigation.Snapshot!.ToBitmap();
                        var frame=new Frame(key,camera,navigation.CachedCamera,navigation.RebuildCount,full,coarse);
                        full=coarse=null; deliver(frame);
                    }
                    finally { full?.Dispose(); coarse?.Dispose(); }
                }
                else
                {
                    using var surface=SKSurface.Create(new SKImageInfo(key.Width,key.Height));
                    key.Renderer.Draw(surface.Canvas,camera);
                    deliverLoupe(new Loupe(key,surface.Snapshot()));
                }
            }
            catch(Exception error)
            {
                global::Android.Util.Log.Error("BhuSurvey",$"Drawing raster failed: {error}");
                if(request!=null) failed();
                lock(gate) { lastSubmitted=lastLoupe=null; }
            }
        }
    }
    public void Dispose()
    {
        lock(gate)
        {
            if(disposed) return;
            disposed=true; pending=pendingLoupe=null;
            if(owner!=null) { retired.Add(owner); owner=null; }
            Start();
        }
    }
}
