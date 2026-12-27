using System.Text.Json.Serialization;

namespace BhuSurvey.Core.Geometry;

/// <summary>A directed analytic CAD boundary edge, independent of display tessellation.</summary>
public sealed record BoundaryEdge(Vec2 A, Vec2 B, Conic? Curve = null)
{
    public BoundaryEdge Directed(bool reverse) => !reverse ? this : new(B, A,
        Curve is { } c ? c with { Start = c.Start + c.Sweep, Sweep = -c.Sweep } : null);
    public Vec2 At(double t) => Curve is { } c ? c.At(c.Start + c.Sweep * t) : A + (B - A) * t;
    [JsonIgnore] public Box Bounds => Curve?.Bounds ?? Box.From([A, B]);
    public double Integral(Vec2 origin) => Curve is { } c
        ? ((c.Center - origin).Cross(B - A) + c.AxisX.Cross(c.AxisY) * c.Sweep) / 2
        : (A - origin).Cross(B - origin) / 2;
    [JsonIgnore] public double Length
    {
        get
        {
            if (Curve is not { } c) return Vec2.Distance(A, B);
            double radius = c.AxisX.Length;
            if (Math.Abs(radius - c.AxisY.Length) <= radius * 2e-15 && Math.Abs(c.AxisX.Dot(c.AxisY)) <= radius * radius * 2e-15)
                return radius * Math.Abs(c.Sweep);
            // Integrate analytic speed to a double-precision error target. Never sum display chords.
            double F(double t) => c.Derivative(c.Start + c.Sweep * t).Length * Math.Abs(c.Sweep);
            double Simpson(double a, double b, double fa, double fm, double fb) => (b-a)*(fa+4*fm+fb)/6;
            double Integrate(double a, double b, double fa, double fm, double fb, double estimate, double error, int depth)
            {
                double m=(a+b)/2, fl=F((a+m)/2), fr=F((m+b)/2);
                double left=Simpson(a,m,fa,fl,fm), right=Simpson(m,b,fm,fr,fb), delta=left+right-estimate;
                if (Math.Abs(delta)<=15*error) return left+right+delta/15;
                if (depth==0) throw new InvalidOperationException("The curved boundary length did not converge to report precision.");
                return Integrate(a,m,fa,fl,fm,left,error/2,depth-1)+Integrate(m,b,fm,fr,fb,right,error/2,depth-1);
            }
            // Seed short intervals: a whole ellipse can have identical speed at all
            // initial Simpson samples for some start angles, hiding its variation.
            int intervals=Math.Max(1,(int)Math.Ceiling(Math.Abs(c.Sweep)/(Math.PI/4)));
            double error=Math.Max(c.AxisX.Length,c.AxisY.Length)*Math.Abs(c.Sweep)*2e-13/intervals;
            var length=new CompensatedSum();
            for(int i=0;i<intervals;i++)
            {
                double a=(double)i/intervals,b=(double)(i+1)/intervals,fa=F(a),fm=F((a+b)/2),fb=F(b);
                length.Add(Integrate(a,b,fa,fm,fb,Simpson(a,b,fa,fm,fb),error,24));
            }
            return length.Value;
        }
    }
}
