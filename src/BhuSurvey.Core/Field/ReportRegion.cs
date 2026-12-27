using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using NetTopologySuite.Geometries;

namespace BhuSurvey.Core.Field;

/// <summary>Validated, immutable report snapshot. All numeric measurements use analytic CAD edges.</summary>
public sealed class ReportRegion
{
    public AreaBoundary Boundary { get; }
    public BoundaryEdge[][] Rings { get; }
    public double Area { get; }
    public double Perimeter { get; }
    public double Tolerance { get; }
    public Box Bounds { get; }
    public bool Curved => Rings.Any(r=>r.Any(e=>e.Curve!=null));
    public ReportRegion(AreaBoundary boundary, CancellationToken token=default)
    {
        if(boundary.HasCurves && boundary.ExactRings==null)
            throw new ArgumentException("This saved curved boundary lacks analytic edges. Reselect the original plot; an approximate report cannot be generated.");
        Rings=boundary.ExactRings?.Select(r=>r.ToArray()).ToArray() ?? boundary.Rings.Select(r=>r.Select((p,i)=>new BoundaryEdge(p,r[(i+1)%r.Length])).ToArray()).ToArray();
        if(Rings.Length==0 || Rings.Any(r=>r.Length==0) || Rings.Sum(r=>r.Length)>20000)
            throw new ArgumentException("Select a closed boundary with at most 20,000 analytic sides.");
        Bounds=Rings.SelectMany(r=>r).Aggregate(Box.Empty,(b,e)=>b.Union(e.Bounds));
        double span=Math.Max(Bounds.Width,Bounds.Height), magnitude=new[]{Math.Abs(Bounds.Left),Math.Abs(Bounds.Right),Math.Abs(Bounds.Top),Math.Abs(Bounds.Bottom),1}.Max();
        Tolerance=Math.Max(span*2e-12,16*(Math.BitIncrement(magnitude)-magnitude));
        var total=new CompensatedSum(); var perimeter=new CompensatedSum();
        for(int r=0;r<Rings.Length;r++)
        {
            var ring=Rings[r]; var sum=new CompensatedSum(); var origin=ring[0].A;
            for(int i=0;i<ring.Length;i++)
            {
                token.ThrowIfCancellationRequested(); var edge=ring[i];
                if(!edge.A.IsFinite || !edge.B.IsFinite || Vec2.Distance(edge.B,ring[(i+1)%ring.Length].A)>Tolerance)
                    throw new ArgumentException("The selected boundary is incomplete or contains invalid coordinates.");
                if(edge.Curve is {} c && (!c.Center.IsFinite || !c.AxisX.IsFinite || !c.AxisY.IsFinite || !double.IsFinite(c.Start+c.Sweep) || Math.Abs(c.Sweep)>Math.Tau+1e-12 || Math.Abs(c.AxisX.Cross(c.AxisY))<=Tolerance*Tolerance || Vec2.Distance(edge.A,edge.At(0))>Tolerance || Vec2.Distance(edge.B,edge.At(1))>Tolerance))
                    throw new ArgumentException("The analytic curve does not match its boundary endpoints.");
                double length=edge.Length;
                if(!double.IsFinite(length) || length<=Tolerance) throw new ArgumentException("The boundary contains a zero-length or invalid side.");
                perimeter.Add(length); sum.Add(edge.Integral(origin));
            }
            total.Add(Math.Abs(sum.Value)*(r==0?1:-1));
        }
        Area=total.Value; Perimeter=perimeter.Value;
        if(!double.IsFinite(Area+Perimeter) || Area<=Tolerance*Tolerance || Math.Abs(Area-boundary.SquareDrawingUnits)>Math.Max(Area*1e-9,Tolerance*Perimeter*4))
            throw new ArgumentException("The boundary and its measured area disagree. Reselect the plot before reporting.");
        Boundary=boundary with {Rings=boundary.Rings.Select(r=>r.ToArray()).ToArray(),ExactRings=Rings,Bounds=Bounds};
        if(!Curved && !Polygon(Bounds.Center).IsValid) throw new ArgumentException("The plot crosses itself or has invalid holes.");
        // Curved faces originate in the same certified planar arrangement as automatic area measurement.
        // Revalidate imported/saved curves through that engine rather than a sampled polygon.
        if(Curved)
        {
            var primitives=Rings.SelectMany(r=>r).Select(e=>new Scene.Primitive {Kind=Scene.PrimitiveKind.Path,Points=[e.A,e.B],Curve=e.Curve,Linear=e.Curve==null,Bounds=e.Bounds}).ToArray();
            var scene=new Scene.DrawingScene {Primitives=primitives,Layers=[new("Report",0)],Bounds=Bounds,Index=new(primitives.Select(p=>p.Bounds).ToArray())};
            var anchor=AreaLabelAnchor.Create(Boundary) ?? throw new ArgumentException("No interior point could be verified for this curved plot.");
            var check=new AreaDetector(scene,[true],token).Detect(anchor.Point,token);
            if(check.Boundary==null || Math.Abs(check.Boundary.SquareDrawingUnits-Area)>Math.Max(Area*1e-9,Tolerance*Perimeter*4))
                throw new ArgumentException("The curved boundary topology could not be verified.");
        }
    }
    private Polygon Polygon(Vec2 origin)
    {
        LinearRing Ring(BoundaryEdge[] edges) => new(edges.Select(e=>new Coordinate(e.A.X-origin.X,e.A.Y-origin.Y)).Append(new(edges[0].A.X-origin.X,edges[0].A.Y-origin.Y)).ToArray());
        return new(Ring(Rings[0]),Rings.Skip(1).Select(Ring).ToArray());
    }
    private static double Parameter(BoundaryEdge edge, Vec2 p)
    {
        if(edge.Curve is not {} c) return (p-edge.A).Dot(edge.B-edge.A)/(edge.B-edge.A).LengthSquared;
        var v=p-c.Center; double determinant=c.AxisX.Cross(c.AxisY);
        double angle=Math.Atan2(c.AxisX.Cross(v)/determinant,v.Cross(c.AxisY)/determinant);
        double delta=c.Sweep>=0?angle-c.Start:c.Start-angle; delta=(delta%Math.Tau+Math.Tau)%Math.Tau;
        if(Math.Tau-delta<1e-12)delta=0;
        return delta/Math.Abs(c.Sweep);
    }
    private bool On(BoundaryEdge edge,Vec2 point)
    {
        if(!edge.Bounds.Expand(Tolerance).Intersects(Box.Around(point,0))) return false;
        if(edge.Curve==null)return Vec2.Distance(new Segment(edge.A,edge.B,0).Nearest(point),point)<=Tolerance;
        double t=Parameter(edge,point); return t<=1+1e-12&&Vec2.Distance(edge.At(Math.Clamp(t,0,1)),point)<=Tolerance;
    }
    public bool Contains(Vec2 point, bool includeBoundary=true)
    {
        int crossings=0;
        foreach(var edge in Rings.SelectMany(r=>r))
        {
            if(On(edge,point))return includeBoundary;
            if(edge.Curve is not {} c)
            {
                if((edge.A.Y>point.Y)!=(edge.B.Y>point.Y) && (edge.A.X-point.X)+(point.Y-edge.A.Y)*(edge.B.X-edge.A.X)/(edge.B.Y-edge.A.Y)>0)crossings++;
                continue;
            }
            // Split at quadrant-size parameter intervals to use the detector's half-open crossing rule.
            int count=Math.Max(1,(int)Math.Ceiling(Math.Abs(c.Sweep)/(Math.PI/2)));
            for(int i=0;i<count;i++)
            {
                var arc=c with {Start=c.Start+c.Sweep*i/count,Sweep=c.Sweep/count};
                var slice=new BoundaryEdge(arc.At(arc.Start),arc.At(arc.Start+arc.Sweep),arc);
                double radius=double.Hypot(arc.AxisX.Y,arc.AxisY.Y), value=(point.Y-arc.Center.Y)/radius;
                if(radius==0||value<=-1||value>=1)continue;
                double phi=Math.Atan2(arc.AxisY.Y,arc.AxisX.Y),offset=Math.Acos(value);
                foreach(double angle in new[]{phi+offset,phi-offset})
                {
                    var q=arc.At(angle);double t=Parameter(slice,q),dy=arc.Derivative(angle).Y*arc.Sweep;
                    if(t>1+1e-10||q.X<=point.X||t<1e-10&&dy<=0||t>1-1e-10&&dy>=0)continue;
                    crossings++;
                }
            }
        }
        return (crossings&1)!=0;
    }
    public bool Covers(ReportRegion child,CancellationToken token=default)
    {
        if(child.Area>Area+Tolerance*Perimeter*4)return false;
        if(!Curved&&!child.Curved) return Polygon(Bounds.Center).Covers(child.Polygon(Bounds.Center));
        var parentEdges=Rings.SelectMany(r=>r).ToArray();
        var index=new Scene.SpatialIndex(parentEdges.Select(e=>e.Bounds.Expand(Tolerance)).ToArray()); var nearby=new List<int>();
        foreach(var edge in child.Rings.SelectMany(r=>r))
        {
            token.ThrowIfCancellationRequested(); var cuts=new List<double>{0,1}; index.Query(edge.Bounds.Expand(Tolerance),nearby);
            foreach(int id in nearby)
            {
                var other=parentEdges[id]; var intersections=new List<Vec2>();
                if(edge.Curve==null&&other.Curve==null)
                {
                    if(new Segment(edge.A,edge.B,0).TryIntersect(new(other.A,other.B,0),out var p))intersections.Add(p);
                    foreach(var v in new[]{other.A,other.B})if(On(edge,v))intersections.Add(v);
                }
                else if(edge.Curve==null) other.Curve!.Intersect(new Segment(edge.A,edge.B,0),intersections);
                else if(other.Curve==null) edge.Curve.Intersect(new Segment(other.A,other.B,0),intersections);
                else
                {
                    bool Same(Conic a,Conic b) => Vec2.Distance(a.Center,b.Center)<=Tolerance && (a.AxisX-b.AxisX).Length<=Tolerance && (a.AxisY-b.AxisY).Length<=Tolerance;
                    bool Circle(Conic c) => Math.Abs(c.AxisX.Length-c.AxisY.Length)<c.AxisX.Length*1e-12&&Math.Abs(c.AxisX.Dot(c.AxisY))<c.AxisX.LengthSquared*1e-12;
                    if(Same(edge.Curve,other.Curve)) { foreach(var v in new[]{other.A,other.B})if(On(edge,v))intersections.Add(v); }
                    else if(Circle(edge.Curve)&&Circle(other.Curve))edge.Curve.Intersect(other.Curve,intersections);
                    else throw new ArgumentException("Intersecting elliptical boundaries cannot be certified for a partial report. Select a verified parent/portion without these intersections.");
                }
                cuts.AddRange(intersections.Select(p=>Parameter(edge,p)).Where(t=>t>=0&&t<=1));
            }
            cuts.Sort();
            if(!Contains(edge.A)||!Contains(edge.B))return false;
            for(int i=1;i<cuts.Count;i++)if(cuts[i]>cuts[i-1]&&!Contains(edge.At((cuts[i]+cuts[i-1])/2)))return false;
        }
        // A child cannot silently fill an excluded hole in the parent.
        foreach(var hole in Rings.Skip(1))if(hole.Any(e=>child.Contains(e.At(.5),false)))return false;
        var anchor=AreaLabelAnchor.Create(child.Boundary);
        return anchor!=null&&Contains(anchor.Point);
    }
}
