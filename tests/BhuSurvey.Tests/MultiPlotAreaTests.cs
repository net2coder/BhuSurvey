using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Tests;

public sealed class MultiPlotAreaTests
{
    private static Primitive Ring(params Vec2[] points) => new() { Kind=PrimitiveKind.Path,Points=points,Closed=true,Bounds=Box.From(points) };
    private static Primitive Rect(double x,double y,double w,double h) => Ring(new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h));
    private static Primitive Circle(double x,double y,double radius)
    {
        var curve=new Conic(new(x,y),new(radius,0),new(0,radius),0,Math.Tau);
        return new() { Kind=PrimitiveKind.Path,Points=[],Linear=false,Curve=curve,Bounds=curve.Bounds };
    }
    private static AreaDetector Detector(params Primitive[] primitives) => new(Scene(primitives),[true]);
    private static DrawingScene Scene(params Primitive[] primitives) => new()
    {
        Primitives=primitives,Layers=[new("Plots",0xffffffff)],
        Bounds=primitives.Aggregate(Box.Empty,(b,p)=>b.Union(p.Bounds)),Index=new(primitives.Select(p=>p.Bounds).ToArray())
    };
    private static void Pick(MultiPlotAreaSession session,Vec2 point) => session.Toggle(point,session.Detector.DetectRetained(point));

    [Fact] public void OrdinaryDetectionDoesNotPrepareLabelsOrReuseRetainedMeasurements()
    {
        var detector=Detector(Rect(0,0,10,10));
        var first=detector.Detect(new(2,2)); var second=detector.Detect(new(7,7));
        Assert.Equal(100,first.Boundary!.SquareDrawingUnits); Assert.Null(first.Label); Assert.Null(second.Label);
        Assert.NotSame(first.Boundary,second.Boundary);
        var cached=detector.DetectRetained(new(5,5));
        var ordinary=detector.Detect(new(5,5)); Assert.Null(ordinary.Label); Assert.NotSame(cached.Boundary,ordinary.Boundary);
    }
    [Fact] public void RepeatedSelectionsReuseTheExactVerifiedFace()
    {
        var detector=Detector(Rect(0,0,10,10));
        var first=detector.DetectRetained(new(2,2));
        Assert.Same(first,detector.DetectRetained(new(8,8))); Assert.NotNull(first.Label);
        Assert.Equal(detector.Detect(new(5,5)).Boundary!.SquareDrawingUnits,first.Boundary!.SquareDrawingUnits);
    }
    [Fact] public void AdjacentSharedEdgesKeepIndependentAreasAndColors()
    {
        var detector=Detector(Rect(0,0,7,10),Rect(7,0,13,10)); var session=new MultiPlotAreaSession(detector);
        Pick(session,new(3,5)); var first=session.Plots[0]; Pick(session,new(10,5));
        Assert.Equal(new[]{70d,130d},session.Plots.Select(p=>p.Boundary.SquareDrawingUnits));
        Assert.Same(first,session.Plots[0]); Assert.NotEqual(first.Seed.ColorId,session.Plots[1].Seed.ColorId);
        Assert.False(detector.DetectRetained(new(7,5)).Success);
    }
    [Fact] public void RetappingDeselectsOnlyThatPlotWithoutDuplicates()
    {
        var session=new MultiPlotAreaSession(Detector(Rect(0,0,10,10),Rect(10,0,10,10)));
        Pick(session,new(2,2)); var color=session.Plots[0].Seed.ColorId;
        Pick(session,new(12,2)); var other=session.Plots[1]; Pick(session,new(8,8));
        Assert.Single(session.Plots); Assert.Same(other,session.Plots[0]);
        Pick(session,new(3,3)); Assert.Equal(2,session.Plots.Count); Assert.Equal(color,session.Plots[1].Seed.ColorId);
    }
    [Fact] public void FailedDetectionDoesNotRemoveExistingMeasurements()
    {
        var session=new MultiPlotAreaSession(Detector(Rect(0,0,10,10))); Pick(session,new(2,2));
        Assert.False(session.Toggle(new(50,50),session.Detector.DetectRetained(new(50,50))));
        Assert.Single(session.Plots); Assert.False(session.Detector.DetectRetained(new(0,2)).Success);
    }
    [Fact] public void ClearAllReleasesCachedFacesAndSelections()
    {
        var session=new MultiPlotAreaSession(Detector(Rect(0,0,10,10))); Pick(session,new(2,2));
        var previous=session.Plots[0].Detection; session.Clear(); Assert.Empty(session.Plots); Assert.Empty(session.Capture());
        Assert.NotSame(previous,session.Detector.DetectRetained(new(2,2)));
    }
    [Fact] public void ConcaveLabelIsInsideItsOwnBoundaryWithPositiveClearance()
    {
        var detector=Detector(Ring(new(0,0),new(10,0),new(10,2),new(2,2),new(2,10),new(0,10)));
        var area=detector.DetectRetained(new(1,1)); var label=Assert.IsType<AreaLabelAnchor>(area.Label);
        Assert.Equal(36,area.Boundary!.SquareDrawingUnits); Assert.True(label.Clearance>0);
        Assert.Equal(area.FaceId,detector.Detect(label.Point).FaceId);
        Assert.True(label.Point.X<2||label.Point.Y<2);
    }
    [Fact] public void NestedPlotsExcludeHolesAndAnchorLabelsInTheirOwnRegions()
    {
        var detector=Detector(Rect(0,0,20,20),Rect(5,5,10,10),Rect(7,7,2,2));
        var session=new MultiPlotAreaSession(detector);
        foreach(var p in new Vec2[]{new(2,2),new(6,6),new(8,8)}) Pick(session,p);
        Assert.Equal(new[]{300d,96d,4d},session.Plots.Select(p=>p.Boundary.SquareDrawingUnits));
        foreach(var plot in session.Plots) Assert.Equal(plot.Detection.FaceId,detector.Detect(plot.Detection.Label!.Point).FaceId);
    }
    [Fact] public void CurvedContainmentAndAreaStayAnalyticEvenNearDisplayChords()
    {
        var detector=Detector(Circle(0,0,10)); var center=detector.DetectRetained(new(0,0));
        double angle=Math.PI/808;
        var nearCurve=new Vec2(Math.Cos(angle)*9.99999,Math.Sin(angle)*9.99999);
        Assert.Same(center,detector.DetectRetained(nearCurve)); Assert.Equal(Math.PI*100,center.Boundary!.SquareDrawingUnits,10);
        Assert.True(center.Label!.Clearance<10); Assert.True(center.Label.Clearance>9.9);
    }
    [Fact] public void CurvedHoleLabelsStayOutsideTheTrueHole()
    {
        var detector=Detector(Circle(0,0,10),Circle(0,0,8)); var result=detector.DetectRetained(new(9,0));
        Assert.Equal(Math.PI*36,result.Boundary!.SquareDrawingUnits,9);
        Assert.Equal(result.FaceId,detector.Detect(result.Label!.Point).FaceId);
        Assert.True(result.Label.Point.Length-result.Label.Clearance>=8-1e-10);
        Assert.True(result.Label.Point.Length+result.Label.Clearance<=10+1e-10);
    }
    [Fact] public void LabelAvoidsExistingDrawingTextWhenSpaceIsAvailable()
    {
        var text=new Primitive { Kind=PrimitiveKind.Text,Points=[new(5,5)],Bounds=new(4,4,6,6),Text="Existing annotation" };
        var area=Detector(Rect(0,0,10,10),text).DetectRetained(new(1,1));
        var label=area.Label!; Assert.False(text.Bounds.Intersects(Box.Around(label.Point,0)));
        Assert.True(label.Clearance>0); Assert.Equal(100,area.Boundary!.SquareDrawingUnits);
    }
    [Theory] [InlineData(1e9,10)] [InlineData(0,0.00001)]
    public void SurveyOriginsAndSmallGeometryKeepPrecision(double origin,double side)
    {
        var detector=Detector(Rect(origin,origin,side,side));
        var area=detector.DetectRetained(new(origin+side/3,origin+side/3));
        Assert.Equal(side*side,area.Boundary!.SquareDrawingUnits,12); Assert.NotNull(area.Label);
        Assert.Equal(area.FaceId,detector.Detect(area.Label.Point).FaceId);
    }
    [Fact] public void SeedsRestoreColorsAndRevalidateChangedGeometry()
    {
        var session=new MultiPlotAreaSession(Detector(Rect(0,0,10,10),Rect(20,0,10,10)));
        Pick(session,new(2,2)); Pick(session,new(22,2)); var seeds=session.Capture();
        var restored=MultiPlotAreaSession.Restore(Detector(Rect(0,0,12,10),Rect(20,0,10,10)),seeds);
        Assert.Equal(new[]{120d,100d},restored.Plots.Select(p=>p.Boundary.SquareDrawingUnits));
        Assert.Equal(seeds.Select(p=>p.ColorId),restored.Plots.Select(p=>p.Seed.ColorId));
    }
    [Fact] public void RemovedOrHiddenGeometryCannotRestoreStaleMeasurements()
    {
        var rect=Rect(0,0,10,10); var session=new MultiPlotAreaSession(Detector(rect)); Pick(session,new(2,2));
        Assert.Empty(MultiPlotAreaSession.Restore(Detector(rect with { Closed=false }),session.Capture()).Plots);
        Assert.Empty(MultiPlotAreaSession.Restore(new(Scene(rect),[false]),session.Capture()).Plots);
    }
    [Fact] public void RestoringRepeatedSeedsDoesNotDuplicateFaces()
    {
        var session=MultiPlotAreaSession.Restore(Detector(Rect(0,0,10,10)),[new(new(2,2),4),new(new(8,8),5)]);
        Assert.Single(session.Plots); Assert.Equal(4,session.Plots[0].Seed.ColorId);
    }
    [Fact] public void ChangingDisplayUnitsAndCalibrationDoesNotModifyStoredGeometry()
    {
        var result=Detector(Rect(0,0,10,10)).DetectRetained(new(2,2));
        Assert.Equal(100,AreaUnits.Convert(AreaUnits.SquareInches(result.Boundary!.SquareDrawingUnits,12,1),"ft"));
        Assert.Equal(400,AreaUnits.Convert(AreaUnits.SquareInches(result.Boundary.SquareDrawingUnits,12,2),"ft"));
        Assert.Equal(100,result.Boundary.SquareDrawingUnits);
    }
    [Fact] public void CancellationAlsoAppliesToCachedHitsAndRestoration()
    {
        var detector=Detector(Rect(0,0,10,10)); detector.DetectRetained(new(2,2));
        using var cancellation=new CancellationTokenSource(); cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(()=>detector.DetectRetained(new(2,2),cancellation.Token));
        Assert.Throws<OperationCanceledException>(()=>MultiPlotAreaSession.Restore(detector,[new(new(2,2),0)],cancellation.Token));
    }
    [Fact] public async Task ConcurrentSupersededRequestsCannotCorruptCachedAreas()
    {
        var detector=Detector(Rect(0,0,10,10),Rect(10,0,20,10));
        var results=await Task.WhenAll(Enumerable.Range(0,80).Select(i=>Task.Run(()=>detector.DetectRetained(i%2==0?new(2,2):new(12,2)))));
        for(int i=0;i<results.Length;i++) Assert.Equal(i%2==0?100:200,results[i].Boundary!.SquareDrawingUnits);
    }
    [Fact] public void LargeSessionReusesBoundariesAndPreservesEveryColor()
    {
        var detector=Detector(Enumerable.Range(0,500).Select(i=>Rect(i%25*12,i/25*12,10,10)).ToArray());
        var session=new MultiPlotAreaSession(detector);
        for(int i=0;i<500;i++) Pick(session,new(i%25*12+5,i/25*12+5));
        Assert.Equal(500,session.Plots.Count); Assert.Equal(500,session.Plots.Select(p=>p.Seed.ColorId).Distinct().Count());
        foreach(var plot in session.Plots)
        {
            Assert.Equal(100,plot.Boundary.SquareDrawingUnits);
            Assert.Same(plot.Detection,detector.DetectRetained(plot.Seed.Point));
        }
        var serialized=System.Text.Json.JsonSerializer.Serialize(session.Capture());
        var seeds=System.Text.Json.JsonSerializer.Deserialize<PlotMeasurementSeed[]>(serialized)!;
        var restored=MultiPlotAreaSession.Restore(detector,seeds);
        Assert.Equal(session.Capture(),restored.Capture());
    }
}
