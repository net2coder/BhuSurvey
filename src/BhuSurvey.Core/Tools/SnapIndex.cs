using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Core.Tools;

[Flags] public enum SnapKind { None=0,Endpoint=1,Midpoint=2,Center=4,Intersection=8,Nearest=16,Perpendicular=32,All=63 }
public readonly record struct SnapAnchor(Vec2 Point,SnapKind Kind);
public readonly record struct SnapResult(Vec2 Point,SnapKind Kind,double PixelDistance);

/// <summary>All semantic points are indexed once. Intersections are cached within a build budget;
/// highly intersecting files use a bounded local exact intersection search at pointer time.</summary>
public sealed class SnapIndex
{
    private readonly DrawingScene scene;
    private readonly Entry[] points;
    private readonly Edge[] edges;
    private readonly SpatialIndex pointIndex,edgeIndex;
    private readonly List<int> foundPoints=[],foundEdges=[];
    private readonly record struct Entry(Vec2 Point,SnapKind Kind,int Owner,int Other=-1);
    private readonly record struct Edge(Segment Segment,int Owner,Conic? Curve=null,bool Nearest=true)
    {
        public Box Bounds=>Curve?.Bounds??Segment.Bounds;
    }
    public bool HasDeferredIntersections { get; }
    public int PointCount => points.Length;
    public SnapIndex(DrawingScene scene,CancellationToken token=default)
    {
        this.scene=scene; var entries=new List<Entry>(); var segments=new List<Edge>();
        for(int i=0;i<scene.Primitives.Length;i++)
        {
            if((i&2047)==0) token.ThrowIfCancellationRequested();
            var p=scene.Primitives[i];
            if(!p.SnapEnabled)continue;
            foreach(var anchor in p.Anchors) entries.Add(new(anchor.Point,anchor.Kind,i));
            if(p.Kind!=PrimitiveKind.Path) continue;
            if(p.Curve is { } curve) { segments.Add(new(new(curve.At(curve.Start),curve.At(curve.Start+curve.Sweep),p.Layer),i,curve,false)); continue; }
            // Display tessellation is not authoritative curve geometry. Its chord
            // intersections must never become measurement snap coordinates.
            if(!p.Linear) continue;
            for(int j=1;j<p.Points.Length;j++) segments.Add(new(new(p.Points[j-1],p.Points[j],p.Layer),i,null,p.Linear));
            if(p.Closed) segments.Add(new(new(p.Points[^1],p.Points[0],p.Layer),i,null,p.Linear));
        }
        edges=segments.ToArray(); var edgeBounds=edges.Select(e=>e.Bounds).ToArray(); edgeIndex=new(edgeBounds);
        var nearby=new List<int>(); var intersections=new List<Vec2>(); long comparisons=0;
        for(int i=0;i<edges.Length;i++)
        {
            if((i&511)==0) token.ThrowIfCancellationRequested();
            edgeIndex.Query(edgeBounds[i],nearby);
            foreach(int j in nearby)
            {
                if(j<=i) continue;
                comparisons+=edges[i].Curve!=null&&edges[j].Curve!=null?128:1;
                if(comparisons>2_000_000 || entries.Count>2_000_000) { HasDeferredIntersections=true; break; }
                Intersect(edges[i],edges[j],intersections);
                foreach(var point in intersections) entries.Add(new(point,SnapKind.Intersection,edges[i].Owner,edges[j].Owner));
            }
            if(HasDeferredIntersections) break;
        }
        points=entries.ToArray(); pointIndex=new(points.Select(p=>Box.Around(p.Point,0)).ToArray());
    }
    private static void Intersect(Edge a,Edge b,List<Vec2> result)
    {
        result.Clear();
        if(a.Owner==b.Owner && (a.Segment.A==b.Segment.B||a.Segment.B==b.Segment.A)) return;
        if(a.Curve is { } curve)
        {
            if(b.Curve is { } other) curve.Intersect(other,result); else curve.Intersect(b.Segment,result);
        }
        else if(b.Curve is { } other) other.Intersect(a.Segment,result);
        else if(a.Segment.TryIntersect(b.Segment,out var point)) result.Add(point);
    }
    private bool Visible(int owner) => owner<0 || scene.IsVisible(scene.Primitives[owner]);
    public SnapResult Find(Vec2 world,double pixelsPerUnit,SnapKind enabled,double radiusPixels=20,Vec2? reference=null)
    {
        if(enabled==SnapKind.None||!world.IsFinite||!double.IsFinite(pixelsPerUnit)||pixelsPerUnit<=0||!double.IsFinite(radiusPixels)||radiusPixels<=0) return new(world,SnapKind.None,0);
        double radius=radiusPixels/pixelsPerUnit; var box=Box.Around(world,radius);
        pointIndex.Query(box,foundPoints); SnapResult best=new(world,SnapKind.None,double.PositiveInfinity);
        void Consider(Vec2 p,SnapKind kind)
        {
            double distance=Vec2.Distance(world,p)*pixelsPerUnit;
            // Semantic points win near ties; nearest is only a fallback if no semantic target is in range.
            if(distance<=radiusPixels && (distance<best.PixelDistance-.5 || Math.Abs(distance-best.PixelDistance)<=.5 && (int)kind<(int)best.Kind)) best=new(p,kind,distance);
        }
        foreach(int id in foundPoints) { var p=points[id]; if((enabled&p.Kind)!=0 && Visible(p.Owner)&&Visible(p.Other)) Consider(p.Point,p.Kind); }
        if((enabled&(SnapKind.Nearest|SnapKind.Intersection|SnapKind.Perpendicular))!=0)
        {
            edgeIndex.Query(box,foundEdges);
            if(HasDeferredIntersections && (enabled&SnapKind.Intersection)!=0)
            {
                var local=foundEdges.Where(i=>Visible(edges[i].Owner)).OrderBy(i=>Vec2.Distance(edges[i].Curve is { } c?c.Center:edges[i].Segment.Nearest(world),world)).Take(96).ToArray();
                var intersections=new List<Vec2>();
                for(int i=0;i<local.Length;i++) for(int j=i+1;j<local.Length;j++) { Intersect(edges[local[i]],edges[local[j]],intersections); foreach(var p in intersections) Consider(p,SnapKind.Intersection); }
            }
            if(reference is {} origin && (enabled&SnapKind.Perpendicular)!=0)
                foreach(int id in foundEdges)
                {
                    var edge=edges[id]; if(!edge.Nearest||!Visible(edge.Owner)) continue;
                    var delta=edge.Segment.B-edge.Segment.A; double squared=delta.LengthSquared; if(squared<=1e-24) continue;
                    double t=(origin-edge.Segment.A).Dot(delta)/squared;
                    if(t>=0&&t<=1) { var foot=edge.Segment.A+delta*t; if(Vec2.Distance(foot,origin)>1e-10) Consider(foot,SnapKind.Perpendicular); }
                }
            if(best.Kind==SnapKind.None && (enabled&SnapKind.Nearest)!=0)
                foreach(int id in foundEdges) if(edges[id].Nearest&&Visible(edges[id].Owner)) Consider(edges[id].Segment.Nearest(world),SnapKind.Nearest);
        }
        return best.Kind==SnapKind.None ? new(world,SnapKind.None,0) : best;
    }
}
