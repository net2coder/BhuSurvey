using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Field;
using BhuSurvey.Rendering;
using SkiaSharp;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using BhuSurvey.Parser;
using CSMath;
using Viewport=BhuSurvey.Core.Tools.Viewport;

namespace BhuSurvey.Tests;

public sealed class PrecisionRegressionTests
{
    [Fact] public void TranslatedNestedInsertRetainsSmallRadiusAndTextAxes()
    {
        var doc=new CadDocument(); var block=new BlockRecord("Small geometry");
        block.Entities.Add(new Circle(new XYZ(0,0,0),.001));
        block.Entities.Add(new TextEntity {Value="A",Height=.001,InsertPoint=new XYZ(0,0,0)});
        doc.Entities.Add(new Insert(block) {InsertPoint=new XYZ(1e12,1e12,0),XScale=2,YScale=3});
        var scene=new SceneBuilder().Build(doc);
        var curve=scene.Primitives.Single(p=>p.Curve!=null).Curve!;
        Assert.Equal(new Vec2(.002,0),curve.AxisX); Assert.Equal(new Vec2(0,.003),curve.AxisY);
        var text=scene.Primitives.Single(p=>p.Kind==PrimitiveKind.Text);
        Assert.Equal(.002,text.TextX.X); Assert.Equal(.003,text.TextY.Y);
    }
    [Fact] public void PdfStyleCubicRemainsACubicInTheViewer()
    {
        var doc=new CadDocument(); var spline=new Spline {Degree=3};
        spline.Knots.AddRange([0,0,0,0,1,1,1,1]); spline.ControlPoints.AddRange([new(0,0,0),new(1,0,0),new(1,1,0),new(0,1,0)]);
        doc.Entities.Add(spline); var p=Assert.Single(new SceneBuilder().Build(doc).Primitives);
        Assert.Equal(new Vec2[]{new(0,0),new(1,0),new(1,1),new(0,1)},p.CubicControls);
        Assert.False(p.Linear); Assert.Equal(2,p.Points.Length);
    }
    [Fact] public void ReadBackVerificationRejectsChangedCoordinatesDespiteEqualEntityCounts()
    {
        var source=new CadDocument(); source.Entities.Add(new Line(new(1,2,0),new(3,4,0)));
        var copy=new CadDocument(); copy.Entities.Add(new Line(new(1,2,0),new(3,4,0)));
        ConversionGeometryVerifier.Verify(source,copy);
        ((Line)copy.Entities.First()).EndPoint=new(3,4.000000000001,0);
        Assert.Throws<IOException>(()=>ConversionGeometryVerifier.Verify(source,copy));
    }
    private static DrawingScene Scene(params Primitive[] primitives)=>new() {
        Primitives=primitives,Layers=[new("Survey",0)],
        Bounds=primitives.Aggregate(Box.Empty,(b,p)=>b.Union(p.Bounds)),
        Index=new(primitives.Select(p=>p.Bounds).ToArray())
    };
    private static Primitive Path(Vec2[] points,bool linear=true)=>new() { Points=points,Bounds=Box.From(points),Kind=PrimitiveKind.Path,Linear=linear };

    [Theory][InlineData(3e200,4e200,5e200)][InlineData(3e-200,4e-200,5e-200)]
    public void DistanceDoesNotOverflowOrUnderflowItsIntermediateSquares(double x,double y,double expected)
        => Assert.InRange(new Vec2(x,y).Length/expected,1-2e-15,1+2e-15);

    [Fact] public void SmallPerpendicularSegmentsStillIntersect()
    {
        var a=new Segment(new(0,0),new(1e-7,0),0); var b=new Segment(new(5e-8,-1e-7),new(5e-8,1e-7),0);
        Assert.True(a.TryIntersect(b,out var p)); Assert.Equal(new Vec2(5e-8,0),p);
    }
    [Fact] public void LongLineFindsTheTwoCircleEdgesInsteadOfItsCenter()
    {
        var circle=new Conic(default,new(1,0),new(0,1),0,Math.Tau); var result=new List<Vec2>();
        circle.Intersect(new Segment(new(-1e8,.6),new(1e8,.6),0),result);
        Assert.Equal(2,result.Count);
        Assert.All(result,p=> { Assert.Equal(.8,Math.Abs(p.X),14); Assert.Equal(.6,p.Y,14); Assert.Equal(1,p.Length,14); });
        result.Clear(); circle.Intersect(new Segment(new(-1e8,1.0001),new(1e8,1.0001),0),result); Assert.Empty(result);
    }
    [Fact] public void LongMeasurementChainRetainsSmallLegsAndUndoRecalculatesPrecisely()
    {
        var chain=new MeasurementChain(); chain.SetConversion(1,1); chain.Add(new(0,0)); chain.Add(new(1e16,0));
        for(int i=1;i<=10000;i++) Assert.True(chain.Add(new(1e16,i)));
        Assert.Equal(1e16+10000,chain.TotalInches);
        chain.Undo(); chain.Undo(); Assert.Equal(1e16+9998,chain.TotalInches);
        chain.SetConversion(2,1); Assert.Equal(2*(1e16+9998),chain.TotalInches);
    }
    [Fact] public void MeasurementOverflowCannotCorruptExistingChain()
    {
        var chain=new MeasurementChain(); chain.SetConversion(1,1); chain.Add(new(0,0)); chain.Add(new(1e200,0));
        Assert.Throws<ArgumentOutOfRangeException>(()=>chain.SetConversion(1e200,1));
        Assert.Equal(1,chain.InchesPerUnit); Assert.Equal(1e200,chain.TotalInches);
        Assert.False(chain.Add(new(double.NegativeInfinity,0))); Assert.Equal(2,chain.Points.Count);
    }
    [Fact] public void CalibrationDoesNotOverflowThroughAnExistingFactor()
    {
        var result=CalibrationService.Compute(1e100,1e100,1e200,1e200);
        Assert.Equal(1,result.Factor); Assert.Equal(1e-200,result.Adjustment);
    }
    [Fact] public void TessellatedSplineDoesNotFabricateAnIntersectionSnap()
    {
        var scene=Scene(Path([new(-1,-1),new(1,1)],false),Path([new(-1,1),new(1,-1)]));
        scene.Snaps=new(scene);
        Assert.Equal(SnapKind.None,scene.Snaps.Find(new(0,0),100,SnapKind.Intersection).Kind);
    }
    [Fact] public void ConicSnapIndexDoesNotRequireDisplayTessellation()
    {
        var c=new Conic(default,new(5,0),new(0,5),0,Math.Tau);
        var scene=Scene(new Primitive { Kind=PrimitiveKind.Path,Points=[],Curve=c,Bounds=c.Bounds,Linear=false },Path([new(3,-10),new(3,10)]));
        scene.Snaps=new(scene); var snap=scene.Snaps.Find(new(3,4),100,SnapKind.Intersection);
        Assert.Equal(SnapKind.Intersection,snap.Kind); Assert.InRange(Vec2.Distance(new(3,4),snap.Point),0,1e-12);
    }
    [Fact] public void LargeSurveyCoordinatesDoNotCloseASmallRealGap()
    {
        double o=1e9;
        var scene=Scene(Path([new(o,o),new(o+10,o),new(o+10,o+10),new(o,o+10),new(o,o+.0001)]));
        Assert.False(new AreaDetector(scene,[true]).Detect(new(o+5,o+5)).Success);
    }
    [Fact] public void IndexedManualValidationRetainsAllVerticesAndExactArea()
    {
        const int n=5000; var points=new List<Vec2>(); double o=1e8;
        for(int i=0;i<n;i++) points.Add(new(o+i,o));
        for(int i=0;i<n;i++) points.Add(new(o+n,o+i));
        for(int i=0;i<n;i++) points.Add(new(o+n-i,o+n));
        for(int i=0;i<n;i++) points.Add(new(o,o+n-i));
        var result=AreaDetector.Manual(points); Assert.True(result.Success,result.Message);
        Assert.Equal(n*n,result.Boundary!.SquareDrawingUnits); Assert.Equal(points,result.Boundary.Rings[0]);
    }
    [Fact] public void HugeShareValuesCannotOverflowAValidPartition()
    {
        var boundary=AreaDetector.Manual([new(0,0),new(10,0),new(10,10),new(0,10)]).Boundary!;
        var result=PlotWork.Partition(boundary,[new("A",1e307),new("B",1e307)],0);
        Assert.All(result.Parts,p=>Assert.Equal(50,p.Area,9));
    }
    [Fact] public async Task ConcurrentPlotWritesRetainAllRecordsAndFailedSerializationPreservesTheFile()
    {
        string folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"bhu-plot-precision-"+Guid.NewGuid().ToString("N"));
        try
        {
            var boundary=AreaDetector.Manual([new(0,0),new(1,0),new(1,1),new(0,1)]).Boundary!;
            var plot=new SavedPlot("original","drawing","Survey","Plot","",boundary,12,1,"ft",DateTimeOffset.UtcNow);
            await Task.WhenAll(Enumerable.Range(0,20).Select(i=>Task.Run(()=>new PlotStore(folder).Put(plot with {Id=i.ToString()}))));
            var store=new PlotStore(folder); Assert.Equal(20,store.Read().Length);
            var before=File.ReadAllBytes(System.IO.Path.Combine(folder,"plots-v1.json"));
            Assert.Throws<ArgumentException>(()=>store.Put(plot with {Calibration=double.NaN}));
            Assert.Equal(before,File.ReadAllBytes(System.IO.Path.Combine(folder,"plots-v1.json"))); Assert.Empty(Directory.EnumerateFiles(folder,"*.tmp"));
        }
        finally { if(Directory.Exists(folder)) Directory.Delete(folder,true); }
    }
    [Theory][InlineData(false)][InlineData(true)]
    public void GestureRenderingContainsTheSameGeometryAndText(bool ordered)
    {
        var primitives=Enumerable.Range(0,1200).Select(i=>Path([new(i%40,i/40),new(i%40+.7,i/40+.5)])).ToList();
        var c=new Conic(new(20,15),new(8,3),new(-2,5),0,Math.Tau);
        primitives.Add(new() {Kind=PrimitiveKind.Path,Points=[],Curve=c,Bounds=c.Bounds});
        primitives.Add(new() {Kind=PrimitiveKind.Text,Points=[new(8,10)],Text="SURVEY",TextX=new(2,0),TextY=new(0,2),Bounds=new(8,10,20,12)});
        var original=Scene(primitives.ToArray());
        var scene=new DrawingScene {Primitives=original.Primitives,Layers=original.Layers,Bounds=original.Bounds,Index=original.Index,PreservePaintOrder=ordered};
        using var renderer=new SceneRenderer(scene); var camera=new Viewport {Width=500,Height=500}; camera.Fit(scene.Bounds);
        using var full=SKSurface.Create(new SKImageInfo(500,500)); using var gesture=SKSurface.Create(new SKImageInfo(500,500));
        renderer.Draw(full.Canvas,camera); renderer.Draw(gesture.Canvas,camera,true);
        using var a=full.Snapshot(); using var b=gesture.Snapshot(); using var ap=a.PeekPixels(); using var bp=b.PeekPixels();
        Assert.True(ap.GetPixelSpan().SequenceEqual(bp.GetPixelSpan()));
    }
    [Fact] public void NavigationCacheReusesPanPixelsButRefreshesZoomAtFullPixelDensity()
    {
        var scene=Scene(Path([new(0,0),new(100,100)])); using var renderer=new SceneRenderer(scene); using var cache=new NavigationCache();
        var camera=new Viewport {Width=1080,Height=1800}; camera.Fit(scene.Bounds); cache.Prime(renderer,camera);
        Assert.Equal(camera.PixelsPerUnit,cache.CachedCamera.PixelsPerUnit); Assert.Equal(1,cache.RebuildCount);
        camera.Pan(3,0); cache.Prime(renderer,camera); Assert.Equal(1,cache.RebuildCount);
        camera.Zoom(1.01,new(540,900)); cache.Prime(renderer,camera); Assert.Equal(2,cache.RebuildCount);
        Assert.Equal(camera.PixelsPerUnit,cache.CachedCamera.PixelsPerUnit);
    }
}
