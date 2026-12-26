using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using ACadSharp;
using ACadSharp.Entities;
using CSMath;

namespace BhuSurvey.Tests;

public class ConicTests
{
    [Fact] public void CircleLineIntersectionIsAnalyticAndArcLimited()
    {
        var circle=new Conic(new(0,0),new(5,0),new(0,5),0,Math.PI);
        var result=new List<Vec2>(); circle.Intersect(new Segment(new(3,-10),new(3,10),0),result);
        var point=Assert.Single(result); Assert.Equal(3,point.X,10); Assert.Equal(4,point.Y,10);
        result.Clear(); circle.Intersect(new Segment(new(-10,5),new(10,5),0),result);
        point=Assert.Single(result); Assert.Equal(0,point.X,10); Assert.Equal(5,point.Y,10);
    }
    [Fact] public void CirclePairHasTwoPreciseIntersections()
    {
        var a=new Conic(new(0,0),new(5,0),new(0,5),0,Math.Tau);
        var b=new Conic(new(6,0),new(5,0),new(0,5),0,Math.Tau);
        var result=new List<Vec2>(); a.Intersect(b,result); Assert.Equal(2,result.Count);
        Assert.All(result,p=> { Assert.Equal(3,p.X,10); Assert.Equal(4,Math.Abs(p.Y),10); });
    }
    [Fact] public void EllipsePairAndRotatedBoundsRemainAccurate()
    {
        var a=new Conic(new(0,0),new(5,0),new(0,3),0,Math.Tau);
        var b=new Conic(new(0,0),new(3,0),new(0,5),0,Math.Tau);
        var result=new List<Vec2>(); a.Intersect(b,result); Assert.Equal(4,result.Count);
        Assert.All(result,p=> { Assert.Equal(225d/34,p.X*p.X,8); Assert.Equal(Math.Abs(p.X),Math.Abs(p.Y),8); });
        result.Clear(); a.Intersect(a,result); Assert.Empty(result);
        var transformed=new Conic(new(2e6,3e6),new(5,2),new(1,3),.4,2.6);
        var bounds=transformed.Bounds.Expand(1e-8);
        for(int i=0;i<=1000;i++) Assert.True(bounds.Intersects(Box.Around(transformed.At(.4+2.6*i/1000),0)));
    }
    [Fact] public void ParserIndexesCurvedIntersectionsWithoutPolygonSnapArtifacts()
    {
        var document=new CadDocument(); document.Entities.Add(new Circle(new XYZ(0,0,0),5)); document.Entities.Add(new Line(new XYZ(3,-10,0),new XYZ(3,10,0)));
        var scene=new SceneBuilder().Build(document);
        var snap=scene.Snaps!.Find(new(3.02,4.03),100,SnapKind.Intersection,20);
        Assert.Equal(SnapKind.Intersection,snap.Kind); Assert.Equal(3,snap.Point.X,10); Assert.Equal(4,snap.Point.Y,10);
        Assert.Equal(3,scene.Primitives[0].Points.Length); Assert.NotNull(scene.Primitives[0].Curve);
        Assert.Equal(SnapKind.None,scene.Snaps.Find(new(-5,0),100,SnapKind.Endpoint,20).Kind);
    }
}
