using ACadSharp;
using ACadSharp.Entities;
using CSMath;

namespace BhuSurvey.Parser;

/// <summary>Checks the supported converter entity contract after binary DWG read-back.</summary>
public static class ConversionGeometryVerifier
{
    public static void Verify(CadDocument expected,CadDocument actual,CancellationToken token=default)
    {
        if(expected.Entities.Count!=actual.Entities.Count||expected.Header.InsUnits!=actual.Header.InsUnits)
            throw new IOException("DWG read-back changed the entity count or drawing units. No drawing was saved.");
        using var originals=expected.Entities.GetEnumerator(); using var copies=actual.Entities.GetEnumerator();
        int index=0;
        while(originals.MoveNext()&&copies.MoveNext())
        {
            if((index++&255)==0) token.ThrowIfCancellationRequested();
            var a=originals.Current; var b=copies.Current;
            if(a.GetType()!=b.GetType()||a.Layer.Name!=b.Layer.Name||!Same(a,b))
                throw new IOException($"DWG read-back changed geometry in entity {index} ({a.ObjectName}). No drawing was saved.");
        }
    }
    private static bool Number(double a,double b)=>double.IsFinite(a)&&a==b;
    private static bool Point(XYZ a,XYZ b)=>Number(a.X,b.X)&&Number(a.Y,b.Y)&&Number(a.Z,b.Z);
    private static bool Same(Entity a,Entity b)=>a switch {
        Line x when b is Line y=>Point(x.StartPoint,y.StartPoint)&&Point(x.EndPoint,y.EndPoint),
        Arc x when b is Arc y=>Point(x.Center,y.Center)&&Point(x.Normal,y.Normal)&&Number(x.Radius,y.Radius)&&Number(x.StartAngle,y.StartAngle)&&Number(x.EndAngle,y.EndAngle),
        Circle x when b is Circle y=>Point(x.Center,y.Center)&&Point(x.Normal,y.Normal)&&Number(x.Radius,y.Radius),
        LwPolyline x when b is LwPolyline y=>Polyline(x,y),
        Spline x when b is Spline y=>Spline(x,y),
        TextEntity x when b is TextEntity y=>x.Value==y.Value&&Point(x.InsertPoint,y.InsertPoint)&&Point(x.AlignmentPoint,y.AlignmentPoint)&&Point(x.Normal,y.Normal)
            &&Number(x.Height,y.Height)&&Number(x.Rotation,y.Rotation)&&Number(x.WidthFactor,y.WidthFactor)&&Number(x.ObliqueAngle,y.ObliqueAngle)
            &&x.HorizontalAlignment==y.HorizontalAlignment&&x.VerticalAlignment==y.VerticalAlignment&&x.Mirror==y.Mirror,
        _=>false
    };
    private static bool Polyline(LwPolyline a,LwPolyline b)
    {
        if(a.IsClosed!=b.IsClosed||a.Vertices.Count!=b.Vertices.Count||!Number(a.Elevation,b.Elevation)||!Point(a.Normal,b.Normal)) return false;
        for(int i=0;i<a.Vertices.Count;i++)
        {
            var x=a.Vertices[i]; var y=b.Vertices[i];
            if(!Number(x.Location.X,y.Location.X)||!Number(x.Location.Y,y.Location.Y)||!Number(x.Bulge,y.Bulge)||!Number(x.StartWidth,y.StartWidth)||!Number(x.EndWidth,y.EndWidth)) return false;
        }
        return true;
    }
    private static bool Spline(Spline a,Spline b)
    {
        if(a.Degree!=b.Degree||a.IsClosed!=b.IsClosed||a.IsPeriodic!=b.IsPeriodic||a.ControlPoints.Count!=b.ControlPoints.Count||a.Knots.Count!=b.Knots.Count||a.FitPoints.Count!=b.FitPoints.Count) return false;
        if(a.Weights.Count!=0&&a.Weights.Count!=a.ControlPoints.Count||b.Weights.Count!=0&&b.Weights.Count!=b.ControlPoints.Count) return false;
        for(int i=0;i<a.ControlPoints.Count;i++)
            if(!Point(a.ControlPoints[i],b.ControlPoints[i])||!Number(a.Weights.Count==0?1:a.Weights[i],b.Weights.Count==0?1:b.Weights[i])) return false;
        for(int i=0;i<a.Knots.Count;i++) if(!Number(a.Knots[i],b.Knots[i])) return false;
        for(int i=0;i<a.FitPoints.Count;i++) if(!Point(a.FitPoints[i],b.FitPoints[i])) return false;
        return true;
    }
}
