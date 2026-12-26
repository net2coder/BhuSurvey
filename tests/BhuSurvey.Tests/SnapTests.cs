using ACadSharp;
using ACadSharp.Entities;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using CSMath;

namespace BhuSurvey.Tests;

public class SnapTests
{
    [Fact] public void PerpendicularRequiresReferenceAndProjectsOnlyWithinVisibleSegment()
    {
        var doc=new CadDocument(); doc.Entities.Add(new Line(new XYZ(0,0,0),new XYZ(10,0,0))); var scene=new SceneBuilder().Build(doc); var snaps=scene.Snaps!;
        Assert.Equal(SnapKind.None,snaps.Find(new(3,.1),100,SnapKind.Perpendicular).Kind);
        var foot=snaps.Find(new(3,.1),100,SnapKind.Perpendicular,reference:new(3,4)); Assert.Equal(SnapKind.Perpendicular,foot.Kind); Assert.Equal(new Vec2(3,0),foot.Point);
        Assert.Equal(SnapKind.None,snaps.Find(new(10,.1),100,SnapKind.Perpendicular,reference:new(12,4)).Kind);
        scene.Layers[0].Visible=false; Assert.Equal(SnapKind.None,snaps.Find(new(3,.1),100,SnapKind.Perpendicular,reference:new(3,4)).Kind);
    }
    [Fact] public void SnapFindsEndpointMidpointIntersectionAndNearestWithinPixelRadius()
    {
        var doc=new CadDocument(); doc.Entities.Add(new Line(new XYZ(0,0,0),new XYZ(10,0,0))); doc.Entities.Add(new Line(new XYZ(3,-3,0),new XYZ(3,3,0)));
        var scene=new SceneBuilder().Build(doc); var index=scene.Snaps!;
        Assert.Equal(SnapKind.Endpoint,index.Find(new(.1,.1),100,SnapKind.All).Kind);
        Assert.Equal(SnapKind.Midpoint,index.Find(new(5,.1),100,SnapKind.All).Kind);
        Assert.Equal(new Vec2(3,0),index.Find(new(3.1,.1),100,SnapKind.Intersection).Point);
        Assert.Equal(SnapKind.Nearest,index.Find(new(7,.1),100,SnapKind.All).Kind);
        Assert.Equal(SnapKind.None,index.Find(new(7,.3),100,SnapKind.All).Kind);
        scene.Layers[0].Visible=false; Assert.Equal(SnapKind.None,index.Find(new(0,0),100,SnapKind.All).Kind);
    }
    [Fact] public void CircleHasCenterButNoTessellationEndpoints()
    {
        var doc=new CadDocument(); doc.Entities.Add(new Circle { Center=new XYZ(10,10,0),Radius=5 }); var scene=new SceneBuilder().Build(doc);
        Assert.Equal(SnapKind.Center,scene.Snaps!.Find(new(10.1,10),100,SnapKind.All).Kind);
        Assert.Equal(SnapKind.None,scene.Snaps.Find(new(15,10),100,SnapKind.Endpoint).Kind);
    }
    [Fact] public void HiddenInsertPreventsChildSnapping()
    {
        var doc=new CadDocument(); var outer=new ACadSharp.Tables.Layer("Outer"); var inner=new ACadSharp.Tables.Layer("Inner"); doc.Layers.Add(outer); doc.Layers.Add(inner);
        var block=new ACadSharp.Tables.BlockRecord("B"); block.Entities.Add(new Line(new XYZ(0,0,0),new XYZ(10,0,0)) { Layer=inner }); doc.Entities.Add(new Insert(block) { Layer=outer });
        var scene=new SceneBuilder().Build(doc); scene.Layers.Single(l=>l.Name=="Outer").Visible=false;
        Assert.Equal(SnapKind.None,scene.Snaps!.Find(new(0,0),100,SnapKind.All).Kind);
    }
}
