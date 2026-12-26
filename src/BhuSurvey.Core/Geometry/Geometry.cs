namespace BhuSurvey.Core.Geometry;

public readonly record struct Vec2(double X, double Y)
{
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2 operator *(Vec2 a, double b) => new(a.X * b, a.Y * b);
    public static Vec2 operator /(Vec2 a, double b) => new(a.X / b, a.Y / b);
    public double Length => double.Hypot(X, Y);
    public double LengthSquared => X * X + Y * Y;
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);
    public double Dot(Vec2 p) => X * p.X + Y * p.Y;
    public double Cross(Vec2 p) => X * p.Y - Y * p.X;
    public static double Distance(Vec2 a, Vec2 b) => (a - b).Length;
}

public readonly record struct Box(double Left, double Bottom, double Right, double Top)
{
    public static Box Empty => new(double.PositiveInfinity, double.PositiveInfinity, double.NegativeInfinity, double.NegativeInfinity);
    public bool IsEmpty => Left > Right || Bottom > Top;
    public double Width => IsEmpty ? 0 : Right - Left;
    public double Height => IsEmpty ? 0 : Top - Bottom;
    public Vec2 Center => IsEmpty ? default : new(Left + Width / 2, Bottom + Height / 2);
    public Box Include(Vec2 p) => p.IsFinite ? new(Math.Min(Left, p.X), Math.Min(Bottom, p.Y), Math.Max(Right, p.X), Math.Max(Top, p.Y)) : this;
    public Box Union(Box b) => b.IsEmpty ? this : Include(new(b.Left, b.Bottom)).Include(new(b.Right, b.Top));
    public Box Expand(double d) => new(Left - d, Bottom - d, Right + d, Top + d);
    public bool Intersects(Box b) => !IsEmpty && !b.IsEmpty && Left <= b.Right && Right >= b.Left && Bottom <= b.Top && Top >= b.Bottom;
    public static Box Around(Vec2 p, double radius) => new(p.X - radius, p.Y - radius, p.X + radius, p.Y + radius);
    public static Box From(IEnumerable<Vec2> points) { var b = Empty; foreach (var p in points) b = b.Include(p); return b; }
}

public readonly record struct Segment(Vec2 A, Vec2 B, int Layer, int OtherLayer = -1)
{
    public Box Bounds => new(Math.Min(A.X,B.X),Math.Min(A.Y,B.Y),Math.Max(A.X,B.X),Math.Max(A.Y,B.Y));
    public Vec2 Nearest(Vec2 p)
    {
        var d = B - A;
        return d.LengthSquared < 1e-24 ? A : A + d * Math.Clamp((p - A).Dot(d) / d.LengthSquared, 0, 1);
    }
    public bool TryIntersect(Segment b, out Vec2 p)
    {
        var r = B - A; var s = b.B - b.A; var denominator = r.Cross(s);
        p = default;
        if (denominator == 0 || Math.Abs(denominator) <= 1e-12 * r.Length * s.Length) return false;
        double t = (b.A - A).Cross(s) / denominator, u = (b.A - A).Cross(r) / denominator;
        if (t < -1e-10 || t > 1 + 1e-10 || u < -1e-10 || u > 1 + 1e-10) return false;
        p = A + r * Math.Clamp(t, 0, 1); return true;
    }
}

/// <summary>Double precision 3D affine transform; project into model-space XY only at the end.</summary>
public readonly record struct Transform3(double A, double B, double C, double D, double E, double F,
    double G, double H, double I, double X, double Y, double Z)
{
    public static Transform3 Identity => new(1,0,0, 0,1,0, 0,0,1, 0,0,0);
    public (double X, double Y, double Z) Apply(double x, double y, double z = 0) => (A*x+B*y+C*z+X, D*x+E*y+F*z+Y, G*x+H*y+I*z+Z);
    public Vec2 Project(double x, double y, double z = 0) { var p = Apply(x,y,z); return new(p.X,p.Y); }
    public Vec2 ProjectVector(double x,double y,double z=0) => new(A*x+B*y+C*z,D*x+E*y+F*z);
    public static Transform3 Translation(double x, double y, double z=0) => Identity with { X=x,Y=y,Z=z };
    public static Transform3 Scale(double x, double y, double z=1) => new(x,0,0,0,y,0,0,0,z,0,0,0);
    public static Transform3 Rotate(double r) => new(Math.Cos(r),-Math.Sin(r),0,Math.Sin(r),Math.Cos(r),0,0,0,1,0,0,0);
    public static Transform3 operator *(Transform3 a, Transform3 b) => new(
        a.A*b.A+a.B*b.D+a.C*b.G,a.A*b.B+a.B*b.E+a.C*b.H,a.A*b.C+a.B*b.F+a.C*b.I,
        a.D*b.A+a.E*b.D+a.F*b.G,a.D*b.B+a.E*b.E+a.F*b.H,a.D*b.C+a.E*b.F+a.F*b.I,
        a.G*b.A+a.H*b.D+a.I*b.G,a.G*b.B+a.H*b.E+a.I*b.H,a.G*b.C+a.H*b.F+a.I*b.I,
        a.A*b.X+a.B*b.Y+a.C*b.Z+a.X,a.D*b.X+a.E*b.Y+a.F*b.Z+a.Y,a.G*b.X+a.H*b.Y+a.I*b.Z+a.Z);
    public static Transform3 Ocs(double nx, double ny, double nz)
    {
        double length = Math.Sqrt(nx*nx+ny*ny+nz*nz);
        if (length < 1e-12) return Identity;
        nx/=length; ny/=length; nz/=length;
        double ax,ay,az;
        if (Math.Abs(nx)<1d/64 && Math.Abs(ny)<1d/64) { ax=nz; ay=0; az=-nx; }
        else { ax=-ny; ay=nx; az=0; }
        length=Math.Sqrt(ax*ax+ay*ay+az*az); ax/=length; ay/=length; az/=length;
        return new(ax,ny*az-nz*ay,nx, ay,nz*ax-nx*az,ny, az,nx*ay-ny*ax,nz, 0,0,0);
    }
}
