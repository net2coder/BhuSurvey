using System.Text.RegularExpressions;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;

namespace BhuSurvey.Rendering;

/// <summary>Viewer-only text sizing. Source text, search bounds and CAD geometry stay immutable.</summary>
public sealed class PlotTextLayout
{
    private static readonly Regex Number=new(@"^\p{Nd}{1,8}(?:\s*[/\-]\s*\p{Nd}{1,8})*[A-Za-z]?$",RegexOptions.Compiled|RegexOptions.CultureInvariant);
    private readonly Primitive[] texts;
    private readonly Box[] bounds;
    private readonly double[] inkHeights;
    private readonly bool[] numbers;
    private readonly double[] clearance;
    private readonly SpatialIndex index;
    public static bool IsPlotNumber(string value)=>value.Length<=32&&Number.IsMatch(value.Trim());
    internal PlotTextLayout(DrawingScene scene,Primitive[] texts,Box[] bounds,double[] inkHeights)
    {
        this.texts=texts; this.bounds=bounds;this.inkHeights=inkHeights; index=new(bounds);
        numbers=new bool[texts.Length]; clearance=new double[texts.Length];
        var nearby=new List<int>();
        for(int i=0;i<texts.Length;i++)
        {
            var p=texts[i];
            string value=p.TextData is {Runs.Length:>0} data?string.Concat(data.Runs.Select(r=>r.Value)):p.Text;
            numbers[i]=!scene.PreservePaintOrder&&IsPlotNumber(value)&&
                (p.TextData==null||p.TextData.EntityType is "" or "TEXT" or "MTEXT" or "ATTRIB" or "ATTDEF");
            clearance[i]=double.PositiveInfinity;
            if(!numbers[i]||bounds[i].IsEmpty) continue;
            // This clearance is only a visual guard, never a plot/measurement result.
            // Include hidden geometry too so layer changes cannot invalidate the guard.
            double radius=Math.Min(Math.Max(bounds[i].Width,bounds[i].Height),Math.Max(scene.Bounds.Width,scene.Bounds.Height)/64);
            scene.Index.Query(Box.Around(bounds[i].Center,radius),nearby);
            int work=0;
            foreach(int id in nearby)
            {
                var path=scene.Primitives[id];
                if(path.Kind!=PrimitiveKind.Path||path.Filled) continue;
                for(int j=1;j<path.Points.Length;j++)
                {
                    var segment=new Segment(path.Points[j-1],path.Points[j],path.Layer);
                    clearance[i]=Math.Min(clearance[i],Vec2.Distance(segment.Nearest(bounds[i].Center),bounds[i].Center));
                    if(++work>=2048) break;
                }
                if(path.Closed&&path.Points.Length>2)
                {
                    var segment=new Segment(path.Points[^1],path.Points[0],path.Layer);
                    clearance[i]=Math.Min(clearance[i],Vec2.Distance(segment.Nearest(bounds[i].Center),bounds[i].Center));
                }
                if(work>=2048) break;
            }
        }
    }
    public bool IsNumber(int id)=>numbers[id];
    public Vec2 Center(int id)=>bounds[id].Center;
    public double Scale(int id,double pixelsPerUnit,double density)
    {
        if(!numbers[id]) return 1;
        double nominal=inkHeights[id]*pixelsPerUnit;
        if(!double.IsFinite(nominal)||nominal<=0) return 0;
        // Decide legibility before decorative shrinking. Otherwise readable small
        // source labels disappear merely because the compact style reduces them.
        double minimum=6*density;
        if(nominal<minimum) return 0;
        double factor=Math.Min(.7,10.5*density/nominal);
        double diagonal=double.Hypot(bounds[id].Width,bounds[id].Height)*pixelsPerUnit/2;
        if(diagonal>0) factor=Math.Min(factor,Math.Max(0,clearance[id]*pixelsPerUnit-2*density)/diagonal);
        // Edge clearance is a sizing preference, not evidence that text is invalid.
        // A nearby line (including one crossing the original text) must not erase
        // an identifier. Keep it readable without enlarging the source glyphs;
        // genuine text/text overlaps still use the renderer's collision grid.
        return Math.Max(factor,minimum/nominal);
    }
    public Box WorldBox(int id,double pixelsPerUnit,double density)
    {
        double scale=Scale(id,pixelsPerUnit,density);
        if(scale<=0) return Box.Empty;
        var b=bounds[id]; var c=b.Center;
        return new(c.X-b.Width*scale/2,c.Y-b.Height*scale/2,c.X+b.Width*scale/2,c.Y+b.Height*scale/2);
    }
    public void Obstacles(Box area,double pixelsPerUnit,double density,List<int> scratch,List<Box> result,DrawingScene scene)
    {
        result.Clear(); index.Query(area,scratch);
        foreach(int id in scratch)
        {
            if(!scene.IsVisible(texts[id])) continue;
            var box=WorldBox(id,pixelsPerUnit,density);
            if(!box.IsEmpty) result.Add(box.Expand(3*density/pixelsPerUnit));
        }
    }
}

/// <summary>Bounded screen-space broad phase; reused between frames on the render worker.</summary>
internal sealed class TextCollisionGrid
{
    private readonly Dictionary<(int,int),List<Box>> cells=[];
    private readonly Stack<List<Box>> spare=[];
    private double size;
    public void Clear(double density)
    { foreach(var list in cells.Values){list.Clear();spare.Push(list);} cells.Clear();size=64*density; }
    public bool Add(Box box,bool rejectCollision)
    {
        if(box.IsEmpty) return false;
        int x0=(int)Math.Floor(box.Left/size),x1=(int)Math.Floor(box.Right/size);
        int y0=(int)Math.Floor(box.Bottom/size),y1=(int)Math.Floor(box.Top/size);
        // Large non-plot annotations remain source-faithful, without filling a huge grid.
        if((long)(x1-x0+1)*(y1-y0+1)>256) return !rejectCollision;
        if(rejectCollision)
            for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
                if(cells.TryGetValue((x,y),out var items)) foreach(var item in items) if(item.Intersects(box)) return false;
        for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
        {
            if(!cells.TryGetValue((x,y),out var list)) cells[(x,y)]=list=spare.Count>0?spare.Pop():[];
            list.Add(box);
        }
        return true;
    }
}
