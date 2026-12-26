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
}
