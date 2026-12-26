using System.Diagnostics;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using SkiaSharp;

namespace BhuSurvey.Rendering;

/// <summary>Spatially grouped immutable Skia paths. Work scales with visible batches, not entity count.</summary>
public sealed class SceneRenderer : IDisposable
{
    public DrawingScene Scene { get; }
    public DrawingTextSearch TextSearch { get; }
    public PlotTextLayout PlotLabels { get; }
    public float ViewerTextDensity { get; set; }
    private readonly TextCollisionGrid textCollisions=new();
    private readonly record struct BatchKey(int X,int Y,int Layer,uint Color,double Weight,bool Filled,string Ancestors);
    private sealed class Batch : IDisposable
    {
        public required Primitive Style;
        public required Vec2 Origin;
        public required Box Bounds;
        public required int Count;
        public int Order;
        public SKPath Full { get; }=new();
        public void Dispose() => Full.Dispose();
    }
    private readonly Batch[] batches;
    private readonly SpatialIndex batchIndex;
    private readonly Primitive[] texts;
    private readonly TextLayout[] textLayouts;
    private readonly DrawingFonts fonts;
    private readonly List<Primitive> rasters=[];
    private readonly Dictionary<(string Path,int Size),(SKBitmap Bitmap,long Used)> rasterCache=[];
    private long rasterClock;
    private long rasterBytes;
    public IReadOnlyCollection<FontResolution> FontResolutions => fonts.Resolutions;
    public int VisibleMissingFontCount => FontResolutions.Count(r=>r.Missing&&
        (!Scene.PreservePaintOrder||texts.Any(p=>Scene.IsVisible(p)&&p.TextData is { } data&&(data.Font==r.Reference||data.Runs.Any(run=>run.Font==r.Reference)))));
    public Box VisibleBounds() { var b=Box.Empty; foreach(var batch in batches) if(Scene.IsVisible(batch.Style)) b=b.Union(batch.Bounds); foreach(var p in rasters) if(Scene.IsVisible(p)) b=b.Union(p.Bounds); for(int i=0;i<texts.Length;i++) if(Scene.IsVisible(texts[i])) b=b.Union(textLayouts[i].WorldBounds); return b; }
    private readonly SpatialIndex textIndex;
    private readonly List<int> visibleBatches=[],visibleTexts=[];
    private readonly List<int> rasterOrders=[];
    private readonly List<int> textOrders=[];
    private readonly List<(int Order,int Kind,int Id)> visiblePaint=[];
    private readonly SKPaint stroke=new() { IsAntialias=true,Style=SKPaintStyle.Stroke,StrokeCap=SKStrokeCap.Round,StrokeJoin=SKStrokeJoin.Round };
    private readonly SKPaint fill=new() { IsAntialias=true,Style=SKPaintStyle.Fill };
    public bool Dark { get; set; }=true;
    public float Thickness { get; set; }=1;
    public int LastVisible { get; private set; }
    public double LastDrawMilliseconds { get; private set; }
    public int BatchCount => batches.Length;

    public SceneRenderer(DrawingScene scene,IEnumerable<LocalFontFile>? fontFiles=null)
    {
        Scene=scene;
        double tileSize=Math.Max(scene.Bounds.Width,scene.Bounds.Height)/16; if(tileSize<=0) tileSize=1;
        var groups=new Dictionary<BatchKey,(int Order,List<Primitive> Items)>();
        int fillId=0,span=0,order=0;Primitive? previous=null;
        foreach(var p in scene.Primitives)
        {
            if(scene.PreservePaintOrder)
            {
                if(previous==null||p.Kind!=PrimitiveKind.Path||previous.Kind!=PrimitiveKind.Path||p.Color!=previous.Color||p.Layer!=previous.Layer||p.Filled!=previous.Filled||p.LineweightMm!=previous.LineweightMm||(p.Color>>24)!=255)span++;
                previous=p;
                if(p.Kind==PrimitiveKind.Text) textOrders.Add(order);
                else if(p.Kind==PrimitiveKind.Raster&&p.RasterPath!=null) rasterOrders.Add(order);
            }
            int currentOrder=order++;
            if(p.Kind==PrimitiveKind.Raster&&p.RasterPath!=null)
            {
                rasters.Add(p);
            }
            if(p.Kind!=PrimitiveKind.Path) continue;
            var key=new BatchKey((int)Math.Floor((p.Bounds.Center.X-scene.Bounds.Left)/tileSize),(int)Math.Floor((p.Bounds.Center.Y-scene.Bounds.Bottom)/tileSize),p.Layer,p.Color,p.LineweightMm,p.Filled,string.Join(',',p.AncestorLayers)+(scene.PreservePaintOrder?$"/span{span}":p.Filled?$"/fill{fillId++}":""));
            if(!groups.TryGetValue(key,out var group)) groups[key]=group=(currentOrder,[]);
            group.Items.Add(p);
        }
        batches=groups.Values.Select(group=>
        {
            var bounds=Box.Empty; foreach(var p in group.Items) bounds=bounds.Union(p.Bounds);
            var batch=new Batch { Style=group.Items[0],Bounds=bounds,Origin=bounds.Center,Count=group.Items.Count,Order=group.Order };
            for(int i=0;i<group.Items.Count;i++)
            {
                Append(batch.Full,group.Items[i],batch.Origin);
            }
            if(scene.PreservePaintOrder&&batch.Style.Filled)batch.Full.FillType=SKPathFillType.Winding;
            return batch;
        }).ToArray();
        batchIndex=new(batches.Select(b=>b.Bounds).ToArray());
        fonts=new DrawingFonts(fontFiles);
        foreach(var style in scene.TextStyles) fonts.Resolve(style.Font);
        foreach(var style in scene.AnnotationStyles) fonts.Resolve(style.Font);
        texts=scene.Primitives.Where(p=>p.Kind==PrimitiveKind.Text).ToArray(); textLayouts=texts.Select(p=>new TextLayout(p,fonts)).ToArray(); textIndex=new(textLayouts.Select(p=>p.WorldBounds).ToArray());
        int textId=0; TextSearch=new(texts,_=>textLayouts[textId++].WorldBounds);
        PlotLabels=new(scene,texts,textLayouts.Select(t=>t.WorldBounds).ToArray(),textLayouts.Select(t=>t.InkHeight).ToArray());
    }
    private static void Append(SKPath path,Primitive p,Vec2 origin)
    {
        if(p.Contours.Length>0)
        {
            path.FillType=SKPathFillType.EvenOdd;
            foreach(var contour in p.Contours) { var q=contour[0]-origin; path.MoveTo((float)q.X,(float)q.Y); foreach(var v in contour.Skip(1)) {q=v-origin;path.LineTo((float)q.X,(float)q.Y);} path.Close(); }
            return;
        }
        if(p.CubicControls is {Length:4} controls)
        {
            var start=controls[0]-origin; var b=controls[1]-origin; var c=controls[2]-origin; var d=controls[3]-origin;
            path.MoveTo((float)start.X,(float)start.Y); path.CubicTo((float)b.X,(float)b.Y,(float)c.X,(float)c.Y,(float)d.X,(float)d.Y);
            if(p.Closed) path.Close(); return;
        }
        if(p.Curve is { } curve)
        {
            // Rational quadratic segments represent affine ellipses directly. Keep
            // the calculation local before converting to Skia's float coordinates.
            var center=curve.Center-origin;
            Vec2 At(double angle)=>center+curve.AxisX*Math.Cos(angle)+curve.AxisY*Math.Sin(angle);
            int count=Math.Max(1,(int)Math.Ceiling(Math.Abs(curve.Sweep)/(Math.PI/2)));
            double step=curve.Sweep/count,weight=Math.Cos(step/2);
            var first=At(curve.Start); path.MoveTo((float)first.X,(float)first.Y);
            for(int i=0;i<count;i++)
            {
                double start=curve.Start+i*step,end=start+step,mid=start+step/2;
                var control=center+(curve.AxisX*Math.Cos(mid)+curve.AxisY*Math.Sin(mid))/weight;
                var finish=At(end);
                path.ConicTo((float)control.X,(float)control.Y,(float)finish.X,(float)finish.Y,(float)weight);
            }
            if(p.Closed) path.Close(); return;
        }
        if(p.Points.Length==0) return;
        var a=p.Points[0]-origin; path.MoveTo((float)a.X,(float)a.Y);
        for(int i=1;i<p.Points.Length-1;i++) { a=p.Points[i]-origin; path.LineTo((float)a.X,(float)a.Y); }
        a=p.Points[^1]-origin; path.LineTo((float)a.X,(float)a.Y); if(p.Closed) path.Close();
    }
    private SKColor Color(uint raw)
    {
        var c=new SKColor(raw);
        if(Scene.PreservePaintOrder)
        {
            // PDF paper/knockout fills must stay white on a light canvas.
            // In dark mode invert neutral ink and paper together, retaining alpha.
            if(Dark&&Math.Abs(c.Red-c.Green)<8&&Math.Abs(c.Red-c.Blue)<8)return new((byte)(255-c.Red),(byte)(255-c.Green),(byte)(255-c.Blue),c.Alpha);
            return c;
        }
        if(Dark && c.Red<40 && c.Green<40 && c.Blue<40) return CanvasColors.DarkNeutralInk;
        if(!Dark && c.Red>220 && c.Green>220 && c.Blue>220) return new(34,48,48);
        return c;
    }
    public void Draw(SKCanvas canvas,Viewport camera,bool gesturing=false,bool clear=true)
    {
        long start=Stopwatch.GetTimestamp();
        if(clear) canvas.Clear(CanvasColors.Background(Dark));
        var view=camera.WorldBounds.Expand(4/camera.PixelsPerUnit); batchIndex.Query(view,visibleBatches); LastVisible=0;
        if(Scene.PreservePaintOrder)
        {
            DrawOrdered(canvas,camera,view);
            LastDrawMilliseconds=Stopwatch.GetElapsedTime(start).TotalMilliseconds;return;
        }
        foreach(var p in rasters)
        {
            if(!Scene.IsVisible(p)||!view.Intersects(p.Bounds)) continue;
            DrawRaster(canvas,camera,p);
        }
        foreach(int id in visibleBatches)
        {
            var batch=batches[id]; var p=batch.Style; if(!Scene.IsVisible(p)) continue;
            DrawBatch(canvas,camera,batch);
        }
        // Navigation caches contain the same geometry and text as stationary frames.
        textIndex.Query(view,visibleTexts);
        if(ViewerTextDensity>0)
        {
            textCollisions.Clear(ViewerTextDensity);
            // Stable source order and the same density in navigation caches avoid label flicker.
            visibleTexts.Sort();
            foreach(int id in visibleTexts) if(Scene.IsVisible(texts[id])&&!PlotLabels.IsNumber(id)) DrawText(canvas,camera,id);
            foreach(int id in visibleTexts) if(Scene.IsVisible(texts[id])&&PlotLabels.IsNumber(id)) DrawText(canvas,camera,id);
        }
        else foreach(int id in visibleTexts) if(Scene.IsVisible(texts[id])) DrawText(canvas,camera,id);
        LastDrawMilliseconds=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    private void DrawOrdered(SKCanvas canvas,Viewport camera,Box view)
    {
        visiblePaint.Clear();
        foreach(int id in visibleBatches)visiblePaint.Add((batches[id].Order,0,id));
        for(int i=0;i<rasters.Count;i++)if(view.Intersects(rasters[i].Bounds))visiblePaint.Add((rasterOrders[i],1,i));
        textIndex.Query(view,visibleTexts);
        foreach(int id in visibleTexts)visiblePaint.Add((textOrders[id],2,id));
        visiblePaint.Sort((a,b)=>a.Order.CompareTo(b.Order));
        foreach(var item in visiblePaint)
        {
            var p=item.Kind==0?batches[item.Id].Style:item.Kind==1?rasters[item.Id]:texts[item.Id];
            if(!Scene.IsVisible(p))continue;
            if(item.Kind==0) DrawBatch(canvas,camera,batches[item.Id]);
            else if(item.Kind==1) DrawRaster(canvas,camera,p);
            else DrawText(canvas,camera,item.Id);
        }
    }
    private void DrawBatch(SKCanvas canvas,Viewport camera,Batch batch)
    {
        var p=batch.Style; LastVisible+=batch.Count;
        canvas.Save(); var at=camera.ToScreen(batch.Origin); canvas.Translate((float)at.X,(float)at.Y); canvas.Scale((float)camera.PixelsPerUnit,-(float)camera.PixelsPerUnit);
        stroke.Color=fill.Color=Color(p.Color);
        stroke.StrokeWidth=(float)(Math.Clamp(p.LineweightMm*3.78,Scene.PreservePaintOrder?.5:.7,8)*Thickness/camera.PixelsPerUnit);
        canvas.DrawPath(batch.Full,p.Filled?fill:stroke); canvas.Restore();
    }
    private void DrawRaster(SKCanvas canvas,Viewport camera,Primitive p)
    {
        var bitmap=Raster(p,camera); if(bitmap==null) return;
        var top=camera.ToScreen(p.Points[3]); var u=(camera.ToScreen(p.Points[2])-top)/bitmap.Width; var v=(camera.ToScreen(p.Points[0])-top)/bitmap.Height;
        var matrix=new SKMatrix((float)u.X,(float)v.X,(float)top.X,(float)u.Y,(float)v.Y,(float)top.Y,0,0,1);
        canvas.Save(); canvas.Concat(in matrix); canvas.DrawBitmap(bitmap,0,0); canvas.Restore(); LastVisible++;
    }
    private void DrawText(SKCanvas canvas,Viewport camera,int id)
    {
        var p=texts[id]; fill.Color=Color(p.Color); var point=camera.ToScreen(p.Points[0]); double scale=camera.PixelsPerUnit/100;
        if(ViewerTextDensity>0&&!Scene.PreservePaintOrder)
        {
            double factor=PlotLabels.Scale(id,camera.PixelsPerUnit,ViewerTextDensity);
            if(factor<=0) return;
            var box=PlotLabels.WorldBox(id,camera.PixelsPerUnit,ViewerTextDensity);
            var a=camera.ToScreen(new(box.Left,box.Top));var b=camera.ToScreen(new(box.Right,box.Bottom));
            var screen=new Box(a.X,a.Y,b.X,b.Y).Expand(2*ViewerTextDensity);
            if(!screen.Intersects(new(0,0,camera.Width,camera.Height))) return;
            screen=new(Math.Max(0,screen.Left),Math.Max(0,screen.Bottom),Math.Min(camera.Width,screen.Right),Math.Min(camera.Height,screen.Top));
            if(!textCollisions.Add(screen,PlotLabels.IsNumber(id))) return;
            var center=camera.ToScreen(PlotLabels.Center(id));
            point=center+(point-center)*factor;scale*=factor;
        }
        canvas.Save(); var matrix=new SKMatrix((float)(p.TextX.X*scale),(float)(-p.TextY.X*scale),(float)point.X,(float)(-p.TextX.Y*scale),(float)(p.TextY.Y*scale),(float)point.Y,0,0,1);
        canvas.Concat(in matrix); textLayouts[id].Draw(canvas,fill,Color); canvas.Restore(); LastVisible++;
    }
    private SKBitmap? Raster(Primitive p,Viewport camera)
    {
        int size=256;double pixels=Math.Max(p.Bounds.Width,p.Bounds.Height)*camera.PixelsPerUnit;
        while(size<pixels&&size<4096)size*=2;
        var key=(p.RasterPath!,size);
        if(rasterCache.TryGetValue(key,out var cached)){rasterCache[key]=(cached.Bitmap,++rasterClock);return cached.Bitmap;}
        using var codec=SKCodec.Create(key.Item1);if(codec==null)return null;
        var dimensions=codec.GetScaledDimensions(Math.Min(1,size/(float)Math.Max(codec.Info.Width,codec.Info.Height)));
        // PNG codecs may only decode at full resolution. Decode on the render worker,
        // resize immediately, and keep an LRU cache bounded independently of page count.
        using var decoded=SKBitmap.Decode(codec,new SKImageInfo(dimensions.Width,dimensions.Height));if(decoded==null)return null;
        int width=decoded.Width,height=decoded.Height;
        if(Math.Max(width,height)>size){double ratio=size/(double)Math.Max(width,height);width=Math.Max(1,(int)(width*ratio));height=Math.Max(1,(int)(height*ratio));}
        var bitmap=decoded.Resize(new SKImageInfo(width,height),new SKSamplingOptions(SKFilterMode.Linear))??decoded.Copy();
        long bytes=(long)bitmap.RowBytes*bitmap.Height;
        while(rasterBytes+bytes>96L*1024*1024&&rasterCache.Count>0){var oldest=rasterCache.MinBy(e=>e.Value.Used);rasterBytes-=(long)oldest.Value.Bitmap.RowBytes*oldest.Value.Bitmap.Height;oldest.Value.Bitmap.Dispose();rasterCache.Remove(oldest.Key);}
        rasterCache[key]=(bitmap,++rasterClock);rasterBytes+=bytes;return bitmap;
    }
    public void Dispose() { foreach(var cached in rasterCache.Values) cached.Bitmap.Dispose(); foreach(var batch in batches) batch.Dispose(); foreach(var layout in textLayouts) layout.Dispose(); fonts.Dispose(); stroke.Dispose(); fill.Dispose(); }
}
