using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Tests;

public class CalibrationTests
{
    [Fact] public void TenFootSixReferenceWorksAndRepeatedCalibrationIsStable()
    {
        var result=CalibrationService.Compute(100,7.92,1,126);
        Assert.Equal(126,UnitService.ToInches(100,7.92,result.Factor),9);
        Assert.Equal("10' 6\"",UnitService.FormatFeetInches(UnitService.ToInches(100,7.92,result.Factor)));
        var repeated=CalibrationService.Compute(100,7.92,result.Factor,126); Assert.Equal(result.Factor,repeated.Factor,12); Assert.Equal(1,repeated.Adjustment,12);
        var chain=new MeasurementChain(); chain.Add(new(0,0)); chain.Add(new(100,0)); var before=chain.Points.ToArray(); chain.SetConversion(7.92,result.Factor);
        Assert.Equal(before,chain.Points); Assert.Equal(126,chain.TotalInches,9);
        chain.SetConversion(7.92,1); Assert.Equal(792,chain.TotalInches,9);
    }
    [Theory] [InlineData(0,126)] [InlineData(10,0)] [InlineData(10,-5)] [InlineData(double.NaN,5)]
    public void RejectsInvalidReference(double drawn,double real) => Assert.Throws<ArgumentException>(()=>CalibrationService.Compute(drawn,7.92,1,real));
}
