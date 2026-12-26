using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using NetTopologySuite.Geometries;

namespace BhuSurvey.Tests;

public sealed class MeasurementClosureTests
{
    private static MeasurementChain Chain(params Vec2[] points)
    {
        var chain = new MeasurementChain { AutoAreaOnClosure = true }; chain.SetConversion(12, 1);
        foreach (var point in points) Assert.True(chain.Add(point));
        return chain;
    }
    private static Vec2[] Square(double x = 0, double y = 0, double size = 10) =>
        [new(x,y),new(x+size,y),new(x+size,y+size),new(x,y+size),new(x,y)];

    [Fact] public void DefaultOffPreservesDistancesAndDoesNotDetect()
    {
        var chain = new MeasurementChain(); chain.SetConversion(12, 1);
        foreach(var point in Square()) chain.Add(point);
        Assert.False(chain.AutoAreaOnClosure); Assert.Empty(chain.ClosedRegions); Assert.Null(chain.ClosureMessage);
        Assert.Equal(480, chain.TotalInches); Assert.Equal(4, chain.Segments.Count);
        var free = new SnapResult(new(.01, .01), SnapKind.None, 0);
        Assert.Equal(free, chain.SnapClosure(free.Point, 100, SnapKind.All, 20, free));
        chain.AutoAreaOnClosure = true; Assert.Single(chain.ClosedRegions);
        chain.AutoAreaOnClosure = false; Assert.Empty(chain.ClosedRegions); Assert.Equal(480, chain.TotalInches);
        chain.Undo(); chain.AutoAreaOnClosure = true; Assert.Empty(chain.ClosedRegions);
    }
    [Fact] public void ExplicitClosureUsesFeetAndPreservesSegments()
    {
        var chain = Chain(Square()); var region = Assert.Single(chain.ClosedRegions);
        Assert.Equal(100, region.SquareFeet(12, 1)); Assert.Equal(40, region.PerimeterFeet(12, 1));
        Assert.Equal(480, chain.TotalInches); Assert.Equal(4, chain.Segments.Count);
        Assert.Equal(4, region.EndPointIndex);
    }
    [Fact] public void OpenPathIsNotImplicitlyClosed()
    {
        var chain = Chain(Square()[..^1]); Assert.Empty(chain.ClosedRegions);
        chain.Add(new(0, .00000001)); Assert.Empty(chain.ClosedRegions);
        Assert.Null(chain.ClosureMessage);
    }
    [Fact] public void ConcaveLabelIsStrictlyInsideAndAreaIsExact()
    {
        var chain = Chain(new(0,0),new(6,0),new(6,1),new(1,1),new(1,6),new(0,6),new(0,0));
        var r = Assert.Single(chain.ClosedRegions); Assert.Equal(11, r.Boundary.SquareDrawingUnits);
        var coordinates = r.Boundary.Rings[0].Append(r.Boundary.Rings[0][0]).Select(p => new Coordinate(p.X, p.Y)).ToArray();
        var polygon = new Polygon(new LinearRing(coordinates));
        Assert.True(polygon.Contains(new Point(r.LabelPoint.X, r.LabelPoint.Y)));
        Assert.True(r.LabelClearance > 0); Assert.Equal(24, r.PerimeterDrawingUnits);
    }
    [Fact] public void MultipleRegionsSurviveConnectorsAndAdditionalOpenSegments()
    {
        var chain = Chain(Square());
        foreach(var p in Square(20, 0, 5)) chain.Add(p);
        Assert.Equal(2, chain.ClosedRegions.Count); Assert.Equal(25, chain.ClosedRegions[1].SquareFeet(12, 1));
        chain.Add(new(50, 50)); Assert.Equal(2, chain.ClosedRegions.Count);
        chain.Undo(); Assert.Equal(2, chain.ClosedRegions.Count);
        chain.Undo(); Assert.Single(chain.ClosedRegions);
        Assert.Equal(100, chain.ClosedRegions[0].SquareFeet(12, 1));
    }
    [Fact] public void LoopsMayShareOneCornerOrAnEdgeWithoutBeingMerged()
    {
        var chain = Chain(Square());
        chain.Add(new(-5,0)); chain.Add(new(-5,10)); chain.Add(new(0,10)); chain.Add(new(0,0));
        Assert.Equal(2, chain.ClosedRegions.Count); Assert.Equal(50, chain.ClosedRegions[1].SquareFeet(12, 1));
    }
    [Fact] public void ReturningToTheInteriorOfAnEarlierEdgeClosesOnlyThatRegion()
    {
        var chain = Chain(new(0,0),new(10,0),new(10,10),new(5,10),new(5,0));
        var r = Assert.Single(chain.ClosedRegions); Assert.Equal(50, r.SquareFeet(12, 1)); Assert.Equal(30, r.PerimeterFeet(12, 1));
        Assert.Equal(35*12, chain.TotalInches);
    }
    [Fact] public void CrossingOverlapAndDegenerateLoopsAreRejected()
    {
        var crossing = Chain(new(0,0),new(4,4),new(0,4),new(4,0),new(0,0));
        Assert.Empty(crossing.ClosedRegions); Assert.NotNull(crossing.ClosureMessage);
        var overlap = Chain(new(0,0),new(6,0),new(6,6),new(3,6),new(3,0),new(0,0));
        // Returning to the first edge legitimately closes the right rectangle;
        // continuing back along the connector cannot create a second area.
        Assert.Single(overlap.ClosedRegions); Assert.Equal(18, overlap.ClosedRegions[0].SquareFeet(12, 1));
        var collinear = Chain(new(0,0),new(5,0),new(10,0),new(0,0));
        Assert.Empty(collinear.ClosedRegions); Assert.NotNull(collinear.ClosureMessage);
        var doubled = Chain(new(0,0),new(10,0),new(5,0)); Assert.Empty(doubled.ClosedRegions);
    }
    [Fact] public void MovingRemovingUndoingAndResetRecomputeDependentRegions()
    {
        var chain = Chain(Square());
        Assert.True(chain.MovePoint(2,new(12,10))); Assert.Equal(110, Assert.Single(chain.ClosedRegions).SquareFeet(12,1));
        Assert.True(chain.RemovePoint(2)); Assert.Equal(50, Assert.Single(chain.ClosedRegions).SquareFeet(12,1));
        chain.Undo(); Assert.Empty(chain.ClosedRegions);
        chain.Add(new(0,0)); Assert.Single(chain.ClosedRegions);
        chain.Clear(); Assert.Empty(chain.ClosedRegions); Assert.Empty(chain.Points); Assert.Equal(0,chain.TotalInches);
    }
    [Fact] public void EditingClosureEndpointOpensLoopAndInvalidEditsAreAtomic()
    {
        var chain=Chain(Square());
        Assert.False(chain.MovePoint(2,new(double.NaN,0))); Assert.False(chain.MovePoint(1,new(0,0)));
        Assert.Single(chain.ClosedRegions); Assert.Equal(480,chain.TotalInches);
        Assert.True(chain.MovePoint(4,new(-1,0))); Assert.Empty(chain.ClosedRegions);
    }
    [Theory]
    [InlineData(0, .0000001)]
    [InlineData(1e9, 10)]
    [InlineData(1e12, 10)]
    public void PrecisionUsesLocalCoordinatesWithoutPrematureRounding(double origin,double side)
    {
        var chain=Chain(Square(origin,origin,side)); var r=Assert.Single(chain.ClosedRegions);
        double actual=(origin+side)-origin;
        Assert.Equal(actual*actual,r.SquareFeet(12,1),12);
        Assert.Equal(4*actual,r.PerimeterFeet(12,1),12);
    }
    [Fact] public void FloatingPointCoincidenceDoesNotBridgeRealSurveyGaps()
    {
        var points=Square(1e9,1e9); points[^1]=new(Math.BitIncrement(1e9),1e9);
        Assert.Single(Chain(points).ClosedRegions);
        points[^1]=new(1e9,1e9+.001); Assert.Empty(Chain(points).ClosedRegions);
    }
    [Fact] public void UnitAndCalibrationChangesRescaleMeasurementsNotGeometry()
    {
        var chain=Chain(Square()); var region=Assert.Single(chain.ClosedRegions);
        chain.SetConversion(7.92,2);
        Assert.Same(region,Assert.Single(chain.ClosedRegions)); Assert.Equal(174.24,region.SquareFeet(chain.InchesPerUnit,chain.CalibrationFactor),10);
        Assert.Equal(52.8,region.PerimeterFeet(chain.InchesPerUnit,chain.CalibrationFactor),10);
    }
    [Theory] [InlineData(1)] [InlineData(10)] [InlineData(1000)]
    public void ClosureSnappingReturnsExactCoordinatesAcrossZoom(double pixelsPerUnit)
    {
        var chain=Chain(Square()[..^1]); var world=new Vec2(.001,.001);
        var current=new SnapResult(world,SnapKind.None,0);
        var snap=chain.SnapClosure(world,pixelsPerUnit,SnapKind.Endpoint,20,current);
        Assert.Equal(SnapKind.Endpoint,snap.Kind); Assert.Equal(new Vec2(0,0),snap.Point);
        chain.Add(snap.Point); Assert.Equal(100,Assert.Single(chain.ClosedRegions).SquareFeet(12,1));
        Assert.Equal(current,chain.SnapClosure(world,pixelsPerUnit,SnapKind.None,20,current));
    }
    [Fact] public void MeasurementOverlaysNeverMutateCallerCoordinates()
    {
        var points=Square(); var copy=points.ToArray(); var chain=Chain(points);
        chain.MovePoint(2,new(12,10)); chain.RemovePoint(1); Assert.Equal(copy,points);
    }
}
