using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;
using SkiaSharp;
using Viewport = BhuSurvey.Core.Tools.Viewport;

namespace BhuSurvey.Tests;

public class EntityCoverageTests
{
    [Fact] public void RequestedEntityFamiliesProduceFiniteGeometry()
    {
        var doc=new CadDocument();
        doc.Entities.Add(new Arc { Center=new XYZ(20,20,0),Radius=5,StartAngle=.2,EndAngle=2.7 });
        doc.Entities.Add(new Circle { Center=new XYZ(0,20,0),Radius=4 });
        doc.Entities.Add(new Ellipse { Center=new XYZ(40,20,0),MajorAxisEndPoint=new XYZ(5,3,0),RadiusRatio=.4 });
        var poly=new LwPolyline(); poly.Vertices.Add(new LwPolyline.Vertex(0,0) { Bulge=1 }); poly.Vertices.Add(new LwPolyline.Vertex(10,0)); doc.Entities.Add(poly);
        var spline=new Spline { Degree=2 }; spline.ControlPoints.AddRange([new XYZ(0,30,0),new XYZ(5,40,0),new XYZ(10,30,0)]); spline.Knots.AddRange([0,0,0,1,1,1]); doc.Entities.Add(spline);
        doc.Entities.Add(new TextEntity { InsertPoint=new XYZ(0,45,0),Height=2,Value="SURVEY" });
        doc.Entities.Add(new MText { InsertPoint=new XYZ(0,50,0),Height=2,Value="First\\PSecond" });
        var hatch=new Hatch(); var boundary=new Hatch.BoundaryPath(); boundary.Edges.Add(new Hatch.BoundaryPath.Line { Start=new XY(0,60),End=new XY(10,60) }); hatch.Paths.Add(boundary); doc.Entities.Add(hatch);
        doc.Entities.Add(new DimensionAligned { FirstPoint=new XYZ(0,70,0),SecondPoint=new XYZ(10,70,0),DefinitionPoint=new XYZ(10,75,0) });
        var scene=new SceneBuilder().Build(doc);
        Assert.StartsWith("General NURBS curves use an approximate display outline.",Assert.Single(scene.Warnings));
        Assert.True(scene.Primitives.Length>=9); Assert.All(scene.Primitives,p=>Assert.All(p.Points,v=>Assert.True(v.IsFinite)));
        var snap=scene.Snaps!.Find(new(5,-5),100,SnapKind.Midpoint); Assert.Equal(SnapKind.Midpoint,snap.Kind); Assert.Equal(5,snap.Point.X,8); Assert.Equal(-5,snap.Point.Y,8);
        Assert.Contains(scene.Primitives,p=>p.Filled); // Generated dimension arrowheads.
    }
    [Fact] public void TwoLevelsOfBlocksKeepRotatedNonUniformScaleAndInheritedVisibility()
    {
        var inner=new BlockRecord("inner"); inner.Entities.Add(new Line(new XYZ(0,0,0),new XYZ(1,0,0)));
        var outer=new BlockRecord("outer"); outer.Entities.Add(new Insert(inner) { XScale=2,Rotation=Math.PI/2 });
        var doc=new CadDocument(); doc.Entities.Add(new Insert(outer) { InsertPoint=new XYZ(100,200,0),XScale=3,YScale=4 });
        var scene=new SceneBuilder().Build(doc); var line=Assert.Single(scene.Primitives);
        Assert.Equal(100,line.Points[1].X,8); Assert.Equal(208,line.Points[1].Y,8);
    }
    [Fact] public void CachedRendererUpdatesAfterLayerAndBackgroundChange()
    {
        var doc=new CadDocument(); doc.Entities.Add(new Line(new XYZ(0,0,0),new XYZ(10,0,0)) { Color=ACadSharp.Color.Red }); var scene=new SceneBuilder().Build(doc);
        using var renderer=new SceneRenderer(scene); using var cache=new NavigationCache(); using var surface=SKSurface.Create(new SKImageInfo(200,200));
        var camera=new Viewport { Width=200,Height=200 }; camera.Fit(scene.Bounds); renderer.Draw(surface.Canvas,camera); using var image=surface.Snapshot();
        using var pixels=SKBitmap.FromImage(image);
        Assert.Equal(new SKColor(10,12,14),pixels.GetPixel(0,0));
        // A sub-pixel line blends with the paper: test red linework against its
        // other channels rather than an absolute brightness from the old theme.
        var line=pixels.GetPixel(100,100); Assert.True(line.Red>line.Green+50&&line.Red>line.Blue+50);
        scene.Layers[0].Visible=false; renderer.Dark=false; renderer.Draw(surface.Canvas,camera); Assert.Equal(0,renderer.LastVisible);
        using var hidden=surface.Snapshot(); using var hiddenPixels=SKBitmap.FromImage(hidden);
        Assert.Equal(new SKColor(251,249,244),hiddenPixels.GetPixel(100,100));
        cache.Prime(renderer,camera); int count=cache.RebuildCount; camera.Pan(4,0); cache.Draw(surface.Canvas,renderer,camera); Assert.Equal(count,cache.RebuildCount);
        cache.Invalidate(); cache.Prime(renderer,camera); Assert.Equal(count+1,cache.RebuildCount);
    }
}
