using Android.Content;
using Android.Views;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Rendering;
using SkiaSharp;
using SkiaSharp.Views.Android;

namespace BhuSurvey.Android.UI;

public sealed class DrawingView : FrameLayout
{
    private readonly SKCanvasView overlay;
    private readonly RasterImageView imageCanvas;
    private readonly RasterSceneWorker worker;
    private global::Android.Graphics.Bitmap? fullBitmap,coarseBitmap;
    private Viewport? fullCamera,coarseCamera;
    private RasterSceneWorker.Loupe? loupe;
    private int revision;
    private volatile bool disposed;
    public Viewport Camera { get; }=new();
    public SceneRenderer? Renderer { get; private set; }
    public bool Dark { get; set; }=true;
    public double FitBottomInset { get; set; }
    public double FitTopInset { get; set; }
    public double FitPointInset { get; set; }
    public float Thickness { get; set; }=1;
    public bool PointMode { get; set; }
    public bool AreaPickMode { get; set; }
    public AreaBoundary? AreaBoundary { get; set; }
    public Box? SearchHighlight { get; set; }
    public (AreaBoundary Boundary,string Label)[] PartitionBoundaries { get; set; }=[];
    public bool NumberBoundarySides { get; set; }
    public event Action<Vec2>? AreaTapped;
    public event Action? FrameReady;
    public event Action? RenderFailed;
    public bool SnapEnabled { get; set; }=true;
    public SnapKind SnapTypes { get; set; }=SnapKind.All;
    public event Action<Vec2,SnapKind>? PointPlaced;
    public IReadOnlyList<Vec2> MeasurePoints { get; set; }=[];
    public MeasurementChain? ClosureMeasurement { get; set; }
    public (MeasuredRegion Region,string Label)[] ClosureRegions { get; set; }=[];
    public (DetectedPlot Plot,string Label)[] DetectedPlots { get; set; }=[];
    public (AreaBoundary Boundary,AreaLabelAnchor Anchor,string Text)? SingleAreaLabel { get; set; }
    public (Vec2 A,Vec2 B,string Text)[] MeasurementLabels { get; set; }=[];
    public IReadOnlyList<Vec2>? LabeledMeasurePoints { get; set; }
    public AreaBoundary? LabeledAreaBoundary { get; set; }
    private readonly List<SKRect> occupiedLabels=[];
    private sealed class AreaTextCache(InteriorAreaLabel layout,string text)
    {
        public InteriorAreaLabel Layout=layout;
        public string Text=text;
        public (string Value,string Unit) Caption=InteriorAreaLabel.Caption(text);
        public double Scale;
        public int Revision=-1;
        public Box? Placement;
        public float FontSize;
        public readonly List<Box> Obstacles=[];
    }
    private readonly Dictionary<AreaBoundary,AreaTextCache> areaTextCache=new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<AreaBoundary> activeAreaLabels=new(ReferenceEqualityComparer.Instance);
    private readonly List<int> textQuery=[];
    private readonly List<Box> labelObstacles=[];
    private readonly List<AreaBoundary> retiredLabels=[];
    private readonly SKTypeface areaTypeface=SKTypeface.FromFamilyName(null,new SKFontStyle(SKFontStyleWeight.SemiBold,SKFontStyleWidth.Normal,SKFontStyleSlant.Upright));
    private readonly SKFont areaValueFont,areaUnitFont;
    private readonly SKPaint areaTextPaint=new() {IsAntialias=true};
    private readonly SKPaint areaTextBack=new() {IsAntialias=true};
    private bool ClosureVisible => ClosureMeasurement is {} chain && ReferenceEquals(MeasurePoints,chain.Points);
    public SnapResult? Preview { get; private set; }
    private bool aiming;
    private Vec2 finger;
    private readonly float density;
    private Vec2 last;
    private float previousSpan;
    private bool gesturing;
    private long lastTap;
    private Vec2 down;
    private bool moved;
    private bool wasMulti;
    public DrawingView(Context context) : base(context)
    {
        density=context.Resources?.DisplayMetrics?.Density??1;
        areaValueFont=new(areaTypeface,20*density);areaUnitFont=new(SKTypeface.Default,11*density);
        ContentDescription="Drawing canvas. Drag to pan, pinch to zoom, double tap to fit.";
        imageCanvas=new RasterImageView(context);
        overlay=new SKCanvasView(context);
        AddView(imageCanvas,new LayoutParams(-1,-1));
        AddView(overlay,new LayoutParams(-1,-1));
        overlay.PaintSurface+=(_,e)=> { e.Surface.Canvas.Clear(SKColors.Transparent); DrawOverlay(e.Surface.Canvas); };
        worker=new RasterSceneWorker(frame=>
        {
            try { if(disposed||!Post(()=>Accept(frame))) frame.Dispose(); }
            catch(ObjectDisposedException) { frame.Dispose(); }
        },result=>
        {
            try { if(disposed||!Post(()=>
            {
                if(disposed||result.Key.Renderer!=Renderer||result.Key.Revision!=revision) { result.Dispose(); return; }
                loupe?.Dispose(); loupe=result; if(aiming) overlay.Invalidate();
            })) result.Dispose(); }
            catch(ObjectDisposedException) { result.Dispose(); }
        },()=> { if(!disposed) Post(()=> { if(!disposed) RenderFailed?.Invoke(); }); });
    }
    public void SetScene(SceneRenderer renderer)
    {
        if(Renderer?.Scene!=renderer.Scene) DetectedPlots=[];
        Renderer=renderer; worker.SetScene(renderer); revision++;
        areaTextCache.Clear();
        imageCanvas.SetImage(null); fullBitmap?.Dispose(); coarseBitmap?.Dispose();
        fullBitmap=coarseBitmap=null; fullCamera=coarseCamera=null;
        loupe?.Dispose(); loupe=null; Preview=null; SearchHighlight=null; aiming=false; Fit();
    }
    public void Fit()
        => Fit(Renderer?.VisibleBounds()??Box.Empty);
    public void Fit(Box bounds)
    {
        Camera.Width=Width; Camera.Height=Height;
        if(Renderer!=null)
        {
            double top=Math.Clamp(FitTopInset,0,Math.Max(0,Height-120*density));
            double inset=Math.Clamp(FitBottomInset+FitPointInset,0,Math.Max(0,Height-top-120*density));
            Camera.Height=Height-inset-top; Camera.Fit(bounds); Camera.Height=Height;
            Camera.Center-=new Vec2(0,(inset-top)/(2*Camera.PixelsPerUnit));
        }
        Invalidate();
    }
    protected override void OnSizeChanged(int w,int h,int oldw,int oldh)
    {
        base.OnSizeChanged(w,h,oldw,oldh); Camera.Width=w; Camera.Height=h; Invalidate();
    }
    public override bool OnInterceptTouchEvent(MotionEvent? e)=>true;
    // Only bitmap transforms and tool overlays run on the UI thread. Geometry rasterization,
    // cache refreshes and magnifier rendering run on one coalescing background worker.
    public override void Invalidate()
    {
        if(overlay==null||disposed) return;
        var background=CanvasColors.Background(Dark); SetBackgroundColor(new(background.Red,background.Green,background.Blue));
        if(Renderer!=null && Width>0 && Height>0)
        {
            if(!gesturing||NeedsCoarseFrame()) worker.Request(Key(Camera,gesturing));
            PresentImage();
        }
        bool showOverlay=!gesturing||AreaBoundary!=null||MeasurePoints.Count>0||ClosureVisible&&ClosureRegions.Length>0||DetectedPlots.Length>0;
        overlay.Visibility=showOverlay?ViewStates.Visible:ViewStates.Invisible;
        if(showOverlay) overlay.Invalidate();
    }
    private RasterSceneWorker.Key Key(Viewport camera,bool coarse=false)=>new(Renderer!,revision,camera.Center,camera.PixelsPerUnit,(int)camera.Width,(int)camera.Height,Dark,Thickness,coarse,density);
    private bool NeedsCoarseFrame()
    {
        if(coarseCamera==null) return true;
        var b=coarseCamera.WorldBounds; var v=Camera.WorldBounds; double ratio=Camera.PixelsPerUnit/coarseCamera.PixelsPerUnit;
        return b.Left>v.Left||b.Right<v.Right||b.Bottom>v.Bottom||b.Top<v.Top||Math.Abs(ratio-1)>=1e-12;
    }
    private void Accept(RasterSceneWorker.Frame frame)
    {
        if(disposed||frame.Key.Renderer!=Renderer||frame.Key.Revision!=revision||frame.Key.Dark!=Dark||frame.Key.Thickness!=Thickness)
        {
            worker.Reject(frame.Key); frame.Dispose(); if(!disposed) Invalidate(); return;
        }
        var oldFull=fullBitmap; var oldCoarse=coarseBitmap;
        if(frame.Full!=null) { fullBitmap=frame.Full; frame.Full=null; fullCamera=frame.Camera; }
        if(frame.Coarse!=null) { coarseBitmap=frame.Coarse; frame.Coarse=null; coarseCamera=frame.CoarseCamera; worker.AcceptCache(frame.CacheVersion); }
        PresentImage();
        if(oldFull!=fullBitmap) oldFull?.Dispose(); if(oldCoarse!=coarseBitmap) oldCoarse?.Dispose(); frame.Dispose();
        if(!gesturing) overlay.Invalidate();
        FrameReady?.Invoke();
    }
    private void PresentImage()
    {
        var bitmap=gesturing?coarseBitmap??fullBitmap:fullBitmap??coarseBitmap;
        var cached=gesturing?coarseCamera??fullCamera:fullCamera??coarseCamera;
        if(bitmap==null||cached==null) return;
        if(imageCanvas.SetImage(bitmap))
        {
            imageCanvas.LayoutParameters=new LayoutParams((int)cached.Width,(int)cached.Height) { LeftMargin=(int)((Camera.Width-cached.Width)/2),TopMargin=(int)((Camera.Height-cached.Height)/2) };
            imageCanvas.PivotX=(float)(cached.Width/2); imageCanvas.PivotY=(float)(cached.Height/2);
        }
        var center=Camera.ToScreen(cached.Center); float scale=(float)(Camera.PixelsPerUnit/cached.PixelsPerUnit);
        imageCanvas.ScaleX=imageCanvas.ScaleY=scale;
        imageCanvas.TranslationX=(float)(center.X-Camera.Width/2);
        imageCanvas.TranslationY=(float)(center.Y-Camera.Height/2);
    }
    private void Aim(Vec2 touch)
    {
        finger=touch; var target=new Vec2(touch.X,Math.Max(12,touch.Y-56*density));
        var world=Camera.ToWorld(target);
        Preview=SnapEnabled ? Renderer?.Scene.Snaps?.Find(world,Camera.PixelsPerUnit,SnapTypes,20*density,MeasurePoints.Count>0?MeasurePoints[^1]:null)??new SnapResult(world,SnapKind.None,0) : new(world,SnapKind.None,0);
        if(SnapEnabled&&ClosureVisible&&ClosureMeasurement is { } chain&&Preview is {} current)
            Preview=chain.SnapClosure(world,Camera.PixelsPerUnit,SnapTypes,20*density,current);
        if(Renderer!=null && Preview is { } snap)
        {
            int size=(int)(96*density); var zoom=new Viewport { Width=size,Height=size,Center=snap.Point };
            zoom.Zoom(Camera.PixelsPerUnit*3,new Vec2(size/2d,size/2d)); worker.RequestLoupe(Key(zoom));
        }
    }
    private void DrawOverlay(SKCanvas c)
    {
        occupiedLabels.Clear();
        activeAreaLabels.Clear();
        if(SearchHighlight is { } b&&!b.IsEmpty) {
            var a=Camera.ToScreen(new(b.Left,b.Top)); var z=Camera.ToScreen(new(b.Right,b.Bottom));
            var rect=new SKRect((float)a.X-8*density,(float)a.Y-8*density,(float)z.X+8*density,(float)z.Y+8*density);
            using var p=new SKPaint {Color=Highlight.WithAlpha(25),IsAntialias=true,Style=SKPaintStyle.Fill}; c.DrawRoundRect(rect,6*density,6*density,p);
            p.Style=SKPaintStyle.Stroke; p.StrokeWidth=2*density; p.Color=Highlight; c.DrawRoundRect(rect,6*density,6*density,p);
        }
        DrawArea(c);
        DrawDetectedPlots(c);
        DrawFieldOverlays(c);
        DrawClosureRegions(c);
        DrawMeasurementAnnotations(c);
        DrawMeasurement(c);
        retiredLabels.Clear();
        foreach(var key in areaTextCache.Keys) if(!activeAreaLabels.Contains(key)) retiredLabels.Add(key);
        foreach(var key in retiredLabels) areaTextCache.Remove(key);
        if(!PointMode || Preview is not { } snap) return;
        DrawSnapOverlay(c,snap);
    }
    private void DrawFieldOverlays(SKCanvas c)
    {
        foreach(var (boundary,label) in PartitionBoundaries) {
            DrawBoundary(c,boundary,new SKColor(17,139,93)); var p=Camera.ToScreen(boundary.Bounds.Center);
            using var font=new SKFont(SKTypeface.Default,14*density); using var paint=new SKPaint {Color=Highlight,IsAntialias=true}; LabelOnCanvas(c,label,(float)p.X,(float)p.Y,font,paint,SKTextAlign.Center);
        }
        if(NumberBoundarySides&&AreaBoundary is {} numbered) {
            using var font=new SKFont(SKTypeface.Default,12*density); using var paint=new SKPaint {Color=Highlight,IsAntialias=true}; var ring=numbered.Rings[0];
            for(int i=0;i<ring.Length;i++) { var p=Camera.ToScreen((ring[i]+ring[(i+1)%ring.Length])/2); if(p.X>=0&&p.X<=Width&&p.Y>=0&&p.Y<=Height) LabelOnCanvas(c,(i+1).ToString(),(float)p.X,(float)p.Y,font,paint,SKTextAlign.Center); }
        }
    }
    private void DrawSnapOverlay(SKCanvas c,SnapResult snap)
    {
        var screen=Camera.ToScreen(snap.Point);
        using var paint=new SKPaint { Color=Highlight,IsAntialias=true,Style=SKPaintStyle.Stroke,StrokeWidth=2*density };
        Marker(c,(float)screen.X,(float)screen.Y,snap.Kind,7*density,paint);
        if(!aiming) return;
        paint.Color=Highlight.WithAlpha(100); c.DrawLine((float)screen.X,(float)screen.Y,(float)finger.X,(float)finger.Y,paint);
        float radius=48*density, x=(float)(finger.X<Camera.Width/2?Camera.Width-radius-16*density:radius+16*density),y=radius+18*density;
        c.Save(); using(var clip=new SKPath()) { clip.AddCircle(x,y,radius); c.ClipPath(clip,SKClipOperation.Intersect,true); }
        c.Translate(x-radius,y-radius);
        c.DrawColor(CanvasColors.Background(Dark));
        if(loupe is { } zoom && zoom.Key.Center==snap.Point && zoom.Key.Revision==revision) c.DrawImage(zoom.Image,0,0);
        paint.Color=Highlight; Marker(c,radius,radius,snap.Kind,7*density,paint); c.Restore(); c.DrawCircle(x,y,radius,paint);
        using var font=new SKFont(SKTypeface.Default,12*density); paint.Style=SKPaintStyle.Fill;
        string label=snap.Kind==SnapKind.None?"FREE POINT":snap.Kind.ToString().ToUpperInvariant();
        LabelOnCanvas(c,label,x,y+radius+20*density,font,paint,SKTextAlign.Center);
    }
    private SKColor Highlight=>Dark?new(138,232,92):new(17,75,53);
    private void DrawArea(SKCanvas c)
    {
        if(AreaBoundary is not { } boundary) return;
        DrawBoundary(c,boundary,Highlight);
        if(SingleAreaLabel is {} label&&ReferenceEquals(label.Boundary,boundary))
            DrawInteriorLabel(c,boundary,label.Anchor,label.Text,Highlight);
    }
    private void DrawClosureRegions(SKCanvas c)
    {
        if(!ClosureVisible) return;
        for(int i=0;i<ClosureRegions.Length;i++)
        {
            var (region,label)=ClosureRegions[i];
            if(!region.Boundary.Bounds.Intersects(Camera.WorldBounds)) continue;
            var color=SKColor.FromHsl((95+i*137.508f)%360,65,Dark?66:32);
            DrawBoundary(c,region.Boundary,color);
            DrawInteriorLabel(c,region.Boundary,new(region.LabelPoint,region.LabelClearance),label,color);
        }
    }
    private void DrawDetectedPlots(SKCanvas c)
    {
        if(DetectedPlots.Length==0) return;
        var visible=Camera.WorldBounds;
        foreach(var (plot,label) in DetectedPlots)
        {
            if(!plot.Boundary.Bounds.Intersects(visible)) continue;
            var color=SKColor.FromHsl((95+plot.Seed.ColorId*137.508f)%360,65,Dark?66:32);
            DrawBoundary(c,plot.Boundary,color);
            if(plot.Detection.Label is not {} placement) continue;
            DrawInteriorLabel(c,plot.Boundary,placement,label,color);
        }
    }
    private void DrawBoundary(SKCanvas c,AreaBoundary boundary,SKColor color)
    {
        using var path=new SKPath { FillType=SKPathFillType.EvenOdd };
        foreach(var ring in boundary.Rings)
        {
            if(ring.Length<3) continue;
            var a=Camera.ToScreen(ring[0]); path.MoveTo((float)a.X,(float)a.Y);
            foreach(var p in ring.Skip(1)) { var s=Camera.ToScreen(p); path.LineTo((float)s.X,(float)s.Y); } path.Close();
        }
        using var paint=new SKPaint { IsAntialias=true,Style=SKPaintStyle.Fill,Color=color.WithAlpha(42) }; c.DrawPath(path,paint);
        paint.Style=SKPaintStyle.Stroke; paint.StrokeWidth=4*density; paint.Color=Dark?new(24,29,34):new(245,243,239); c.DrawPath(path,paint);
        paint.StrokeWidth=2*density; paint.Color=color; c.DrawPath(path,paint);
    }
    private void DrawInteriorLabel(SKCanvas c,AreaBoundary boundary,AreaLabelAnchor placement,string text,SKColor color)
    {
        if(Renderer==null) return;
        activeAreaLabels.Add(boundary);
        if(!areaTextCache.TryGetValue(boundary,out var cached)||cached.Text!=text)
            areaTextCache[boundary]=cached=new(new(boundary,placement),text);
        double pixels=Camera.PixelsPerUnit;
        var top=Camera.ToWorld(new(6*density,Math.Max(6*density,FitTopInset)));
        var bottom=Camera.ToWorld(new(Width-6*density,Height-Math.Max(6*density,FitBottomInset)));
        var viewport=new Box(top.X,bottom.Y,bottom.X,top.Y);
        if(cached.Scale!=pixels||cached.Revision!=revision)
        {
            Renderer.PlotLabels.Obstacles(boundary.Bounds,pixels,density,textQuery,cached.Obstacles,Renderer.Scene);
            cached.Scale=pixels;cached.Revision=revision;cached.Placement=null;
        }
        labelObstacles.Clear();labelObstacles.AddRange(cached.Obstacles);
        foreach(var occupied in occupiedLabels)
        {
            var a=Camera.ToWorld(new(occupied.Left,occupied.Bottom));var b=Camera.ToWorld(new(occupied.Right,occupied.Top));
            labelObstacles.Add(new(a.X,a.Y,b.X,b.Y));
        }
        if(cached.Placement is {} old&&(old.Left<viewport.Left||old.Right>viewport.Right||old.Bottom<viewport.Bottom||old.Top>viewport.Top||labelObstacles.Any(b=>b.Intersects(old)))) cached.Placement=null;
        var font=areaValueFont;var unitFont=areaUnitFont;
        if(cached.Placement==null)
        {
            for(int size=20;size>=14;size-=2)
            {
                font.Size=size*density;
                double width=Math.Max(font.MeasureText(cached.Caption.Value),unitFont.MeasureText(cached.Caption.Unit))+12*density;
                double height=font.Size+(cached.Caption.Unit.Length>0?unitFont.Size+3*density:0)+10*density;
                cached.Placement=cached.Layout.Place(width/pixels,height/pixels,3*density/pixels,labelObstacles,viewport);
                if(cached.Placement!=null){cached.FontSize=font.Size;break;}
            }
        }
        if(cached.Placement is not {} box) return;
        font.Size=cached.FontSize;
        var anchor=Camera.ToScreen(box.Center);
        var rect=SKRect.Create((float)(anchor.X-box.Width*pixels/2),(float)(anchor.Y-box.Height*pixels/2),(float)(box.Width*pixels),(float)(box.Height*pixels));
        var back=areaTextBack;var paint=areaTextPaint;
        back.Color=Dark?new(24,29,34,245):new(245,243,239,248);paint.Color=color;
        c.DrawRoundRect(rect,5*density,5*density,back);
        c.DrawText(cached.Caption.Value,(float)anchor.X,rect.Top+5*density+font.Size*.8f,SKTextAlign.Center,font,paint);
        if(cached.Caption.Unit.Length>0) c.DrawText(cached.Caption.Unit,(float)anchor.X,rect.Bottom-5*density,SKTextAlign.Center,unitFont,paint);
        occupiedLabels.Add(rect);
    }
    private void DrawMeasurementAnnotations(SKCanvas c)
    {
        bool distance=LabeledMeasurePoints!=null&&ReferenceEquals(MeasurePoints,LabeledMeasurePoints);
        bool area=LabeledAreaBoundary!=null&&ReferenceEquals(AreaBoundary,LabeledAreaBoundary);
        if(!distance&&!area) return;
        using var font=new SKFont(SKTypeface.Default,11*density);
        using var paint=new SKPaint { Color=Highlight,IsAntialias=true };
        int drawn=0;
        foreach(var (a,b,text) in MeasurementLabels)
        {
            var start=Camera.ToScreen(a); var end=Camera.ToScreen(b); var middle=(start+end)/2;
            float width=font.MeasureText(text)+8*density,height=font.Size+5*density;
            if(Vec2.Distance(start,end)<width+20*density||middle.X<0||middle.X>Width||middle.Y<0||middle.Y>Height) continue;
            double angle=Math.Atan2(end.Y-start.Y,end.X-start.X);
            if(angle>Math.PI/2) angle-=Math.PI; else if(angle<-Math.PI/2) angle+=Math.PI;
            float w=(float)(Math.Abs(Math.Cos(angle))*width+Math.Abs(Math.Sin(angle))*height);
            float h=(float)(Math.Abs(Math.Sin(angle))*width+Math.Abs(Math.Cos(angle))*height);
            var box=new SKRect((float)middle.X-w/2-2*density,(float)middle.Y-h/2-2*density,(float)middle.X+w/2+2*density,(float)middle.Y+h/2+2*density);
            if(!LabelFits(box)) continue;
            c.Save(); c.Translate((float)middle.X,(float)middle.Y); c.RotateDegrees((float)(angle*180/Math.PI));
            LabelOnCanvas(c,text,0,font.Size*.3f,font,paint,SKTextAlign.Center,false); c.Restore(); occupiedLabels.Add(box);
            if(++drawn>=128) break; // Display density only; all values remain in details.
        }
        if(area&&AreaBoundary is {HasCurves:false} boundary)
        {
            var ring=boundary.Rings[0];
            for(int i=0;i<ring.Length&&drawn<128;i++)
            {
                var point=Camera.ToScreen(ring[i]);
                if(point.X<0||point.X>Width||point.Y<0||point.Y>Height) continue;
                c.DrawCircle((float)point.X,(float)point.Y,3*density,paint);
                if(DrawCornerLabel(c,VertexName(i),point,font,paint)) drawn++;
            }
        }
    }
    private static string VertexName(int index)
    {
        string result="";
        do { result=(char)('A'+index%26)+result; index=index/26-1; } while(index>=0);
        return result;
    }
    private SKRect LabelBounds(string text,float x,float y,SKFont font,SKTextAlign align)
    {
        float width=font.MeasureText(text),left=align==SKTextAlign.Center?x-width/2:x;
        return new(left-4*density,y-font.Size,left+width+4*density,y+5*density);
    }
    private bool LabelFits(SKRect box)=>box.Left>=0&&box.Top>=0&&box.Right<=Width&&box.Bottom<=Height&&!occupiedLabels.Any(b=>b.IntersectsWith(box));
    private bool DrawCornerLabel(SKCanvas c,string text,Vec2 point,SKFont font,SKPaint paint)
    {
        float width=font.MeasureText(text);
        for(int position=0;position<4;position++)
        {
            float x=(float)point.X+(position%2==0?8*density:-width-8*density);
            float y=(float)point.Y+(position<2?-8*density:font.Size+8*density);
            if(!LabelFits(LabelBounds(text,x,y,font,SKTextAlign.Left))) continue;
            LabelOnCanvas(c,text,x,y,font,paint,SKTextAlign.Left); return true;
        }
        return false;
    }
    private void DrawMeasurement(SKCanvas c)
    {
        if(MeasurePoints.Count==0) return;
        using var paint=new SKPaint { Color=Highlight,StrokeWidth=2*density,IsAntialias=true,Style=SKPaintStyle.Stroke };
        using var path=new SKPath(); var start=Camera.ToScreen(MeasurePoints[0]); path.MoveTo((float)start.X,(float)start.Y);
        for(int i=1;i<MeasurePoints.Count;i++) { var p=Camera.ToScreen(MeasurePoints[i]); path.LineTo((float)p.X,(float)p.Y); }
        c.DrawPath(path,paint);
        if(aiming && Preview is { } preview)
        {
            var a=Camera.ToScreen(MeasurePoints[^1]); var b=Camera.ToScreen(preview.Point);
            using var dash=SKPathEffect.CreateDash([6*density,4*density],0); paint.PathEffect=dash;
            c.DrawLine((float)a.X,(float)a.Y,(float)b.X,(float)b.Y,paint); paint.PathEffect=null;
        }
        using var font=new SKFont(SKTypeface.Default,11*density);
        for(int i=0;i<MeasurePoints.Count;i++)
        {
            var p=Camera.ToScreen(MeasurePoints[i]); c.DrawCircle((float)p.X,(float)p.Y,5*density,paint);
            paint.Style=SKPaintStyle.Fill;
            DrawCornerLabel(c,(i+1).ToString(),p,font,paint);
            paint.Style=SKPaintStyle.Stroke;
        }
    }
    private void LabelOnCanvas(SKCanvas c,string text,float x,float y,SKFont font,SKPaint paint,SKTextAlign align,bool remember=true)
    {
        float width=font.MeasureText(text),left=align==SKTextAlign.Center?x-width/2:x;
        using var back=new SKPaint { Color=Dark?new(24,29,34,235):new(245,243,239,240),IsAntialias=true };
        c.DrawRoundRect(left-4*density,y-font.Size, width+8*density,font.Size+5*density,3*density,3*density,back);
        c.DrawText(text,x,y,align,font,paint);
        if(remember) occupiedLabels.Add(LabelBounds(text,x,y,font,align));
    }
    private static void Marker(SKCanvas c,float x,float y,SnapKind kind,float size,SKPaint p)
    {
        switch(kind)
        {
            case SnapKind.Endpoint: c.DrawRect(x-size,y-size,2*size,2*size,p); break;
            case SnapKind.Midpoint: using(var t=new SKPath()) { t.MoveTo(x,y-size); t.LineTo(x+size,y+size); t.LineTo(x-size,y+size); t.Close(); c.DrawPath(t,p); } break;
            case SnapKind.Center: c.DrawCircle(x,y,size,p); break;
            case SnapKind.Perpendicular: c.DrawLine(x-size,y-size,x-size,y+size,p); c.DrawLine(x-size,y+size,x+size,y+size,p); c.DrawRect(x-size,y,size,size,p); break;
            case SnapKind.Intersection: c.DrawLine(x-size,y-size,x+size,y+size,p); c.DrawLine(x-size,y+size,x+size,y-size,p); break;
            case SnapKind.Nearest: using(var d=new SKPath()) { d.MoveTo(x,y-size); d.LineTo(x+size,y); d.LineTo(x,y+size); d.LineTo(x-size,y); d.Close(); c.DrawPath(d,p); } break;
            default: c.DrawLine(x-size,y,x+size,y,p); c.DrawLine(x,y-size,x,y+size,p); break;
        }
    }
    public override bool OnTouchEvent(MotionEvent? e)
    {
        if(e==null) return false;
        var point=new Vec2(e.GetX(),e.GetY());
        switch(e.ActionMasked)
        {
            case MotionEventActions.Down:
                Parent?.RequestDisallowInterceptTouchEvent(true); last=down=point; moved=false; wasMulti=false; previousSpan=0;
                if(PointMode) { aiming=true; Aim(point); Invalidate(); } return true;
            case MotionEventActions.PointerDown: wasMulti=true; previousSpan=0; aiming=false; Preview=null; return true;
            case MotionEventActions.Move:
                if(e.PointerCount>=2)
                {
                    var second=new Vec2(e.GetX(1),e.GetY(1)); float span=(float)Vec2.Distance(point,second); var focus=(point+second)/2;
                    if(previousSpan>0) { Camera.Pan(focus.X-last.X,focus.Y-last.Y); Camera.Zoom(span/previousSpan,focus); }
                    previousSpan=span; last=focus; moved=gesturing=true;
                }
                else if(!wasMulti) { if(PointMode) Aim(point); else { Camera.Pan(point.X-last.X,point.Y-last.Y); last=point; if(Vec2.Distance(point,down)>6) moved=true; gesturing=moved; } }
                Invalidate(); return true;
            case MotionEventActions.PointerUp: previousSpan=0; return true;
            case MotionEventActions.Up:
                if(PointMode&&!wasMulti) { Aim(point); if(Preview is { } snap) PointPlaced?.Invoke(snap.Point,snap.Kind); }
                else if(AreaPickMode&&!moved&&!wasMulti) { AreaTapped?.Invoke(Camera.ToWorld(point)); PerformClick(); }
                else if(!moved&&!wasMulti) { if(e.EventTime-lastTap<300) { Fit(); lastTap=0; } else lastTap=e.EventTime; PerformClick(); }
                aiming=gesturing=false; Parent?.RequestDisallowInterceptTouchEvent(false); Invalidate(); return true;
            case MotionEventActions.Cancel: aiming=gesturing=false; Preview=null; Parent?.RequestDisallowInterceptTouchEvent(false); Invalidate(); return true;
        }
        return true;
    }
    public override bool PerformClick() { base.PerformClick(); return true; }
    public void InvalidateDrawing() { revision++; Invalidate(); }
    protected override void Dispose(bool disposing)
    {
        if(disposing&&!disposed)
        {
            disposed=true; worker.Dispose(); imageCanvas.SetImage(null); areaTextCache.Clear();
            areaValueFont.Dispose();areaUnitFont.Dispose();areaTypeface.Dispose();areaTextPaint.Dispose();areaTextBack.Dispose();
            fullBitmap?.Dispose(); coarseBitmap?.Dispose(); loupe?.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class RasterImageView(Context context) : View(context)
    {
        private global::Android.Graphics.Bitmap? bitmap;
        private readonly global::Android.Graphics.Paint imagePaint=new() { FilterBitmap=true };
        public bool SetImage(global::Android.Graphics.Bitmap? image) { if(bitmap==image) return false; bitmap=image; Invalidate(); return true; }
        protected override void OnDraw(global::Android.Graphics.Canvas canvas)
        {
            base.OnDraw(canvas);
            if(bitmap==null) return;
            canvas.DrawBitmap(bitmap,0,0,imagePaint);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing) imagePaint.Dispose();
            base.Dispose(disposing);
        }
    }
}
