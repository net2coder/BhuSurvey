using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Tests;

public sealed class AreaTests
{
    private static Primitive Line(double x, double y, double a, double b, int layer = 0) => new() { Kind = PrimitiveKind.Path, Points = [new(x,y), new(a,b)], Bounds = Box.From([new(x,y),new(a,b)]), Layer = layer };
    private static Primitive Ring(double x, double y, double width, double height) => new() { Kind=PrimitiveKind.Path, Points=[new(x,y),new(x+width,y),new(x+width,y+height),new(x,y+height)], Closed=true, Bounds=new(x,y,x+width,y+height) };
    private static Primitive Arc(double x, double y, double r, double start=0, double sweep=Math.Tau)
    {
        var c=new Conic(new(x,y),new(r,0),new(0,r),start,sweep);
        return new() { Kind=PrimitiveKind.Path,Points=[],Linear=false,Curve=c,Bounds=c.Bounds };
    }
    private static AreaDetector Build(params Primitive[] items) => Detector([true,true], items);
    private static AreaDetector Detector(bool[] visible, params Primitive[] items)
    {
        var scene=new DrawingScene { Primitives=items,Layers=[new("A",0),new("B",0)],Bounds=items.Aggregate(Box.Empty,(b,p)=>b.Union(p.Bounds)),Index=new(items.Select(p=>p.Bounds).ToArray()) };
        return new(scene,visible);
    }
    [Fact] public void ClosedPolylineUsesGeometry() => Assert.Equal(200,Build(Ring(0,0,20,10)).Detect(new(3,4)).Boundary!.SquareDrawingUnits,9);
    [Fact] public void IndividualLinesFormRegion() => Assert.Equal(100,Build(Line(0,0,10,0),Line(10,0,10,10),Line(10,10,0,10),Line(0,10,0,0)).Detect(new(5,5)).Boundary!.SquareDrawingUnits,9);
    [Fact] public void IntersectionsSplitAdjacentPlots()
    {
        var detector=Build(Ring(0,0,20,10),Line(7,-2,7,12));
        Assert.Equal(70,detector.Detect(new(3,5)).Boundary!.SquareDrawingUnits,9);
        Assert.Equal(130,detector.Detect(new(10,5)).Boundary!.SquareDrawingUnits,9);
    }
    [Fact] public void DuplicateAndPartialOverlappingEdgesDoNotDoubleArea() => Assert.Equal(100,Build(Ring(0,0,10,10),Line(10,0,0,0),Line(2,0,8,0),Ring(0,0,10,10)).Detect(new(5,5)).Boundary!.SquareDrawingUnits,9);
    [Fact] public void GapIsNeverClosedAutomatically() => Assert.False(Build(Line(0,0,10,0),Line(10,0,10,10),Line(10,10,0,10),Line(0,10,0,.001)).Detect(new(5,5)).Success);
    [Fact] public void NestedLoopsExcludeHolesAndSelectInsideHole()
    {
        var detector=Build(Ring(0,0,20,20),Ring(5,5,10,10),Ring(7,7,2,2));
        var outer=detector.Detect(new(2,2)).Boundary!; Assert.Equal(300,outer.SquareDrawingUnits); Assert.Equal(1,outer.Holes);
        Assert.Equal(96,detector.Detect(new(6,6)).Boundary!.SquareDrawingUnits);
        Assert.Equal(4,detector.Detect(new(8,8)).Boundary!.SquareDrawingUnits);
    }
    [Fact] public void OpenInteriorEdgesAreAmbiguous() => Assert.False(Build(Ring(0,0,10,10),Line(3,3,7,7)).Detect(new(2,2)).Success);
    [Fact] public void DanglingBranchInsideRegionIsAmbiguous() => Assert.False(Build(Ring(0,0,10,10),Line(0,5,5,5)).Detect(new(2,2)).Success);
    [Fact] public void HiddenLayersAndAncestorLayersAreIgnored()
    {
        var ring=Ring(0,0,10,10); var branch=Line(3,3,7,7) with { AncestorLayers=[1] };
        Assert.True(Detector([true,false],ring,branch).Detect(new(2,2)).Success);
        Assert.False(Detector([true,false],ring with { Layer=1 }).Detect(new(2,2)).Success);
    }
    [Fact] public void CircleAreaIsAnalytic() => Assert.Equal(Math.PI*100,Build(Arc(0,0,10)).Detect(new(0,0)).Boundary!.SquareDrawingUnits,9);
    [Fact] public void SinglePlotDisplayLabelsPreserveAnalyticAreaWithoutRetainingFaces()
    {
        var detector=Build(Arc(0,0,10));
        var first=detector.DetectLabeled(new(0,0)); var second=detector.DetectLabeled(new(1,0));
        Assert.Equal(Math.PI*100,first.Boundary!.SquareDrawingUnits,9);
        Assert.NotSame(first.Boundary,second.Boundary); Assert.NotNull(first.Label);
        Assert.True(first.Label.Point.Length+first.Label.Clearance<=10+1e-10);
        Assert.Null(detector.Detect(new(0,0)).Label);
    }
    [Fact] public void SinglePlotLabelAvoidsHoleAndOpenGeometryHasNoLabel()
    {
        var result=Build(Ring(0,0,20,20),Ring(5,5,10,10)).DetectLabeled(new(2,2));
        Assert.Equal(300,result.Boundary!.SquareDrawingUnits); Assert.NotNull(result.Label);
        var p=result.Label.Point;
        Assert.False(p.X>=5&&p.X<=15&&p.Y>=5&&p.Y<=15);
        Assert.Null(Build(Line(0,0,10,0)).DetectLabeled(new(5,1)).Label);
    }
    [Fact] public void ArcAndLineIntersectionsMakeExactSemicircles()
    {
        var detector=Build(Arc(0,0,10),Line(-20,0,20,0));
        Assert.Equal(Math.PI*50,detector.Detect(new(0,2)).Boundary!.SquareDrawingUnits,9);
        Assert.Equal(Math.PI*50,detector.Detect(new(0,-2)).Boundary!.SquareDrawingUnits,9);
    }
    [Fact] public void OpenArcClosedByChordIsExact() => Assert.Equal(Math.PI*50,Build(Arc(0,0,10,0,Math.PI),Line(-10,0,10,0)).Detect(new(0,1)).Boundary!.SquareDrawingUnits,9);
    [Fact] public void CircularLensUsesExactIntersections()
    {
        double expected=2*100*Math.Acos(.5)-5*Math.Sqrt(300);
        Assert.Equal(expected,Build(Arc(0,0,10),Arc(10,0,10)).Detect(new(5,0)).Boundary!.SquareDrawingUnits,8);
    }
    [Fact] public void DuplicateCircleDoesNotDoubleArea() => Assert.Equal(Math.PI*100,Build(Arc(0,0,10),Arc(0,0,10,1,-Math.Tau)).Detect(new(0,0)).Boundary!.SquareDrawingUnits,8);
    [Fact] public void TransformedEllipseHasExactArea()
    {
        var c=new Conic(new(1000,2000),new(8,3),new(-2,5),0,Math.Tau);
        var ellipse=Arc(0,0,1) with { Curve=c,Bounds=c.Bounds };
        Assert.Equal(Math.PI*46,Build(ellipse).Detect(c.Center).Boundary!.SquareDrawingUnits,8);
    }
    [Fact] public void UnsupportedSplineNeverBecomesArea() => Assert.False(Build(Ring(0,0,10,10) with { Linear=false }).Detect(new(5,5)).Success);
    [Fact] public void PointOnBoundaryRequiresRetry() => Assert.False(Build(Ring(0,0,10,10)).Detect(new(0,5)).Success);
    [Fact] public void PointOutsideRequiresRetry() => Assert.False(Build(Ring(0,0,10,10)).Detect(new(20,5)).Success);
    [Fact] public void LargeCoordinatesKeepPrecision() => Assert.Equal(200,Build(Ring(1e8,1e8,20,10)).Detect(new(1e8+3,1e8+4)).Boundary!.SquareDrawingUnits,8);
    [Fact] public void ManualConcavePolygonIsValid() => Assert.Equal(7,AreaDetector.Manual([new(0,0),new(4,0),new(4,1),new(1,1),new(1,4),new(0,4)]).Boundary!.SquareDrawingUnits);
    [Fact] public void ManualBowTieIsRejected() => Assert.False(AreaDetector.Manual([new(0,0),new(4,4),new(0,4),new(4,0)]).Success);
    [Fact] public void ManualRepeatedCornerIsRejected() => Assert.False(AreaDetector.Manual([new(0,0),new(4,0),new(4,4),new(4,0)]).Success);
    [Fact] public void ManualCollinearIsRejected() => Assert.False(AreaDetector.Manual([new(0,0),new(4,0),new(8,0)]).Success);
    [Fact] public void ManualNeedsThreePoints() => Assert.False(AreaDetector.Manual([new(0,0),new(4,0)]).Success);
    [Fact] public void CalibrationIsSquaredAndUnitsRemainPrecise()
    {
        var inches=AreaUnits.SquareInches(100,7.92,2); Assert.Equal(400,AreaUnits.Convert(inches,"kadi"),10);
        Assert.Equal(174.24,AreaUnits.Convert(inches,"ft"),10);
        Assert.Equal(10,AreaUnits.Convert(AreaUnits.SquareInches(10,1000/25.4,1),"m"),10);
    }
    [Fact] public void CancellationStopsPreparation()
    {
        using var cts=new CancellationTokenSource(); cts.Cancel();
        var p=Ring(0,0,10,10); var s=new DrawingScene { Primitives=[p],Layers=[new("0",0)],Bounds=p.Bounds,Index=new([p.Bounds]) };
        Assert.Throws<OperationCanceledException>(()=>new AreaDetector(s,[true],cts.Token));
    }
    [Fact] public void ParserRetainsBulgeAndNestedBlockArea()
    {
        var poly=new ACadSharp.Entities.LwPolyline { IsClosed=true };
        poly.Vertices.Add(new(0,0) { Bulge=1 }); poly.Vertices.Add(new(10,0));
        var inner=new ACadSharp.Tables.BlockRecord("inside"); inner.Entities.Add(poly);
        var outer=new ACadSharp.Tables.BlockRecord("outside"); outer.Entities.Add(new ACadSharp.Entities.Insert(inner) { XScale=2,YScale=3,Rotation=.4 });
        var document=new ACadSharp.CadDocument(); document.Entities.Add(new ACadSharp.Entities.Insert(outer) { InsertPoint=new CSMath.XYZ(100,200,0) });
        var scene=new BhuSurvey.Parser.SceneBuilder().Build(document);
        var detector=new AreaDetector(scene,scene.Layers.Select(l=>l.Visible).ToArray());
        // Transform an interior point (5,-1) through the insert.
        var point=new Vec2(100+10*Math.Cos(.4)+3*Math.Sin(.4),200+10*Math.Sin(.4)-3*Math.Cos(.4));
        Assert.Equal(Math.PI*25/2*6,detector.Detect(point).Boundary!.SquareDrawingUnits,8);
    }
}
