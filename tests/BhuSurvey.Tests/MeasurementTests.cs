using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;

namespace BhuSurvey.Tests;

public class MeasurementTests
{
    [Fact] public void ChainStoresInchesAndReportsComponentsAndAngle()
    {
        var chain=new MeasurementChain(); chain.SetConversion(12,1); chain.Add(new(0,0)); chain.Add(new(3,4)); chain.Add(new(3,8));
        Assert.Equal(60,chain.Segments[0].Inches); Assert.Equal(36,chain.Segments[0].DxInches); Assert.Equal(48,chain.Segments[0].DyInches);
        Assert.Equal(53.130102354,chain.Segments[0].AngleDegrees,8); Assert.Equal(108,chain.TotalInches);
        chain.Undo(); Assert.Equal(60,chain.TotalInches); chain.SetConversion(12,2); Assert.Equal(120,chain.TotalInches);
        Assert.False(chain.Add(new Vec2(3,4))); chain.Clear(); Assert.Empty(chain.Points); Assert.Equal(0,chain.TotalInches);
    }
    [Fact] public void ConversionCannotSilentlyTurnARealSegmentIntoZero()
    {
        var chain=new MeasurementChain(); chain.SetConversion(12,1); chain.Add(new(0,0)); chain.Add(new(.01,0));
        var previous=chain.Segments.ToArray(); int revision=chain.Revision;
        Assert.Throws<ArgumentOutOfRangeException>(()=>chain.SetConversion(double.Epsilon,1));
        Assert.Equal(12,chain.InchesPerUnit); Assert.Equal(previous,chain.Segments); Assert.Equal(revision,chain.Revision);
        Assert.Throws<ArgumentOutOfRangeException>(()=>chain.SetConversion(1e-200,1e-200));
        Assert.Equal(previous,chain.Segments);
    }
    [Fact] public void UnderflowingPointPlacementAndMoveAreRejectedWithoutChangingTheChain()
    {
        var chain=new MeasurementChain(); chain.SetConversion(double.Epsilon,1); chain.Add(new(0,0));
        Assert.False(chain.Add(new(.01,0))); Assert.Single(chain.Points);
        Assert.True(chain.Add(new(2,0)));
        Assert.False(chain.MovePoint(1,new(.01,0))); Assert.Equal(new Vec2(2,0),chain.Points[1]);
        Assert.Equal(2*double.Epsilon,chain.TotalInches);
    }
    [Fact] public void RemovingAPointCannotCollapseItsReplacementSegmentToZero()
    {
        var chain=new MeasurementChain(); chain.SetConversion(double.Epsilon,1);
        Assert.True(chain.Add(new(0,0))); Assert.True(chain.Add(new(2,0))); Assert.True(chain.Add(new(.01,0)));
        var previous=chain.Points.ToArray(); double total=chain.TotalInches; int revision=chain.Revision;
        Assert.False(chain.RemovePoint(1));
        Assert.Equal(previous,chain.Points); Assert.Equal(total,chain.TotalInches); Assert.Equal(revision,chain.Revision);
    }
}
