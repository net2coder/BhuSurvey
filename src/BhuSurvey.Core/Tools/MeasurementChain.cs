using BhuSurvey.Core.Geometry;

namespace BhuSurvey.Core.Tools;

public readonly record struct MeasuredSegment(double Inches,double DxInches,double DyInches,double AngleDegrees);
public sealed class MeasurementChain
{
    private readonly List<Vec2> points=[];
    private readonly List<MeasuredSegment> segments=[];
    public IReadOnlyList<Vec2> Points => points;
    public IReadOnlyList<MeasuredSegment> Segments => segments;
    public double InchesPerUnit { get; private set; }=7.92;
    public double CalibrationFactor { get; private set; }=1;
    private CompensatedSum total;
    private MeasurementClosures? closures;
    private MeasurementSnapIndex? closureSnaps;
    private int snapRevision=-1;
    public int Revision { get; private set; }
    public bool AutoAreaOnClosure
    {
        get => closures != null;
        set { if (value == AutoAreaOnClosure) return; closures = value ? new() : null; closureSnaps=null; RebuildClosures(); Revision++; }
    }
    public IReadOnlyList<MeasuredRegion> ClosedRegions => closures?.Regions ?? [];
    public string? ClosureMessage => closures?.Message;
    public SnapResult SnapClosure(Vec2 world,double pixelsPerUnit,SnapKind kinds,double radiusPixels,SnapResult current)
    {
        if(closures==null||points.Count<3) return current;
        if(snapRevision!=Revision) { closureSnaps=new(points); snapRevision=Revision; }
        return closureSnaps!.Find(world,pixelsPerUnit,kinds,radiusPixels,current);
    }
    public double TotalInches => total.Value;
    public bool Add(Vec2 point)
    {
        if(!point.IsFinite || points.Count>0 && points[^1]==point) return false;
        if(points.Count>0)
        {
            var segment=Between(points[^1],point); var next=total; next.Add(segment.Inches);
            if(!double.IsFinite(next.Value)) return false;
            segments.Add(segment); total=next;
        }
        points.Add(point); closures?.Append(point, points.Count - 1); Revision++; return true;
    }
    public MeasuredSegment Between(Vec2 a,Vec2 b)
    {
        var d=(b-a)*(InchesPerUnit*CalibrationFactor); double angle=Math.Atan2(d.Y,d.X)*180/Math.PI;
        return new(d.Length,d.X,d.Y,(angle+360)%360);
    }
    public void SetConversion(double inchesPerUnit,double factor)
    {
        if(!double.IsFinite(inchesPerUnit)||inchesPerUnit<=0 || !double.IsFinite(factor)||factor<=0 || !double.IsFinite(inchesPerUnit*factor)) throw new ArgumentOutOfRangeException(nameof(inchesPerUnit));
        var next=new List<MeasuredSegment>(segments.Count); var nextTotal=new CompensatedSum();
        double oldUnit=InchesPerUnit,oldFactor=CalibrationFactor;
        InchesPerUnit=inchesPerUnit; CalibrationFactor=factor;
        for(int i=1;i<points.Count;i++) { var s=Between(points[i-1],points[i]); next.Add(s); nextTotal.Add(s.Inches); }
        if(!double.IsFinite(nextTotal.Value))
        {
            InchesPerUnit=oldUnit; CalibrationFactor=oldFactor;
            throw new ArgumentOutOfRangeException(nameof(inchesPerUnit),"The converted measurements exceed numeric range.");
        }
        segments.Clear(); segments.AddRange(next); total=nextTotal; Revision++;
    }
    public void Undo() { if(points.Count==0) return; points.RemoveAt(points.Count-1); Recalculate(); }
    public void Clear() { points.Clear(); segments.Clear(); total=default; if(closures!=null) closures=new(); Revision++; }
    public bool MovePoint(int index, Vec2 point)
    {
        if(index<0||index>=points.Count||!point.IsFinite||index>0&&points[index-1]==point||index+1<points.Count&&points[index+1]==point) return false;
        var previous=points[index]; points[index]=point;
        var sum=new CompensatedSum();
        for(int i=1;i<points.Count;i++) sum.Add(Between(points[i-1],points[i]).Inches);
        if(!double.IsFinite(sum.Value)) { points[index]=previous; return false; }
        Recalculate(); return true;
    }
    public bool RemovePoint(int index)
    {
        if(index<0||index>=points.Count) return false;
        points.RemoveAt(index); Recalculate(); return true;
    }
    private void RebuildClosures()
    {
        if(closures==null) return;
        closures=new(); for(int i=0;i<points.Count;i++) closures.Append(points[i],i);
    }
    private void Recalculate() { segments.Clear(); total=default; for(int i=1;i<points.Count;i++) { var s=Between(points[i-1],points[i]); segments.Add(s); total.Add(s.Inches); } RebuildClosures(); Revision++; }
}
