namespace BhuSurvey.Core.Geometry;

/// <summary>An affine ellipse/arc, retaining double precision through nested insert transforms.</summary>
public sealed record Conic(Vec2 Center,Vec2 AxisX,Vec2 AxisY,double Start,double Sweep)
{
    public Vec2 At(double angle)=>Center+AxisX*Math.Cos(angle)+AxisY*Math.Sin(angle);
    public Vec2 Derivative(double angle)=>AxisX*(-Math.Sin(angle))+AxisY*Math.Cos(angle);
    private static double Wrap(double angle)=>(angle%Math.Tau+Math.Tau)%Math.Tau;
    public bool Contains(double angle)=>Math.Abs(Sweep)>=Math.Tau-1e-9 || (Sweep>=0?Wrap(angle-Start):Wrap(Start-angle))<=Math.Abs(Sweep)+1e-9;
    public Box Bounds
    {
        get
        {
            var bounds=Box.From([At(Start),At(Start+Sweep)]);
            double x=Math.Atan2(AxisY.X,AxisX.X),y=Math.Atan2(AxisY.Y,AxisX.Y);
            foreach(double angle in new[] { x,x+Math.PI,y,y+Math.PI }) if(Contains(angle)) bounds=bounds.Union(Box.Around(At(angle),0));
            return bounds;
        }
    }
    private bool ToUnit(Vec2 point,out Vec2 unit)
    {
        double determinant=AxisX.X*AxisY.Y-AxisX.Y*AxisY.X;
        if(Math.Abs(determinant)<=1e-14*AxisX.Length*AxisY.Length) { unit=default; return false; }
        var p=point-Center; unit=new((p.X*AxisY.Y-p.Y*AxisY.X)/determinant,(AxisX.X*p.Y-AxisX.Y*p.X)/determinant); return unit.IsFinite;
    }
    private bool HasPoint(Vec2 point)=>ToUnit(point,out var unit)&&Contains(Math.Atan2(unit.Y,unit.X));
    public void Intersect(Segment line,List<Vec2> result)
    {
        if(!ToUnit(line.A,out var a)||!ToUnit(line.B,out var b)) return;
        var d=b-a; double length=d.Length;
        if(length==0||!double.IsFinite(length)) return;
        var direction=d/length; var normal=new Vec2(-direction.Y,direction.X);
        double offset=a.Dot(normal);
        if(Math.Abs(offset)>1) return;
        // Solve on the unit circle, avoiding cancellation of the quadratic
        // discriminant for long survey lines crossing small circles/ellipses.
        double halfChord=Math.Sqrt((1-offset)*(1+offset)),along=-a.Dot(direction);
        double tolerance=8*(Math.BitIncrement(length)-length);
        void Add(double side)
        {
            double distance=along+side;
            if(distance< -tolerance||distance>length+tolerance) return;
            var unit=normal*offset+direction*side;
            if(Contains(Math.Atan2(unit.Y,unit.X))) AddUnique(result,Center+AxisX*unit.X+AxisY*unit.Y);
        }
        Add(-halfChord); Add(halfChord);
    }
    private bool IsCircle=>Math.Abs(AxisX.Length-AxisY.Length)<1e-9*Math.Max(AxisX.Length,AxisY.Length) && Math.Abs(AxisX.X*AxisY.X+AxisX.Y*AxisY.Y)<1e-9*AxisX.Length*AxisY.Length;
    public void Intersect(Conic other,List<Vec2> result)
    {
        if(IsCircle&&other.IsCircle)
        {
            double r=AxisX.Length,s=other.AxisX.Length,d=Vec2.Distance(Center,other.Center);
            if(d<=1e-12||d>r+s+1e-10||d<Math.Abs(r-s)-1e-10) return;
            double a=(r*r-s*s+d*d)/(2*d),h=Math.Sqrt(Math.Max(0,r*r-a*a));
            var direction=(other.Center-Center)/d; var basePoint=Center+direction*a; var offset=new Vec2(-direction.Y,direction.X)*h;
            foreach(var point in new[] { basePoint+offset,basePoint-offset }) if(HasPoint(point)&&other.HasPoint(point)) AddUnique(result,point);
            return;
        }
        // The remaining ellipse pairs are solved on the analytic curves, not the display polygon.
        double Value(double t)
        {
            if(!other.ToUnit(At(Start+Sweep*t),out var u)) return double.NaN;
            return u.X*u.X+u.Y*u.Y-1;
        }
        void Add(double t) { var p=At(Start+Sweep*t); if(other.HasPoint(p)) AddUnique(result,p); }
        // Coincident ellipses have infinitely many points, not a discrete intersection snap.
        if(Enumerable.Range(0,5).All(i=>Math.Abs(Value((i+.17)/5))<1e-12)) return;
        const int samples=128; double previous=Value(0),previous2=previous;
        if(Math.Abs(previous)<1e-10) Add(0);
        for(int i=1;i<=samples;i++)
        {
            double end=(double)i/samples,current=Value(end),begin=(double)(i-1)/samples;
            if(Math.Abs(current)<1e-10) Add(end);
            if(previous*current<0)
            {
                double lo=begin,hi=end,flo=previous;
                for(int iteration=0;iteration<48;iteration++) { double mid=(lo+hi)/2,f=Value(mid); if(f*flo<=0) hi=mid; else { lo=mid; flo=f; } }
                Add((lo+hi)/2);
            }
            // Include tangencies where the implicit ellipse equation touches zero without crossing.
            if(i>1 && Math.Abs(previous)<Math.Abs(previous2) && Math.Abs(previous)<Math.Abs(current))
            {
                double lo=(double)(i-2)/samples,hi=end;
                for(int iteration=0;iteration<48;iteration++) { double l=lo+(hi-lo)/3,r=hi-(hi-lo)/3; if(Math.Abs(Value(l))<Math.Abs(Value(r))) hi=r; else lo=l; }
                double t=(lo+hi)/2; if(Math.Abs(Value(t))<1e-10) Add(t);
            }
            previous2=previous; previous=current;
        }
    }
    private static void AddUnique(List<Vec2> result,Vec2 point)
    {
        if(!point.IsFinite) return;
        foreach(var p in result) if(Vec2.Distance(p,point)<1e-8) return;
        result.Add(point);
    }
}
