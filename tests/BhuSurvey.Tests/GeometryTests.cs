using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Parser;
using CSMath;
using Viewport = BhuSurvey.Core.Tools.Viewport;

namespace BhuSurvey.Tests;

public class GeometryTests
{
    [Fact] public void CameraZoomKeepsFocalPointAndFitContainsDrawing()
    {
        var camera=new Viewport { Width=1080,Height=1920 }; camera.Fit(new Box(2000000,3000000,2000100,3000050));
        var screen=new Vec2(123,456); var before=camera.ToWorld(screen); camera.Zoom(3,screen);
        Assert.True(Vec2.Distance(before,camera.ToWorld(screen))<1e-8);
        camera.Fit(new Box(0,0,100,50)); Assert.True(camera.WorldBounds.Left<0); Assert.True(camera.WorldBounds.Right>100);
    }
    [Theory] [InlineData(".dxf")] [InlineData(".dwg")]
    public void ReaderOpensRealRoundTripFiles(string extension)
    {
        var document=new CadDocument(); document.Entities.Add(new Line(new XYZ(0,0,0),new XYZ(15.909090909,0,0)));
        string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+extension);
        try
        {
            if(extension==".dxf") DxfWriter.Write(path,document,false); else DwgWriter.Write(path,document);
            var scene=CadFileLoader.Load(path); Assert.Single(scene.Primitives); Assert.Equal(15.909090909,scene.Bounds.Width,8); Assert.Empty(scene.Warnings);
        }
        finally { File.Delete(path); }
    }
    [Fact] public void NestedInsertAppliesBasePointScaleRotationAndLayerZero()
    {
        var document=new CadDocument(); var layer=new Layer("Survey") { Color=new ACadSharp.Color(3) }; document.Layers.Add(layer);
        var block=new BlockRecord("Parcel"); block.BlockEntity.BasePoint=new XYZ(10,10,0);
        block.Entities.Add(new Line(new XYZ(10,10,0),new XYZ(20,10,0)));
        document.Entities.Add(new Insert(block) { InsertPoint=new XYZ(100,100,0),XScale=2,YScale=3,Rotation=Math.PI/2,Layer=layer });
        var scene=new SceneBuilder().Build(document); var p=Assert.Single(scene.Primitives);
        Assert.Equal(100,p.Points[0].X,8); Assert.Equal(100,p.Points[0].Y,8); Assert.Equal(120,p.Points[1].Y,8);
        Assert.Equal("Survey",scene.Layers[p.Layer].Name);
    }
    [Fact] public void SpatialIndexMatchesBruteForce()
    {
        var random=new Random(30); var boxes=Enumerable.Range(0,10000).Select(_=>Box.Around(new Vec2(random.NextDouble()*1000,random.NextDouble()*1000),3)).ToArray();
        var index=new SpatialIndex(boxes); var found=new List<int>();
        for(int j=0;j<100;j++)
        {
            var query=Box.Around(new Vec2(random.NextDouble()*1200-100,random.NextDouble()*1200-100),random.NextDouble()*200);
            index.Query(query,found);
            Assert.Equal(Enumerable.Range(0,boxes.Length).Where(i=>boxes[i].Intersects(query)).Order(),found.Order());
        }
    }
    [Fact] public void SpatialIndexHandlesIdenticalCenters()
    {
        var boxes=Enumerable.Range(0,1000).Select(i=>Box.Around(new Vec2(4,9),i)).ToArray();
        var index=new SpatialIndex(boxes); var found=new List<int>(); index.Query(Box.Around(new Vec2(4,9),1),found);
        Assert.Equal(1000,found.Count); Assert.Equal(1000,found.Distinct().Count());
    }
    [Theory] [InlineData("AC9999", "not supported")] [InlineData("AC", "incomplete")]
    public void InvalidDwgHasFriendlyMessage(string contents,string expected)
    {
        string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".dwg");
        try { File.WriteAllText(path,contents); Assert.Contains(expected,Assert.Throws<DrawingReadException>(()=>CadFileLoader.Load(path)).Message); }
        finally { File.Delete(path); }
    }
}
